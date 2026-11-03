using Ferreteria.SharedKernel.Datos;

namespace Ferreteria.Modules.Seguridad.Dominio;

/// <summary>Rol definido por cada empresa (ADR-032).</summary>
internal sealed class Rol : IEntidadEmpresa
{
    private Rol()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string? Descripcion { get; private set; }

    /// <summary>Creado desde plantilla: no se elimina.</summary>
    public bool EsSistema { get; private set; }

    public static Rol CrearDeSistema(string nombre, string descripcion) =>
        new() { Id = Guid.CreateVersion7(), Nombre = nombre, Descripcion = descripcion, EsSistema = true };
}

internal sealed class RolPermiso : IEntidadEmpresa
{
    private RolPermiso()
    {
    }

    public RolPermiso(Guid rolId, string permisoCodigo)
    {
        RolId = rolId;
        PermisoCodigo = permisoCodigo;
    }

    public Guid TenantId { get; private set; }

    public Guid RolId { get; private set; }

    public string PermisoCodigo { get; private set; } = string.Empty;
}

internal sealed class MembresiaRol : IEntidadEmpresa
{
    private MembresiaRol()
    {
    }

    public MembresiaRol(Guid membresiaId, Guid rolId)
    {
        MembresiaId = membresiaId;
        RolId = rolId;
    }

    public Guid TenantId { get; private set; }

    public Guid MembresiaId { get; private set; }

    public Guid RolId { get; private set; }
}
