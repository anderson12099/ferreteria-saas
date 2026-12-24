using Ferreteria.SharedKernel.Seguridad;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Ferreteria.SharedKernel.Web;

/// <summary>
/// Id de correlación (X-Correlation-Id): lo envía Angular o se genera aquí; se devuelve en la respuesta
/// y acompaña cada log de la petición (P7 §7).
/// </summary>
public sealed class CorrelacionMiddleware(RequestDelegate next, ILogger<CorrelacionMiddleware> logger)
{
    public const string Encabezado = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext http)
    {
        var recibido = http.Request.Headers[Encabezado].ToString();
        var id = !string.IsNullOrWhiteSpace(recibido) && recibido.Length <= 64 && recibido.All(c => char.IsLetterOrDigit(c) || c == '-')
            ? recibido
            : Guid.NewGuid().ToString("N");

        http.TraceIdentifier = id;
        http.Response.Headers[Encabezado] = id;

        using (logger.BeginScope(new Dictionary<string, object> { ["correlacion"] = id }))
        {
            await next(http);
        }
    }
}

/// <summary>
/// Fija el contexto de empresa a partir de la cookie de sesión (claim tid), nunca desde la petición (ADR-018).
/// Va después de UseAuthentication y antes de UseAuthorization.
/// </summary>
public sealed class ContextoEmpresaMiddleware(RequestDelegate next, ILogger<ContextoEmpresaMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext http, ContextoEmpresa contexto)
    {
        Guid? empresa = null;
        Guid? usuario = null;

        if (http.User.Identity?.IsAuthenticated == true)
        {
            usuario = Guid.TryParse(http.User.FindFirst(Reclamos.Usuario)?.Value, out var u) ? u : null;
            // Un nuevo inicio de sesión reemplaza la sesión actual: no hereda la empresa de la cookie anterior
            // (si la heredara, la búsqueda del usuario correría con empresa fijada y sin transacción).
            var esIngreso = http.Request.Path.StartsWithSegments("/api/auth/ingresar");
            if (!esIngreso && Guid.TryParse(http.User.FindFirst(Reclamos.Empresa)?.Value, out var e))
            {
                empresa = e;
                contexto.Establecer(e, usuario);
            }
        }

        using (logger.BeginScope(new Dictionary<string, object?> { ["empresa"] = empresa, ["usuario"] = usuario }))
        {
            await next(http);
        }
    }
}

/// <summary>
/// Antiforgery para la API JSON (ADR-023): toda petición que modifica (POST/PUT/PATCH/DELETE) debe traer el
/// encabezado X-XSRF-TOKEN. Exentos: el inicio de sesión y los endpoints internos protegidos con secreto.
/// </summary>
public sealed class AntiforgeryApiMiddleware(RequestDelegate next)
{
    private static readonly string[] Exentos = ["/api/auth/ingresar", "/api/interno/"];

    public async Task InvokeAsync(HttpContext http, IAntiforgery antiforgery)
    {
        var metodo = http.Request.Method;
        var modifica = HttpMethods.IsPost(metodo) || HttpMethods.IsPut(metodo) || HttpMethods.IsPatch(metodo) || HttpMethods.IsDelete(metodo);
        var ruta = http.Request.Path.Value ?? string.Empty;

        if (modifica
            && ruta.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
            && !Exentos.Any(e => ruta.StartsWith(e, StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(http);
            }
            catch (AntiforgeryValidationException)
            {
                http.Response.StatusCode = StatusCodes.Status400BadRequest;
                await http.Response.WriteAsJsonAsync(
                    new
                    {
                        type = "about:blank",
                        title = "Solicitud no válida",
                        status = 400,
                        detail = "Falta o no es válido el token de seguridad (XSRF). Recarga la página.",
                        codigo = "SEG.CSRF",
                    },
                    options: null,
                    contentType: "application/problem+json");
                return;
            }
        }

        await next(http);
    }
}

/// <summary>Encabezados de seguridad de la API (P3 §8.3). HSTS lo agrega el host en Demo y Producción.</summary>
public sealed class EncabezadosSeguridadMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext http)
    {
        var h = http.Response.Headers;
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "no-referrer";
        // Swagger UI (solo desarrollo) necesita cargar sus scripts y estilos: no se le aplica la CSP estricta de la API.
        if (!http.Request.Path.StartsWithSegments("/swagger"))
        {
            h["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        }

        return next(http);
    }
}
