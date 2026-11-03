using Npgsql;

namespace Ferreteria.Api.Salud;

/// <param name="Estado">"ok", "error" o "no_configurada".</param>
/// <param name="RolSinBypassRls">true si el rol de la conexión respeta RLS; null si no se pudo verificar.</param>
public sealed record ResultadoBaseDatos(string Estado, bool? RolSinBypassRls);

public interface IVerificadorBaseDatos
{
    Task<ResultadoBaseDatos> VerificarAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Verifica la conexión y que el rol NO sea superusuario ni tenga BYPASSRLS (ADR-019, R-P3-2).
/// </summary>
internal sealed class VerificadorBaseDatos(IConfiguration configuracion, ILogger<VerificadorBaseDatos> logger)
    : IVerificadorBaseDatos
{
    private const string ConsultaRol =
        "select rolsuper or rolbypassrls from pg_roles where rolname = current_user";

    public async Task<ResultadoBaseDatos> VerificarAsync(CancellationToken cancellationToken)
    {
        var cadena = configuracion.GetConnectionString("App");
        if (string.IsNullOrWhiteSpace(cadena))
        {
            return new ResultadoBaseDatos("no_configurada", null);
        }

        try
        {
            await using var conexion = new NpgsqlConnection(cadena);
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new NpgsqlCommand(ConsultaRol, conexion);
            var saltaRls = await comando.ExecuteScalarAsync(cancellationToken) is true;
            return new ResultadoBaseDatos("ok", !saltaRls);
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or InvalidOperationException)
        {
            logger.LogError(ex, "No se pudo verificar la base de datos");
            return new ResultadoBaseDatos("error", null);
        }
    }
}
