using Ferreteria.Api.Configuracion;
using Ferreteria.Api.Salud;
using Ferreteria.Composicion;
using Ferreteria.Modules.Importacion;
using Ferreteria.Modules.Configuracion;
using Ferreteria.Modules.Inventario;
using Ferreteria.Modules.Pos;
using Ferreteria.Modules.Reportes;
using Ferreteria.Modules.Seguridad;
using Ferreteria.Modules.Tenancy;
using Ferreteria.SharedKernel;
using Ferreteria.SharedKernel.Datos;
using Ferreteria.SharedKernel.Web;
using Serilog;
using Serilog.Formatting.Compact;
using Swashbuckle.AspNetCore.SwaggerUI;

var builder = WebApplication.CreateBuilder(args);

// En contenedores (Docker/Vercel) el puerto llega por la variable PORT (P8 §2.2).
var puerto = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(puerto))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{puerto}");
}

builder.Services
    .AddOptions<AppOptions>()
    .Bind(builder.Configuration.GetSection(AppOptions.Seccion))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var ambiente = builder.Configuration[$"{AppOptions.Seccion}:Ambiente"] ?? "Local";
var esLocal = ambiente == "Local";

// Logs estructurados (ADR-009): JSON compacto en Demo/Producción, texto legible en Local.
builder.Services.AddSerilog((servicios, logs) =>
{
    logs.ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("ambiente", ambiente);
    if (esLocal)
    {
        logs.WriteTo.Console();
    }
    else
    {
        logs.WriteTo.Console(new RenderedCompactJsonFormatter());
    }
});

builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = c =>
    c.ProblemDetails.Extensions["correlacion"] = c.HttpContext.TraceIdentifier);
builder.Services.AddOpenApi();
builder.Services.AddSingleton<IVerificadorBaseDatos, VerificadorBaseDatos>();

// Datos (ADR-013, ADR-019): contexto de empresa por petición y un AppDbContext por petición.
builder.Services.AddScoped<ContextoEmpresa>();
builder.Services.AddScoped<IContextoEmpresa>(sp => sp.GetRequiredService<ContextoEmpresa>());
builder.Services.AddSingleton(ModulosDelSistema.Todos);
builder.Services.AddDbContext<AppDbContext>((sp, opciones) =>
    ConfiguracionDatos.Configurar(
        opciones,
        sp.GetRequiredService<IConfiguration>().GetConnectionString("App")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:App.")));

// Módulos del MVP (ADR-011)
builder.Services
    .AddTenancyModule()
    .AddSeguridadModule(cookieSegura: !esLocal)
    .AddConfiguracionModule()
    .AddInventarioModule()
    .AddImportacionModule()
    .AddPosModule()
    .AddReportesModule();

var app = builder.Build();

app.UseMiddleware<CorrelacionMiddleware>();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!esLocal)
{
    app.UseHsts();
}

app.UseMiddleware<EncabezadosSeguridadMiddleware>();

if (app.Environment.IsDevelopment())
{
    // Swagger UI solo en desarrollo: http://localhost:5080/swagger
    // Es middleware (no endpoint) y va antes de la autorización: la política por defecto exige sesión
    // incluso en rutas sin endpoint, y la página respondería 401.
    // El interceptor copia la cookie XSRF-TOKEN al encabezado X-XSRF-TOKEN (antiforgery, ADR-023),
    // así los POST/PUT/DELETE funcionan después de iniciar sesión desde el mismo Swagger.
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "Ferretería API");
        o.RoutePrefix = "swagger";
        o.UseRequestInterceptor(
            "(req) => { const m = document.cookie.match(/(?:^|; )XSRF-TOKEN=([^;]*)/); " +
            "if (m) { req.headers['X-XSRF-TOKEN'] = decodeURIComponent(m[1]); } req.credentials = 'include'; return req; }");
    });
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<ContextoEmpresaMiddleware>();
app.UseMiddleware<AntiforgeryApiMiddleware>();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapSaludEndpoints();
app.MapSeguridadEndpoints();
app.MapConfiguracionEndpoints();
app.MapTenancyEndpoints();

await VerificacionInicio.EjecutarAsync(app);

await app.RunAsync();

/// <summary>Expuesto para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program
{
}
