using Ferreteria.Api.Configuracion;
using Microsoft.Extensions.Options;

namespace Ferreteria.Api.Salud;

/// <summary>Respuesta de GET /api/salud. Un monitor externo debe validar estado == "ok" (P8 §3).</summary>
public sealed record EstadoSalud(string Estado, string Version, string Ambiente, string BaseDeDatos, bool? RolSinBypassRls);

public static class SaludEndpoints
{
    public static IEndpointRouteBuilder MapSaludEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/salud", async (IVerificadorBaseDatos verificador, IOptions<AppOptions> opciones, CancellationToken ct) =>
            {
                var bd = await verificador.VerificarAsync(ct);
                var ok = bd.Estado == "ok" && bd.RolSinBypassRls == true;
                var config = opciones.Value;
                return TypedResults.Ok(new EstadoSalud(ok ? "ok" : "degradado", config.Version, config.Ambiente, bd.Estado, bd.RolSinBypassRls));
            })
            .WithName("ConsultarSalud")
            .AllowAnonymous();

        return app;
    }
}
