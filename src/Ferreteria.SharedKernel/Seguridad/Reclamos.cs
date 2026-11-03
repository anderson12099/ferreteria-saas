namespace Ferreteria.SharedKernel.Seguridad;

/// <summary>Nombres de los claims de la cookie de sesión (ADR-018, ADR-023).</summary>
public static class Reclamos
{
    public const string Usuario = "sub";
    public const string Nombre = "name";
    public const string Correo = "email";
    public const string Empresa = "tid";
    public const string Membresia = "mid";
    public const string SelloSeguridad = "sst";
    public const string InicioSesion = "auth_time";
}
