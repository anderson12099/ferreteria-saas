using Ferreteria.Modules.Seguridad.Autenticacion;
using Ferreteria.Modules.Seguridad.Dominio;
using Ferreteria.SharedKernel.Datos;
using Ferreteria.SharedKernel.Errores;
using Ferreteria.SharedKernel.Seguridad;
using Ferreteria.SharedKernel.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Ferreteria.Modules.Seguridad.Endpoints;

internal sealed record IngresarSolicitud(string Email, string Clave);

internal sealed record ElegirEmpresaSolicitud(Guid EmpresaId);

internal sealed record UsuarioSesion(Guid Id, string Nombre, string Email);

internal sealed record EmpresaSesion(Guid Id, string Nombre);

internal sealed record SesionRespuesta(
    UsuarioSesion Usuario,
    EmpresaSesion? Empresa,
    IReadOnlyList<EmpresaSesion> Empresas,
    IReadOnlyList<string> Permisos,
    bool RequiereElegirEmpresa);

internal sealed class IngresarValidador : AbstractValidator<IngresarSolicitud>
{
    public IngresarValidador()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("El correo es obligatorio.")
            .EmailAddress().WithMessage("Formato de correo no válido.");
        RuleFor(x => x.Clave).NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}

/// <summary>Inicio y cierre de sesión, elección de empresa y consulta de la sesión (ADR-007, ADR-018, ADR-023).</summary>
internal static class AutenticacionEndpoints
{
    public const string PoliticaLimiteIngreso = "ingreso";

    /// <summary>Mismo mensaje para correo inexistente, contraseña errada o cuenta bloqueada (no permite enumerar).</summary>
    private static readonly ErrorNegocio Credenciales =
        ErrorNegocio.NoAutenticado("SEG.CREDENCIALES", "Correo o contraseña incorrectos.");

    private static readonly PasswordHasher<Usuario> Hasher = new();
    private static readonly Usuario UsuarioFicticio = Usuario.Crear("ficticio@local", "Ficticio");
    private static readonly string HashFicticio = Hasher.HashPassword(UsuarioFicticio, "clave-ficticia-para-igualar-tiempos");

    public static IEndpointRouteBuilder MapAutenticacion(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/auth").WithTags("Autenticación");

        grupo.MapGet("/csrf", (HttpContext http, Sesiones sesiones) =>
            {
                sesiones.EmitirTokenCsrf(http);
                return TypedResults.NoContent();
            })
            .AllowAnonymous();

        grupo.MapPost("/ingresar", IngresarAsync)
            .AllowAnonymous()
            .RequireRateLimiting(PoliticaLimiteIngreso)
            .Validar<IngresarSolicitud>();

        grupo.MapPost("/empresa", ElegirEmpresaAsync);

        grupo.MapGet("/sesion", ConsultarAsync);

        grupo.MapPost("/salir", async (HttpContext http, Sesiones sesiones) =>
        {
            await sesiones.CerrarAsync(http);
            return TypedResults.NoContent();
        });

        return app;
    }

    private static async Task<IResult> IngresarAsync(
        IngresarSolicitud solicitud,
        HttpContext http,
        AppDbContext db,
        ServicioMembresias membresias,
        ServicioPermisos permisos,
        Sesiones sesiones,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow();
        var normalizado = Usuario.Normalizar(solicitud.Email);
        var usuario = await db.Set<Usuario>().FirstOrDefaultAsync(u => u.EmailNormalizado == normalizado, ct);
         

        if (usuario is null)
        {
            Hasher.VerifyHashedPassword(UsuarioFicticio, HashFicticio, solicitud.Clave);
            return RespuestasHttp.Problema(Credenciales);
        }

        if (!usuario.Activo || usuario.EstaBloqueado(ahora))
        {
            return RespuestasHttp.Problema(Credenciales);
        }

        var verificacion = Hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, solicitud.Clave);
        if (verificacion == PasswordVerificationResult.Failed)
        {
            usuario.RegistrarIntentoFallido(ahora);
            await db.SaveChangesAsync(ct);
            return RespuestasHttp.Problema(Credenciales);
        }

        if (verificacion == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.ActualizarHashSinCambiarSello(Hasher.HashPassword(usuario, solicitud.Clave));
        }

        usuario.RegistrarIngresoExitoso();
        await db.SaveChangesAsync(ct);

        var utilizables = (await membresias.DeUsuarioAsync(usuario.Id, ct)).Where(m => m.Utilizable).ToList();
        if (utilizables.Count == 0)
        {
            return RespuestasHttp.Problema(ErrorNegocio.Prohibido(
                "SEG.SIN_EMPRESA", "Tu usuario no tiene acceso activo a ninguna empresa."));
        }

        var elegida = utilizables.Count == 1 ? utilizables[0] : null;
        await sesiones.IniciarAsync(http, usuario, elegida);

        return TypedResults.Ok(await ArmarSesionAsync(usuario, elegida, utilizables, permisos, ct));
    }

    private static async Task<IResult> ElegirEmpresaAsync(
        ElegirEmpresaSolicitud solicitud,
        HttpContext http,
        AppDbContext db,
        ServicioMembresias membresias,
        ServicioPermisos permisos,
        Sesiones sesiones,
        CancellationToken ct)
    {
        var usuario = await UsuarioActualAsync(http, db, ct);
        if (usuario is null)
        {
            return RespuestasHttp.Problema(ErrorNegocio.NoAutenticado("SEG.SESION", "La sesión no es válida."));
        }

        var utilizables = (await membresias.DeUsuarioAsync(usuario.Id, ct)).Where(m => m.Utilizable).ToList();
        var elegida = utilizables.FirstOrDefault(m => m.EmpresaId == solicitud.EmpresaId);
        if (elegida is null)
        {
            return RespuestasHttp.Problema(ErrorNegocio.Prohibido(
                "SEG.EMPRESA_NO_PERMITIDA", "No tienes acceso a esa empresa."));
        }

        var inicio = long.TryParse(http.User.FindFirst(Reclamos.InicioSesion)?.Value, out var valor) ? valor : (long?)null;
        await sesiones.IniciarAsync(http, usuario, elegida, inicio);

        return TypedResults.Ok(await ArmarSesionAsync(usuario, elegida, utilizables, permisos, ct));
    }

    private static async Task<IResult> ConsultarAsync(
        HttpContext http,
        AppDbContext db,
        ServicioMembresias membresias,
        ServicioPermisos permisos,
        Sesiones sesiones,
        CancellationToken ct)
    {
        var usuario = await UsuarioActualAsync(http, db, ct);
        if (usuario is null)
        {
            return RespuestasHttp.Problema(ErrorNegocio.NoAutenticado("SEG.SESION", "La sesión no es válida."));
        }

        var utilizables = (await membresias.DeUsuarioAsync(usuario.Id, ct)).Where(m => m.Utilizable).ToList();
        var membresiaId = http.User.FindFirst(Reclamos.Membresia)?.Value;
        var actual = utilizables.FirstOrDefault(m => m.MembresiaId.ToString() == membresiaId);

        sesiones.EmitirTokenCsrf(http);
        return TypedResults.Ok(await ArmarSesionAsync(usuario, actual, utilizables, permisos, ct));
    }

    private static async Task<Usuario?> UsuarioActualAsync(HttpContext http, AppDbContext db, CancellationToken ct)
    {
        if (!Guid.TryParse(http.User.FindFirst(Reclamos.Usuario)?.Value, out var usuarioId))
        {
            return null;
        }

        // seg.usuario es una tabla global (sin RLS). Si la petición ya tiene empresa, la consulta va en transacción.
        await using var tx = db.Database.CurrentTransaction is null && db.EmpresaId is not null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        var usuario = await db.Set<Usuario>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId && u.Activo, ct);
        if (tx is not null)
        {
            await tx.CommitAsync(ct);
        }

        return usuario;
    }

    private static async Task<SesionRespuesta> ArmarSesionAsync(
        Usuario usuario,
        MembresiaResumen? actual,
        IReadOnlyList<MembresiaResumen> utilizables,
        ServicioPermisos permisos,
        CancellationToken ct)
    {
        var lista = actual is null
            ? Array.Empty<string>()
            : (await permisos.ObtenerAsync(actual.EmpresaId, actual.MembresiaId, ct)).Order(StringComparer.Ordinal).ToArray();

        return new SesionRespuesta(
            new UsuarioSesion(usuario.Id, usuario.NombreCompleto, usuario.Email),
            actual is null ? null : new EmpresaSesion(actual.EmpresaId, actual.NombreComercial),
            utilizables.Select(m => new EmpresaSesion(m.EmpresaId, m.NombreComercial)).ToList(),
            lista,
            RequiereElegirEmpresa: actual is null && utilizables.Count > 1);
    }
}
