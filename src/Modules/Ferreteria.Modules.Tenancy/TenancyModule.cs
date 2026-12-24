using Ferreteria.Modules.Tenancy.Endpoints;
using Ferreteria.Modules.Tenancy.Contratos;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.Modules.Tenancy;

/// <summary>Registro del módulo TEN (empresas, sucursales, bodegas, planes).</summary>
public static class TenancyModule
{
    public const string Codigo = "TEN";

    public static IServiceCollection AddTenancyModule(this IServiceCollection services) =>
        services.AddScoped<IConsultaEmpresa, ConsultaEmpresa>();

    public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder app) => app.MapSucursales();
}
