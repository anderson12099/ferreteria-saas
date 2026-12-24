using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Ferreteria.Modules.Configuracion.Dominio;
using Ferreteria.Modules.Configuracion.Persistencia;
using Ferreteria.Modules.Seguridad.Contratos;
using Ferreteria.Modules.Tenancy.Contratos;
using Ferreteria.SharedKernel.Datos;
using Ferreteria.SharedKernel.Seguridad;
using Ferreteria.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Ferreteria.Modules.Configuracion.Endpoints;

internal sealed record MarcaEmpresaRespuesta(string Nombre, string? LogoUrl, string? ColorPrimario, string? ColorSecundario);

internal sealed record ActualizarMarcaSolicitud(string? ColorPrimario, string? ColorSecundario);

internal static class MarcaEndpoints
{
    private const int MaximoBytesLogo = 1_048_576;

    public static IEndpointRouteBuilder MapMarcaEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/cfg").WithTags("Configuración").ConEmpresa();

        grupo.MapGet("/marca", ConsultarAsync)
            .RequierePermiso(CatalogoPermisos.MarcaVer);

        grupo.MapPut("/marca", ActualizarAsync)
            .RequierePermiso(CatalogoPermisos.MarcaGestionar);

        grupo.MapPut("/marca/logo", SubirLogoAsync)
            .RequierePermiso(CatalogoPermisos.MarcaGestionar);

        grupo.MapGet("/marca/logo", ConsultarLogoAsync)
            .RequierePermiso(CatalogoPermisos.MarcaVer);

        grupo.MapDelete("/marca/logo", RestablecerLogoAsync)
            .RequierePermiso(CatalogoPermisos.MarcaGestionar);

        return app;
    }

    private static async Task<IResult> ConsultarAsync(AppDbContext db, IConsultaEmpresa empresas, CancellationToken ct)
    {
        var tenantId = db.EmpresaId!.Value;
        var marca = await db.Set<MarcaEmpresa>().AsNoTracking().SingleOrDefaultAsync(ct);
        var nombreComercial = await empresas.ObtenerNombreComercialAsync(tenantId, ct);

        return TypedResults.Ok(new MarcaEmpresaRespuesta(
            nombreComercial ?? string.Empty,
            marca?.LogoRuta is null ? null : "/api/cfg/marca/logo",
            marca?.ColorPrimario,
            marca?.ColorSecundario));
    }

    private static async Task<IResult> ActualizarAsync(
        ActualizarMarcaSolicitud solicitud,
        AppDbContext db,
        IConsultaEmpresa empresas,
        IRegistroAuditoria auditoria,
        HttpContext http,
        CancellationToken ct)
    {
        var errores = ValidarColores(solicitud);
        if (errores.Count > 0)
        {
            return TypedResults.ValidationProblem(errores, title: "Colores no válidos", extensions: new Dictionary<string, object?> { ["codigo"] = "CFG.COLORES_INVALIDOS" });
        }

        var tenantId = db.EmpresaId!.Value;
        var marca = await db.Set<MarcaEmpresa>().SingleOrDefaultAsync(ct);
        var esNueva = marca is null;
        marca ??= MarcaEmpresa.Predeterminada(tenantId);
        var antes = new { marca.ColorPrimario, marca.ColorSecundario };
        marca.ActualizarColores(solicitud.ColorPrimario, solicitud.ColorSecundario);
        if (esNueva)
        {
            db.Set<MarcaEmpresa>().Add(marca);
        }

        auditoria.Agregar(CrearEvento(http, tenantId, "editar", tenantId, antes,
            new { marca.ColorPrimario, marca.ColorSecundario, marca.LogoRuta }));
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new MarcaEmpresaRespuesta(
            await empresas.ObtenerNombreComercialAsync(tenantId, ct) ?? string.Empty,
            marca.LogoRuta is null ? null : "/api/cfg/marca/logo",
            marca.ColorPrimario,
            marca.ColorSecundario));
    }

    private static async Task<IResult> SubirLogoAsync(
        AppDbContext db,
        AlmacenSupabase almacen,
        IRegistroAuditoria auditoria,
        HttpContext http,
        CancellationToken ct)
    {
        if (!almacen.EstaConfigurado)
        {
            return Error(503, "CFG.STORAGE_NO_CONFIGURADO", "El almacenamiento privado de logotipos no está configurado.");
        }

        if (http.Request.ContentLength is > MaximoBytesLogo)
        {
            return Error(413, "CFG.LOGO_DEMASIADO_GRANDE", "El logotipo no puede superar 1 MB.");
        }

        var contenido = await LeerLimitadoAsync(http.Request.Body, ct);
        if (contenido is null || contenido.Length == 0)
        {
            return Error(413, "CFG.LOGO_DEMASIADO_GRANDE", "El logotipo no puede superar 1 MB.");
        }

        var tipoContenido = DetectarTipoImagen(contenido);
        if (tipoContenido is null)
        {
            return Error(400, "CFG.LOGO_FORMATO_INVALIDO", "Usa una imagen PNG, JPEG o WebP válida.");
        }

        var tenantId = db.EmpresaId!.Value;
        var ruta = $"{tenantId:D}/marca/{Guid.CreateVersion7():N}";
        try
        {
            await almacen.GuardarLogoAsync(ruta, contenido, tipoContenido, ct);
        }
        catch (InvalidOperationException)
        {
            return Error(503, "CFG.STORAGE_NO_CONFIGURADO", "El almacenamiento privado de logotipos no está configurado.");
        }
        catch (HttpRequestException)
        {
            return Error(502, "CFG.STORAGE_NO_DISPONIBLE", "No fue posible guardar el logotipo.");
        }

        var marca = await db.Set<MarcaEmpresa>().SingleOrDefaultAsync(ct);
        var esNueva = marca is null;
        marca ??= MarcaEmpresa.Predeterminada(tenantId);
        var antes = new { marca.LogoRuta };
        marca.EstablecerLogo(ruta);
        if (esNueva)
        {
            db.Set<MarcaEmpresa>().Add(marca);
        }

        auditoria.Agregar(CrearEvento(http, tenantId, "editar_logo", tenantId, antes, new { marca.LogoRuta }));
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> ConsultarLogoAsync(AppDbContext db, AlmacenSupabase almacen, HttpContext http, CancellationToken ct)
    {
        var ruta = await db.Set<MarcaEmpresa>().AsNoTracking()
            .Select(marca => marca.LogoRuta)
            .SingleOrDefaultAsync(ct);
        if (ruta is null)
        {
            return TypedResults.NotFound();
        }

        if (!almacen.EstaConfigurado)
        {
            return Error(503, "CFG.STORAGE_NO_CONFIGURADO", "El almacenamiento privado de logotipos no está configurado.");
        }

        try
        {
            var archivo = await almacen.DescargarLogoAsync(ruta, ct);
            if (archivo is null)
            {
                return TypedResults.NotFound();
            }

            http.Response.Headers.CacheControl = "private, no-store";
            return TypedResults.File(archivo.Contenido, archivo.TipoContenido);
        }
        catch (HttpRequestException)
        {
            return Error(502, "CFG.STORAGE_NO_DISPONIBLE", "No fue posible consultar el logotipo.");
        }

    }

    private static async Task<IResult> RestablecerLogoAsync(
        AppDbContext db,
        IRegistroAuditoria auditoria,
        HttpContext http,
        CancellationToken ct)
    {
        var tenantId = db.EmpresaId!.Value;
        var marca = await db.Set<MarcaEmpresa>().SingleOrDefaultAsync(ct);
        if (marca is null || marca.LogoRuta is null)
        {
            return TypedResults.NoContent();
        }

        var antes = new { marca.LogoRuta };
        marca.EstablecerLogo(null);
        auditoria.Agregar(CrearEvento(http, tenantId, "restablecer_logo", tenantId, antes, new { marca.LogoRuta }));
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static Dictionary<string, string[]> ValidarColores(ActualizarMarcaSolicitud solicitud)
    {
        var errores = new Dictionary<string, string[]>();
        if (!MarcaEmpresa.EsColorValido(solicitud.ColorPrimario))
        {
            errores[nameof(solicitud.ColorPrimario)] = ["Usa un color hexadecimal #RRGGBB o null para restaurar el valor predeterminado."];
        }

        if (!MarcaEmpresa.EsColorValido(solicitud.ColorSecundario))
        {
            errores[nameof(solicitud.ColorSecundario)] = ["Usa un color hexadecimal #RRGGBB o null para restaurar el valor predeterminado."];
        }

        return errores;
    }

    private static EventoAuditoria CrearEvento(
        HttpContext http,
        Guid tenantId,
        string accion,
        Guid entidadId,
        object antes,
        object despues)
    {
        var valorUsuario = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? usuarioId = Guid.TryParse(valorUsuario, out var id) ? id : null;
        return new EventoAuditoria(
            tenantId,
            usuarioId,
            accion,
            "cfg.marca_empresa",
            entidadId,
            JsonSerializer.Serialize(antes),
            JsonSerializer.Serialize(despues),
            http.Connection.RemoteIpAddress?.ToString(),
            http.TraceIdentifier);
    }

    private static async Task<byte[]?> LeerLimitadoAsync(Stream entrada, CancellationToken ct)
    {
        await using var salida = new MemoryStream();
        var buffer = new byte[81920];
        int leidos;
        while ((leidos = await entrada.ReadAsync(buffer, ct)) > 0)
        {
            if (salida.Length + leidos > MaximoBytesLogo)
            {
                return null;
            }

            await salida.WriteAsync(buffer.AsMemory(0, leidos), ct);
        }

        return salida.ToArray();
    }

    private static string? DetectarTipoImagen(byte[] contenido)
    {
        ReadOnlySpan<byte> bytes = contenido;
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
        {
            return "image/png";
        }

        if (bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255)
        {
            return "image/jpeg";
        }

        if (bytes.Length >= 12 && Encoding.ASCII.GetString(bytes[0..4]) == "RIFF" && Encoding.ASCII.GetString(bytes[8..12]) == "WEBP")
        {
            return "image/webp";
        }

        return null;
    }

    private static IResult Error(int status, string codigo, string detalle) =>
        TypedResults.Problem(statusCode: status, title: "No se pudo procesar la configuración", detail: detalle,
            extensions: new Dictionary<string, object?> { ["codigo"] = codigo });
}