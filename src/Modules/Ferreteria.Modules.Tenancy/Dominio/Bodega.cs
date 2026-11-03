using Ferreteria.SharedKernel.Datos;

namespace Ferreteria.Modules.Tenancy.Dominio;

/// <summary>Lugar donde se guarda inventario. MVP: una por sucursal, creada con ella (ADR-035).</summary>
internal sealed class Bodega : IEntidadEmpresa
{
    private Bodega()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid SucursalId { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public bool EsPrincipal { get; private set; }

    public bool PermiteVenta { get; private set; } = true;

    public bool Activa { get; private set; } = true;

    public DateTimeOffset CreadoEn { get; private set; }

    public static Bodega CrearPrincipal(Guid sucursalId, string codigo, string nombre)
    {
        if (sucursalId == Guid.Empty)
        {
            throw new ArgumentException("La sucursal es obligatoria.", nameof(sucursalId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        return new Bodega
        {
            Id = Guid.CreateVersion7(),
            SucursalId = sucursalId,
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
            EsPrincipal = true,
            CreadoEn = DateTimeOffset.UtcNow,
        };
    }
}
