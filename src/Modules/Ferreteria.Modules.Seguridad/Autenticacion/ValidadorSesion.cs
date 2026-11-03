using System.Globalization;
using Ferreteria.Modules.Seguridad.Dominio;
using Ferreteria.SharedKernel.Datos;
using Ferreteria.SharedKernel.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.Modules.Seguridad.Autenticacion;

/// <summary>
/// Revalida la cookie (ADR-023): vencimiento absoluto de 7 días y, cada 5 minutos, que el usuario siga activo,
/// que su sello de seguridad no haya cambiado y que la membresía de la empresa activa siga utilizable.
/// </summary>
internal static class ValidadorSesion
{
    public static readonly TimeSpan VencimientoAbsoluto = TimeSpan.FromDays(7);
    public static readonly TimeSpan IntervaloRevalidacion = TimeSpan.FromMinutes(5);
    private const string ClaveUltimaValidacion = "ultima_validacion";

    public static async Task ValidarAsync(CookieValidatePrincipalContext contexto)
    {
        var principal = contexto.Principal;
        var reloj = contexto.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
        var ahora = reloj.GetUtcNow();

        if (principal is null
            || !long.TryParse(principal.FindFirst(Reclamos.InicioSesion)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var inicio)
            || ahora - DateTimeOffset.FromUnixTimeSeconds(inicio) > VencimientoAbsoluto)
        {
            await RechazarAsync(contexto);
            return;
        }

        if (contexto.Properties.Items.TryGetValue(ClaveUltimaValidacion, out var texto)
            && long.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ultima)
            && ahora - DateTimeOffset.FromUnixTimeSeconds(ultima) < IntervaloRevalidacion)
        {
            return;
        }

        if (!Guid.TryParse(principal.FindFirst(Reclamos.Usuario)?.Value, out var usuarioId))
        {
            await RechazarAsync(contexto);
            return;
        }

        var servicios = contexto.HttpContext.RequestServices;
        var db = servicios.GetRequiredService<AppDbContext>();
        var usuario = await db.Set<Usuario>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId);
        if (usuario is null || !usuario.Activo || usuario.SelloSeguridad != principal.FindFirst(Reclamos.SelloSeguridad)?.Value)
        {
            await RechazarAsync(contexto);
            return;
        }

        if (Guid.TryParse(principal.FindFirst(Reclamos.Membresia)?.Value, out var membresiaId))
        {
            var membresias = await servicios.GetRequiredService<ServicioMembresias>().DeUsuarioAsync(usuarioId, contexto.HttpContext.RequestAborted);
            if (!membresias.Any(m => m.MembresiaId == membresiaId && m.Utilizable))
            {
                await RechazarAsync(contexto);
                return;
            }
        }

        contexto.Properties.Items[ClaveUltimaValidacion] = ahora.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        contexto.ShouldRenew = true;
    }

    private static async Task RechazarAsync(CookieValidatePrincipalContext contexto)
    {
        contexto.RejectPrincipal();
        await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
