using System.Net;
using System.Net.Http.Json;
using Ferreteria.Api.Salud;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Ferreteria.Api.Tests;

public sealed class SaludTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    // Ambiente "Testing": no carga appsettings.Development.json, así que no hay cadena de conexión.
    private HttpClient CrearCliente() => fabrica.WithWebHostBuilder(b => b.UseEnvironment("Testing")).CreateClient();

    [Fact]
    public async Task Salud_responde_200_aunque_no_haya_base_configurada()
    {
        var respuesta = await CrearCliente().GetAsync("/api/salud");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Fact]
    public async Task Salud_sin_base_configurada_reporta_estado_degradado()
    {
        var estado = await CrearCliente().GetFromJsonAsync<EstadoSalud>("/api/salud");

        Assert.NotNull(estado);
        Assert.Equal("degradado", estado.Estado);
        Assert.Equal("no_configurada", estado.BaseDeDatos);
        Assert.Null(estado.RolSinBypassRls);
        Assert.Equal("Local", estado.Ambiente);
    }

    [Fact]
    public async Task Ruta_inexistente_responde_404()
    {
        var respuesta = await CrearCliente().GetAsync("/api/no-existe");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }
}
