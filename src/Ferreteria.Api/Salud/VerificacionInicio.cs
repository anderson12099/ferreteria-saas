using Ferreteria.Api.Configuracion;
using Microsoft.Extensions.Options;

namespace Ferreteria.Api.Salud;

/// <summary>
/// En Demo y Producción la API no arranca si la base no responde o si el rol salta RLS (R-P3-2).
/// En Local solo se informa por /api/salud.
/// </summary>
internal static class VerificacionInicio
{
    public static async Task EjecutarAsync(WebApplication app)
    {
        var opciones = app.Services.GetRequiredService<IOptions<AppOptions>>().Value;
        if (opciones.Ambiente == "Local")
        {
            return;
        }

        var bd = await app.Services.GetRequiredService<IVerificadorBaseDatos>().VerificarAsync(CancellationToken.None);
        if (bd.Estado != "ok")
        {
            throw new InvalidOperationException("La base de datos no está disponible o no está configurada (ConnectionStrings:App).");
        }

        if (bd.RolSinBypassRls != true)
        {
            throw new InvalidOperationException("El rol de la base de datos salta RLS. Use el rol app_runtime (ADR-019).");
        }
    }
}
