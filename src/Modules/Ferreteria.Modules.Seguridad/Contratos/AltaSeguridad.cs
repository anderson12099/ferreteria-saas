using Ferreteria.Modules.Seguridad.Dominio;
using Ferreteria.SharedKernel.Datos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ferreteria.Modules.Seguridad.Contratos;

/// <summary>
/// Aprovisionamiento de seguridad de una empresa nueva: roles de plantilla y su usuario Administrador.
/// Lo usan la semilla y, en el futuro, la administración de plataforma. El contexto de empresa
/// del <see cref="AppDbContext"/> debe ser la empresa nueva.
/// </summary>
public static class AltaSeguridad
{
    public static async Task<Guid> CrearRolesYAdministradorAsync(
        AppDbContext db, string email, string nombreCompleto, string clave, CancellationToken ct)
    {
        if (db.EmpresaId is null)
        {
            throw new InvalidOperationException("Se requiere el contexto de la empresa nueva.");
        }

        ValidarClave(clave);
        await using var tx = await IniciarTransaccionSiFaltaAsync(db, ct);

        var roles = new Dictionary<string, Rol>();
        foreach (var (nombre, (descripcion, permisos)) in PlantillasRoles.Todas)
        {
            var rol = Rol.CrearDeSistema(nombre, descripcion);
            roles[nombre] = rol;
            db.Set<Rol>().Add(rol);
            db.Set<RolPermiso>().AddRange(permisos.Select(p => new RolPermiso(rol.Id, p)));
        }

        var normalizado = Usuario.Normalizar(email);
        var usuario = await db.Set<Usuario>().FirstOrDefaultAsync(u => u.EmailNormalizado == normalizado, ct);
        if (usuario is null)
        {
            usuario = Usuario.Crear(email, nombreCompleto);
            usuario.EstablecerPasswordHash(new PasswordHasher<Usuario>().HashPassword(usuario, clave));
            db.Set<Usuario>().Add(usuario);
        }

        var membresia = Membresia.Crear(usuario.Id);
        db.Set<Membresia>().Add(membresia);
        db.Set<MembresiaRol>().Add(new MembresiaRol(membresia.Id, roles[PlantillasRoles.Administrador].Id));

        await db.SaveChangesAsync(ct);
        if (tx is not null)
        {
            await tx.CommitAsync(ct);
        }

        return usuario.Id;
    }

    /// <summary>Crea un usuario con un rol de plantilla en la empresa del contexto (semilla y pruebas).</summary>
    public static async Task<Guid> AgregarUsuarioAsync(
        AppDbContext db, string email, string nombreCompleto, string clave, string rol, CancellationToken ct)
    {
        ValidarClave(clave);
        await using var tx = await IniciarTransaccionSiFaltaAsync(db, ct);
        var rolEntidad = await db.Set<Rol>().SingleAsync(r => r.Nombre == rol, ct);

        var normalizado = Usuario.Normalizar(email);
        var usuario = await db.Set<Usuario>().FirstOrDefaultAsync(u => u.EmailNormalizado == normalizado, ct);
        if (usuario is null)
        {
            usuario = Usuario.Crear(email, nombreCompleto);
            usuario.EstablecerPasswordHash(new PasswordHasher<Usuario>().HashPassword(usuario, clave));
            db.Set<Usuario>().Add(usuario);
        }

        var membresia = Membresia.Crear(usuario.Id);
        db.Set<Membresia>().Add(membresia);
        db.Set<MembresiaRol>().Add(new MembresiaRol(membresia.Id, rolEntidad.Id));
        await db.SaveChangesAsync(ct);
        if (tx is not null)
        {
            await tx.CommitAsync(ct);
        }

        return usuario.Id;
    }

    /// <summary>Las consultas con empresa deben ir en transacción (ADR-019); se abre una si el llamador no la abrió.</summary>
    private static async Task<IDbContextTransaction?> IniciarTransaccionSiFaltaAsync(AppDbContext db, CancellationToken ct) =>
        db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;

    /// <summary>Mínimo 10 caracteres, sin reglas de composición forzadas (P3 §8.1).</summary>
    public static void ValidarClave(string clave)
    {
        if (string.IsNullOrWhiteSpace(clave) || clave.Length < 10)
        {
            throw new ArgumentException("La contraseña debe tener al menos 10 caracteres.", nameof(clave));
        }
    }
}
