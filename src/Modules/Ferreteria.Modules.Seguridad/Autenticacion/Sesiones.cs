using System.Globalization;
using System.Security.Claims;
using Ferreteria.Modules.Seguridad.Dominio;
using Ferreteria.SharedKernel.Seguridad;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace Ferreteria.Modules.Seguridad.Autenticacion;

/// <summary>Emisión y cierre de la cookie de sesión (ADR-007, ADR-023).</summary>
internal sealed class Sesiones(IAntiforgery antiforgery, OpcionesSesion opciones, TimeProvider reloj)
{
    public const string CookieCsrf = "XSRF-TOKEN";

    public async Task IniciarAsync(HttpContext http, Usuario usuario, MembresiaResumen? membresia, long? inicioOriginal = null)
    {
        var inicio = inicioOriginal ?? reloj.GetUtcNow().ToUnixTimeSeconds();
        var claims = new List<Claim>
        {
            new(Reclamos.Usuario, usuario.Id.ToString()),
            new(Reclamos.Nombre, usuario.NombreCompleto),
            new(Reclamos.Correo, usuario.Email),
            new(Reclamos.SelloSeguridad, usuario.SelloSeguridad),
            new(Reclamos.InicioSesion, inicio.ToString(CultureInfo.InvariantCulture)),
        };

        if (membresia is not null)
        {
            claims.Add(new Claim(Reclamos.Empresa, membresia.EmpresaId.ToString()));
            claims.Add(new Claim(Reclamos.Membresia, membresia.MembresiaId.ToString()));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme, Reclamos.Nombre, "role"));

        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true, AllowRefresh = true });

        // El token antiforgery queda ligado a la identidad: se emite de nuevo para la sesión nueva.
        http.User = principal;
        EmitirTokenCsrf(http);
    }

    public async Task CerrarAsync(HttpContext http)
    {
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        http.Response.Cookies.Delete(CookieCsrf);
    }

    /// <summary>Cookie legible por Angular (XSRF-TOKEN); Angular la devuelve en el encabezado X-XSRF-TOKEN.</summary>
    public void EmitirTokenCsrf(HttpContext http)
    {
        var tokens = antiforgery.GetAndStoreTokens(http);
        http.Response.Cookies.Append(CookieCsrf, tokens.RequestToken ?? string.Empty, new CookieOptions
        {
            HttpOnly = false,
            SameSite = SameSiteMode.Lax,
            Secure = opciones.CookieSegura,
            Path = "/",
        });
    }
}

/// <summary>Opciones de la sesión según el ambiente: en Demo y Producción las cookies exigen HTTPS.</summary>
public sealed record OpcionesSesion(bool CookieSegura);
