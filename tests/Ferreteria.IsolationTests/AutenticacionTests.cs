using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ferreteria.Modules.Seguridad.Contratos;
using Ferreteria.SharedKernel.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.IsolationTests;

/// <summary>
/// Autenticación, empresa activa y permisos de punta a punta (API real + PostgreSQL real con app_runtime).
/// Cubre T1 por HTTP, T13 (ningún endpoint anónimo fuera de la lista blanca) y T15 (varias empresas).
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
public sealed class AutenticacionTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly BaseDatosFixture bd;
    private readonly WebApplicationFactory<Program> fabrica;

    public AutenticacionTests(BaseDatosFixture bd)
    {
        this.bd = bd;
        fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:App", bd.CadenaApp);
            b.UseSetting("Seguridad:IntentosIngresoPorMinuto", "1000");
        });
    }

    public void Dispose() => fabrica.Dispose();

    [Fact(DisplayName = "Inicio de sesión con una sola empresa: entra directo con sus permisos")]
    public async Task Ingreso_con_una_empresa()
    {
        var cliente = fabrica.CreateClient();
        var (respuesta, sesion) = await IngresarAsync(cliente, BaseDatosFixture.AdminA);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(bd.EmpresaA, sesion!.Empresa!.Id);
        Assert.False(sesion.RequiereElegirEmpresa);
        Assert.Contains(CatalogoPermisos.SucursalesVer, sesion.Permisos);
        Assert.Contains(CatalogoPermisos.InventarioAjustar, sesion.Permisos); // Administrador: todos
    }

    [Fact(DisplayName = "T1 por HTTP · El administrador de A solo ve las sucursales de A")]
    public async Task Sucursales_solo_de_la_empresa_activa()
    {
        var cliente = fabrica.CreateClient();
        await IngresarAsync(cliente, BaseDatosFixture.AdminA);

        var sucursales = await cliente.GetFromJsonAsync<List<SucursalDto>>("/api/ten/sucursales", Json);

        Assert.NotNull(sucursales);
        Assert.NotEmpty(sucursales);
        Assert.Contains(sucursales, s => s.Id == bd.SucursalA);
        Assert.DoesNotContain(sucursales, s => s.Id == bd.SucursalB);
    }

    [Fact(DisplayName = "Sin el permiso requerido la API responde 403 (Cajero no ve sucursales)")]
    public async Task Sin_permiso_403()
    {
        var cliente = fabrica.CreateClient();
        var (_, sesion) = await IngresarAsync(cliente, BaseDatosFixture.CajeroA);
        Assert.DoesNotContain(CatalogoPermisos.SucursalesVer, sesion!.Permisos);

        var respuesta = await cliente.GetAsync("/api/ten/sucursales");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("SEG.SIN_PERMISO", await CodigoAsync(respuesta));
    }

    [Fact(DisplayName = "Sin sesión la API responde 401")]
    public async Task Sin_sesion_401()
    {
        var respuesta = await fabrica.CreateClient().GetAsync("/api/ten/sucursales");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("SEG.NO_AUTENTICADO", await CodigoAsync(respuesta));
    }

    [Fact(DisplayName = "Contraseña errada y correo inexistente devuelven el mismo error (no se enumeran cuentas)")]
    public async Task Credenciales_invalidas_mismo_mensaje()
    {
        var cliente = fabrica.CreateClient();

        var errada = await cliente.PostAsJsonAsync("/api/auth/ingresar", new { email = BaseDatosFixture.AdminA, clave = "otra-clave-cualquiera" });
        var inexistente = await cliente.PostAsJsonAsync("/api/auth/ingresar", new { email = "nadie@pruebas.co", clave = "otra-clave-cualquiera" });

        Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
        Assert.Equal("SEG.CREDENCIALES", await CodigoAsync(errada));
        Assert.Equal("SEG.CREDENCIALES", await CodigoAsync(inexistente));
    }

    [Fact(DisplayName = "Tras 5 intentos fallidos la cuenta se bloquea aunque luego use la clave correcta")]
    public async Task Bloqueo_por_intentos()
    {
        const string correo = "bloqueo@pruebas.co";
        await bd.CrearUsuarioEnAAsync(correo, PlantillasRoles.Cajero);
        var cliente = fabrica.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            await cliente.PostAsJsonAsync("/api/auth/ingresar", new { email = correo, clave = "clave-incorrecta-1" });
        }

        var (respuesta, _) = await IngresarAsync(cliente, correo);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact(DisplayName = "T15 · Usuario con dos empresas: elige una y solo ve los datos de esa")]
    public async Task Varias_empresas_debe_elegir()
    {
        var cliente = fabrica.CreateClient();
        var (respuesta, sesion) = await IngresarAsync(cliente, BaseDatosFixture.MultiEmpresa);

        Assert.True(sesion!.RequiereElegirEmpresa);
        Assert.Null(sesion.Empresa);
        Assert.Equal(2, sesion.Empresas.Count);

        // Sin empresa activa no hay acceso a datos de negocio.
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/ten/sucursales")).StatusCode);

        var xsrf = LeerXsrf(respuesta);
        var eleccion = await PostConXsrfAsync(cliente, "/api/auth/empresa", new { empresaId = bd.EmpresaB }, xsrf);
        Assert.Equal(HttpStatusCode.OK, eleccion.StatusCode);
        var enB = await eleccion.Content.ReadFromJsonAsync<SesionDto>(Json);
        Assert.Equal(bd.EmpresaB, enB!.Empresa!.Id);

        var sucursales = await cliente.GetFromJsonAsync<List<SucursalDto>>("/api/ten/sucursales", Json);
        Assert.Contains(sucursales!, s => s.Id == bd.SucursalB);
        Assert.DoesNotContain(sucursales!, s => s.Id == bd.SucursalA);

        var ajena = await PostConXsrfAsync(cliente, "/api/auth/empresa", new { empresaId = Guid.NewGuid() }, LeerXsrf(eleccion));
        Assert.Equal(HttpStatusCode.Forbidden, ajena.StatusCode);
        Assert.Equal("SEG.EMPRESA_NO_PERMITIDA", await CodigoAsync(ajena));
    }

    [Fact(DisplayName = "Las peticiones que modifican exigen el token XSRF")]
    public async Task Csrf_obligatorio()
    {
        var cliente = fabrica.CreateClient();
        var (respuesta, _) = await IngresarAsync(cliente, BaseDatosFixture.AdminA);

        var sinToken = await cliente.PostAsync("/api/auth/salir", content: null);
        Assert.Equal(HttpStatusCode.BadRequest, sinToken.StatusCode);
        Assert.Equal("SEG.CSRF", await CodigoAsync(sinToken));

        var conToken = await PostConXsrfAsync(cliente, "/api/auth/salir", new { }, LeerXsrf(respuesta));
        Assert.Equal(HttpStatusCode.NoContent, conToken.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/auth/sesion")).StatusCode);
    }

    [Fact(DisplayName = "T13 · Ningún endpoint es anónimo fuera de la lista blanca")]
    public void Solo_endpoints_anonimos_permitidos()
    {
        string[] permitidos = ["/api/salud", "/api/auth/csrf", "/api/auth/ingresar"];
        _ = fabrica.CreateClient(); // arranca el host
        var fuente = fabrica.Services.GetRequiredService<EndpointDataSource>();

        var anonimos = fuente.Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => "/" + e.RoutePattern.RawText!.TrimStart('/'))
            .ToList();

        Assert.All(anonimos, ruta => Assert.Contains(ruta, permitidos));
    }

    private static async Task<(HttpResponseMessage Respuesta, SesionDto? Sesion)> IngresarAsync(HttpClient cliente, string correo)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/auth/ingresar", new { email = correo, clave = BaseDatosFixture.Clave });
        var sesion = respuesta.IsSuccessStatusCode ? await respuesta.Content.ReadFromJsonAsync<SesionDto>(Json) : null;
        return (respuesta, sesion);
    }

    private static Task<HttpResponseMessage> PostConXsrfAsync(HttpClient cliente, string ruta, object cuerpo, string? xsrf)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, ruta) { Content = JsonContent.Create(cuerpo) };
        if (xsrf is not null)
        {
            mensaje.Headers.Add("X-XSRF-TOKEN", xsrf);
        }

        return cliente.SendAsync(mensaje);
    }

    private static string? LeerXsrf(HttpResponseMessage respuesta)
    {
        if (!respuesta.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return null;
        }

        var cookie = cookies.FirstOrDefault(c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        return cookie is null ? null : Uri.UnescapeDataString(cookie["XSRF-TOKEN=".Length..].Split(';')[0]);
    }

    private static async Task<string?> CodigoAsync(HttpResponseMessage respuesta)
    {
        using var doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return doc.RootElement.TryGetProperty("codigo", out var codigo) ? codigo.GetString() : null;
    }

    private sealed record SucursalDto(Guid Id, string Codigo, string Nombre);

    private sealed record EmpresaDto(Guid Id, string Nombre);

    private sealed record SesionDto(EmpresaDto? Empresa, List<EmpresaDto> Empresas, List<string> Permisos, bool RequiereElegirEmpresa);
}
