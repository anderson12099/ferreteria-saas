using Ferreteria.Modules.Seguridad.Autenticacion;
using Ferreteria.Modules.Seguridad.Contratos;
using Ferreteria.Modules.Seguridad.Endpoints;
using Ferreteria.SharedKernel.Seguridad;
using Ferreteria.SharedKernel.Web;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.RateLimiting;

namespace Ferreteria.Modules.Seguridad;

/// <summary>Registro del módulo SEG: autenticación por cookie, autorización por permisos y endpoints /api/auth.</summary>
public static class SeguridadModule
{
    public const string Codigo = "SEG";

    /// <param name="cookieSegura">true en Demo y Producción (cookies solo por HTTPS).</param>
    public static IServiceCollection AddSeguridadModule(this IServiceCollection services, bool cookieSegura = true)
    {
        services.AddSingleton(new OpcionesSesion(cookieSegura));
        services.AddSingleton(TimeProvider.System);
        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.AddScoped<ServicioMembresias>();
        services.AddScoped<ServicioPermisos>();
        services.AddScoped<IRegistroAuditoria, RegistroAuditoria>();
        services.AddScoped<Sesiones>();
        services.AddScoped<IAuthorizationHandler, PermisoHandler>();
        services.AddScoped<IValidator<IngresarSolicitud>, IngresarValidador>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.Cookie.Name = "ferreteria.sesion";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = cookieSegura ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
                o.ExpireTimeSpan = TimeSpan.FromHours(12);
                o.SlidingExpiration = true;
                o.Events.OnValidatePrincipal = ValidadorSesion.ValidarAsync;

                // API: sin redirecciones a páginas de login.
                o.Events.OnRedirectToLogin = c => EscribirProblemaAsync(c.HttpContext, 401, "SEG.NO_AUTENTICADO", "Debes iniciar sesión.");
                o.Events.OnRedirectToAccessDenied = c => EscribirProblemaAsync(c.HttpContext, 403, "SEG.SIN_PERMISO", "No tienes permiso para esta acción.");
            });

        services.AddAuthorization(o =>
        {
            // Todo endpoint exige sesión salvo los marcados explícitamente con AllowAnonymous (ADR-020).
            o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            o.AddPolicy(PoliticasBase.ConEmpresa, p => p.RequireAuthenticatedUser().RequireClaim(Reclamos.Empresa));

            foreach (var permiso in CatalogoPermisos.Todos)
            {
                o.AddPolicy(EndpointsExtensions.NombrePoliticaPermiso(permiso.Codigo), p => p
                    .RequireAuthenticatedUser()
                    .RequireClaim(Reclamos.Empresa)
                    .AddRequirements(new PermisoRequirement(permiso.Codigo)));
            }
        });

        services.AddAntiforgery(o =>
        {
            o.HeaderName = "X-XSRF-TOKEN";
            o.Cookie.Name = "ferreteria.af";
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.Cookie.SecurePolicy = cookieSegura ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        });

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(AutenticacionEndpoints.PoliticaLimiteIngreso, http =>
                RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        // Configurable (Seguridad:IntentosIngresoPorMinuto) para pruebas; 10 por IP por defecto.
                        PermitLimit = http.RequestServices.GetRequiredService<IConfiguration>()
                            .GetValue("Seguridad:IntentosIngresoPorMinuto", 10),
                        Window = TimeSpan.FromMinutes(1),
                    }));
        });

        return services;
    }

    public static IEndpointRouteBuilder MapSeguridadEndpoints(this IEndpointRouteBuilder app) => app.MapAutenticacion();

    private static Task EscribirProblemaAsync(HttpContext http, int estado, string codigo, string mensaje)
    {
        http.Response.StatusCode = estado;
        return http.Response.WriteAsJsonAsync(
            new
            {
                type = "about:blank",
                title = estado == 401 ? "No autenticado" : "Acceso denegado",
                status = estado,
                detail = mensaje,
                codigo,
            },
            options: null,
            contentType: "application/problem+json");
    }
}
