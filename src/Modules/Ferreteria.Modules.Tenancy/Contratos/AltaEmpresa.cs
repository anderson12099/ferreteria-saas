using Ferreteria.Modules.Tenancy.Dominio;
using Ferreteria.SharedKernel;
using Ferreteria.SharedKernel.Datos;
using Microsoft.EntityFrameworkCore;

namespace Ferreteria.Modules.Tenancy.Contratos;

public sealed record DatosAltaEmpresa(
    string TipoDocumento,
    string NumeroDocumento,
    short? DigitoVerificacion,
    string RazonSocial,
    string NombreComercial,
    string NombreSucursalPrincipal = "Principal");

/// <summary>
/// Alta de una empresa con su sucursal principal y su bodega (ADR-035). Escribe ten.empresa, que la aplicación
/// no puede modificar: se ejecuta con el rol propietario (semilla) o, en el futuro, con el rol de plataforma.
/// Deja el contexto establecido en la empresa nueva, listo para el aprovisionamiento de seguridad.
/// </summary>
public static class AltaEmpresa
{
    public static Task<Guid?> BuscarIdAsync(
        AppDbContext db, string tipoDocumento, string numeroDocumento, CancellationToken ct) =>
        db.Set<Empresa>()
            .Where(e => e.TipoDocumento == tipoDocumento && e.NumeroDocumento == numeroDocumento.Trim())
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(ct);

    public static async Task<Guid> CrearAsync(AppDbContext db, ContextoEmpresa contexto, DatosAltaEmpresa datos, CancellationToken ct)
    {
        if (contexto.EmpresaId is not null)
        {
            throw new InvalidOperationException("El alta de empresa debe empezar sin contexto de empresa.");
        }

        var existente = await db.Set<Empresa>()
            .Where(e => e.TipoDocumento == datos.TipoDocumento && e.NumeroDocumento == datos.NumeroDocumento.Trim())
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(ct);
        if (existente is { } id)
        {
            throw new InvalidOperationException($"Ya existe una empresa con {datos.TipoDocumento} {datos.NumeroDocumento} ({id}).");
        }

        var empresa = Empresa.Crear(datos.TipoDocumento, datos.NumeroDocumento, datos.DigitoVerificacion, datos.RazonSocial, datos.NombreComercial);
        db.Set<Empresa>().Add(empresa);
        await db.SaveChangesAsync(ct);

        contexto.Establecer(empresa.Id);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var sucursal = Sucursal.Crear("SUC01", datos.NombreSucursalPrincipal);
        db.Set<Sucursal>().Add(sucursal);
        db.Set<Bodega>().Add(Bodega.CrearPrincipal(sucursal.Id, "BOD01", "Bodega " + datos.NombreSucursalPrincipal));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return empresa.Id;
    }
}
