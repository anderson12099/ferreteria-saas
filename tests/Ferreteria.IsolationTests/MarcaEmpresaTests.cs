using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Ferreteria.IsolationTests;

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class MarcaEmpresaTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly BaseDatosFixture bd;
    private readonly WebApplicationFactory<Program> fabrica;

    public MarcaEmpresaTests(BaseDatosFixture bd)
    {
        this.bd = bd;
        fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:App", bd.CadenaApp);
            builder.UseSetting("Seguridad:IntentosIngresoPorMinuto", "1000");
        });
    }

    public void Dispose() => fabrica.Dispose();

    [Fact]
    public async Task Marca_se_aísla_por_empresa_y_solo_administrador_puede_cambiarla()
    {
        var administradorA = fabrica.CreateClient();
        var xsrfA = await IngresarAsync(administradorA, BaseDatosFixture.AdminA);

        var predeterminada = await administradorA.GetFromJsonAsync<JsonElement>("/api/cfg/marca", Json);
        Assert.Equal("Ferretería A", predeterminada.GetProperty("nombre").GetString());
        Assert.Null(predeterminada.GetProperty("colorPrimario").GetString());

        var actualizacion = await CambiarMarcaAsync(administradorA, xsrfA, "#185ADB", null);
        Assert.Equal(HttpStatusCode.OK, actualizacion.StatusCode);

        var cajeroA = fabrica.CreateClient();
        var xsrfCajero = await IngresarAsync(cajeroA, BaseDatosFixture.CajeroA);
        var lecturaCajero = await cajeroA.GetFromJsonAsync<JsonElement>("/api/cfg/marca", Json);
        Assert.Equal("#185ADB", lecturaCajero.GetProperty("colorPrimario").GetString());

        var escrituraCajero = await CambiarMarcaAsync(cajeroA, xsrfCajero, "#FFFFFF", "#000000");
        Assert.Equal(HttpStatusCode.Forbidden, escrituraCajero.StatusCode);

        var administradorB = fabrica.CreateClient();
        _ = await IngresarAsync(administradorB, BaseDatosFixture.AdminB);
        var marcaB = await administradorB.GetFromJsonAsync<JsonElement>("/api/cfg/marca", Json);
        Assert.Null(marcaB.GetProperty("colorPrimario").GetString());
        Assert.Null(marcaB.GetProperty("colorSecundario").GetString());
    }

    [Fact]
    public async Task Rechaza_colores_que_no_sean_hexadecimales()
    {
        var cliente = fabrica.CreateClient();
        var xsrf = await IngresarAsync(cliente, BaseDatosFixture.AdminA);

        var respuesta = await CambiarMarcaAsync(cliente, xsrf, "red", "#00FF00");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.Equal("CFG.COLORES_INVALIDOS", cuerpo.GetProperty("codigo").GetString());
    }

    private static async Task<string> IngresarAsync(HttpClient cliente, string correo)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/auth/ingresar", new { email = correo, clave = BaseDatosFixture.Clave });
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return LeerXsrf(respuesta) ?? throw new InvalidOperationException("La respuesta de ingreso no incluyó el token XSRF.");
    }

    private static Task<HttpResponseMessage> CambiarMarcaAsync(HttpClient cliente, string xsrf, string? primario, string? secundario)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Put, "/api/cfg/marca")
        {
            Content = JsonContent.Create(new { colorPrimario = primario, colorSecundario = secundario }),
        };
        mensaje.Headers.Add("X-XSRF-TOKEN", xsrf);
        return cliente.SendAsync(mensaje);
    }

    private static string? LeerXsrf(HttpResponseMessage respuesta)
    {
        if (!respuesta.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return null;
        }

        var cookie = cookies.FirstOrDefault(valor => valor.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        return cookie is null ? null : Uri.UnescapeDataString(cookie["XSRF-TOKEN=".Length..].Split(';')[0]);
    }
}