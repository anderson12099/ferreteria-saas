namespace Ferreteria.Modules.Tenancy.Dominio;

/// <summary>Ferretería cliente (tenant). Tabla de plataforma sin RLS (P4 §4.1).</summary>
internal sealed class Empresa
{
    private Empresa()
    {
    }

    public Guid Id { get; private set; }

    public string TipoDocumento { get; private set; } = string.Empty;

    public string NumeroDocumento { get; private set; } = string.Empty;

    public short? DigitoVerificacion { get; private set; }

    public string RazonSocial { get; private set; } = string.Empty;

    public string NombreComercial { get; private set; } = string.Empty;

    public string Estado { get; private set; } = EstadosEmpresa.Prueba;

    public string ZonaHoraria { get; private set; } = "America/Bogota";

    public string Moneda { get; private set; } = "COP";

    public DateTimeOffset CreadoEn { get; private set; }

    public static Empresa Crear(string tipoDocumento, string numeroDocumento, short? digitoVerificacion, string razonSocial, string nombreComercial)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tipoDocumento);
        ArgumentException.ThrowIfNullOrWhiteSpace(numeroDocumento);
        ArgumentException.ThrowIfNullOrWhiteSpace(razonSocial);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreComercial);

        if (!TiposDocumento.Todos.Contains(tipoDocumento))
        {
            throw new ArgumentException($"Tipo de documento no válido: {tipoDocumento}.", nameof(tipoDocumento));
        }

        return new Empresa
        {
            Id = Guid.CreateVersion7(),
            TipoDocumento = tipoDocumento,
            NumeroDocumento = numeroDocumento.Trim(),
            DigitoVerificacion = digitoVerificacion,
            RazonSocial = razonSocial.Trim(),
            NombreComercial = nombreComercial.Trim(),
            CreadoEn = DateTimeOffset.UtcNow,
        };
    }
}

internal static class EstadosEmpresa
{
    public const string Prueba = "prueba";
    public const string Activa = "activa";
    public const string Suspendida = "suspendida";
    public const string Cancelada = "cancelada";
}

internal static class TiposDocumento
{
    public static readonly string[] Todos = ["NIT", "CC", "CE"];
}
