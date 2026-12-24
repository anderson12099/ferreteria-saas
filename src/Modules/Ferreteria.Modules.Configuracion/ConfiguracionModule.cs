using Ferreteria.Modules.Configuracion.Endpoints;
using Ferreteria.Modules.Configuracion.Persistencia;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.Modules.Configuracion;

public static class ConfiguracionModule
{
    public const string Codigo = "CFG";

    public static IServiceCollection AddConfiguracionModule(this IServiceCollection services)
    {
        services.AddHttpClient<AlmacenSupabase>();
        return services;
    }

    public static IEndpointRouteBuilder MapConfiguracionEndpoints(this IEndpointRouteBuilder app) => app.MapMarcaEndpoints();
}