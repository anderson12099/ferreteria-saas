namespace Ferreteria.Migrations;

/// <summary>
/// Cadena del rol PROPIETARIO (crea tablas y políticas). Nunca se usa en la API, que usa app_runtime (ADR-019).
/// Orden: argumento --conexion, variable ConnectionStrings__Migraciones, valor local de docker-compose.
/// </summary>
internal static class CadenasConexion
{
    public const string Local =
        "Host=localhost;Port=5433;Database=ferreteria;Username=ferreteria_owner;Password=solo_local_owner";

    public static string Propietario(string[] args)
    {
        var indice = Array.IndexOf(args, "--conexion");
        if (indice >= 0 && indice + 1 < args.Length)
        {
            return args[indice + 1];
        }

        return Environment.GetEnvironmentVariable("ConnectionStrings__Migraciones") ?? Local;
    }
}
