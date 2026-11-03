using System.ComponentModel.DataAnnotations;

namespace Ferreteria.Api.Configuracion;

/// <summary>Sección "App" de la configuración (P7 §6).</summary>
public sealed class AppOptions
{
    public const string Seccion = "App";

    [Required]
    [AllowedValues("Local", "Demo", "Produccion")]
    public string Ambiente { get; init; } = "Local";

    [Required]
    public string Version { get; init; } = "0.0.0";
}
