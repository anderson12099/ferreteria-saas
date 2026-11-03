namespace Ferreteria.Modules.Seguridad.Dominio;

/// <summary>Identidad global (P4 §4.2): un correo y una contraseña para todas las empresas del usuario.</summary>
internal sealed class Usuario
{
    public const int IntentosAntesDeBloqueo = 5;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    private Usuario()
    {
    }

    public Guid Id { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string EmailNormalizado { get; private set; } = string.Empty;

    public string NombreCompleto { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    /// <summary>Cambia con la contraseña o al desactivar: invalida las sesiones abiertas (ADR-023).</summary>
    public string SelloSeguridad { get; private set; } = string.Empty;

    public bool DosFactoresHabilitado { get; private set; }

    public DateTimeOffset? BloqueadoHasta { get; private set; }

    public int IntentosFallidos { get; private set; }

    public bool EsPlatformAdmin { get; private set; }

    /// <summary>PIN del Administrador para descuentos, anulaciones y devoluciones (ADR-042).</summary>
    public string? PinAutorizacionHash { get; private set; }

    public bool Activo { get; private set; } = true;

    public DateTimeOffset CreadoEn { get; private set; }

    public static string Normalizar(string email) => email.Trim().ToUpperInvariant();

    public static Usuario Crear(string email, string nombreCompleto)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreCompleto);

        return new Usuario
        {
            Id = Guid.CreateVersion7(),
            Email = email.Trim(),
            EmailNormalizado = Normalizar(email),
            NombreCompleto = nombreCompleto.Trim(),
            SelloSeguridad = NuevoSello(),
            CreadoEn = DateTimeOffset.UtcNow,
        };
    }

    public bool EstaBloqueado(DateTimeOffset ahora) => BloqueadoHasta is { } hasta && hasta > ahora;

    public void EstablecerPasswordHash(string hash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);
        PasswordHash = hash;
        SelloSeguridad = NuevoSello();
    }

    /// <summary>Rehash transparente cuando el algoritmo del framework se actualiza: no invalida sesiones.</summary>
    public void ActualizarHashSinCambiarSello(string hash) => PasswordHash = hash;

    public void RegistrarIntentoFallido(DateTimeOffset ahora)
    {
        IntentosFallidos++;
        if (IntentosFallidos >= IntentosAntesDeBloqueo)
        {
            BloqueadoHasta = ahora.Add(DuracionBloqueo);
            IntentosFallidos = 0;
        }
    }

    public void RegistrarIngresoExitoso()
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
    }

    private static string NuevoSello() => Guid.NewGuid().ToString("N");
}
