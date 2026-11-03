using Ferreteria.SharedKernel.Datos;

namespace Ferreteria.Modules.Tenancy.Dominio;

/// <summary>Punto físico de la empresa (P4 §4.1).</summary>
internal sealed class Sucursal : IEntidadEmpresa
{
    private Sucursal()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public string? Direccion { get; private set; }

    public string? Ciudad { get; private set; }

    public string? Telefono { get; private set; }

    public bool Activa { get; private set; } = true;

    public DateTimeOffset CreadoEn { get; private set; }

    /// <summary>La empresa (tenant_id) la asigna el interceptor desde el contexto, nunca el llamador (ADR-017).</summary>
    public static Sucursal Crear(string codigo, string nombre, string? direccion = null, string? ciudad = null, string? telefono = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        return new Sucursal
        {
            Id = Guid.CreateVersion7(),
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
            Direccion = direccion,
            Ciudad = ciudad,
            Telefono = telefono,
            CreadoEn = DateTimeOffset.UtcNow,
        };
    }

    public void Renombrar(string nombre)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);
        Nombre = nombre.Trim();
    }
}
