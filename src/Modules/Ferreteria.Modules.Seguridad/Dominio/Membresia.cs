using Ferreteria.SharedKernel.Datos;

namespace Ferreteria.Modules.Seguridad.Dominio;

/// <summary>Vínculo usuario ↔ empresa (ADR-018).</summary>
internal sealed class Membresia : IEntidadEmpresa
{
    private Membresia()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid UsuarioId { get; private set; }

    public string Estado { get; private set; } = EstadosMembresia.Activa;

    /// <summary>MVP: true para todos. El alcance por sucursal (membresia_sucursal) llega con el módulo POS.</summary>
    public bool TodasLasSucursales { get; private set; } = true;

    public DateTimeOffset CreadoEn { get; private set; }

    public static Membresia Crear(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(usuarioId));
        }

        return new Membresia { Id = Guid.CreateVersion7(), UsuarioId = usuarioId, CreadoEn = DateTimeOffset.UtcNow };
    }
}

internal static class EstadosMembresia
{
    public const string Activa = "activa";
    public const string Suspendida = "suspendida";
}
