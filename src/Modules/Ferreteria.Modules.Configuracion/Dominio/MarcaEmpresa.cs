using Ferreteria.SharedKernel.Datos;
using System.Text.RegularExpressions;

namespace Ferreteria.Modules.Configuracion.Dominio;

internal sealed class MarcaEmpresa : IEntidadEmpresa
{
    private static readonly Regex ColorHex = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private MarcaEmpresa()
    {
    }

    public Guid TenantId { get; private set; }

    public string? LogoRuta { get; private set; }

    public string? ColorPrimario { get; private set; }

    public string? ColorSecundario { get; private set; }

    public DateTimeOffset ActualizadoEn { get; private set; }

    public static MarcaEmpresa Predeterminada(Guid tenantId) => new()
    {
        TenantId = tenantId,
        ActualizadoEn = DateTimeOffset.UtcNow,
    };

    public void ActualizarColores(string? colorPrimario, string? colorSecundario)
    {
        ColorPrimario = NormalizarColor(colorPrimario, nameof(colorPrimario));
        ColorSecundario = NormalizarColor(colorSecundario, nameof(colorSecundario));
        ActualizadoEn = DateTimeOffset.UtcNow;
    }

    public void EstablecerLogo(string? ruta)
    {
        LogoRuta = string.IsNullOrWhiteSpace(ruta) ? null : ruta;
        ActualizadoEn = DateTimeOffset.UtcNow;
    }

    public static bool EsColorValido(string? color) =>
        string.IsNullOrWhiteSpace(color) || ColorHex.IsMatch(color.Trim());

    private static string? NormalizarColor(string? color, string parametro)
    {
        if (string.IsNullOrWhiteSpace(color))
        {
            return null;
        }

        var normalizado = color.Trim();
        if (!ColorHex.IsMatch(normalizado))
        {
            throw new ArgumentException("El color debe tener formato hexadecimal #RRGGBB.", parametro);
        }

        return normalizado.ToUpperInvariant();
    }
}