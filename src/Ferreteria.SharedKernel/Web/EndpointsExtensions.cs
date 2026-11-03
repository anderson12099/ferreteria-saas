using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Ferreteria.SharedKernel.Web;

public static class EndpointsExtensions
{
    /// <summary>Exige el permiso indicado (ADR-020). El nombre de política es "permiso:{codigo}".</summary>
    public static TBuilder RequierePermiso<TBuilder>(this TBuilder builder, string permiso)
        where TBuilder : IEndpointConventionBuilder
        => builder.RequireAuthorization(NombrePoliticaPermiso(permiso));

    /// <summary>Exige sesión con empresa activa y ejecuta el endpoint dentro de una transacción (ADR-019).</summary>
    public static RouteGroupBuilder ConEmpresa(this RouteGroupBuilder grupo)
    {
        grupo.RequireAuthorization(PoliticasBase.ConEmpresa);
        grupo.AddEndpointFilter<TransaccionEmpresaFilter>();
        return grupo;
    }

    public static RouteHandlerBuilder Validar<T>(this RouteHandlerBuilder builder)
        where T : class
        => builder.AddEndpointFilter<ValidacionFilter<T>>();

    public static string NombrePoliticaPermiso(string permiso) => "permiso:" + permiso;
}

public static class PoliticasBase
{
    public const string ConEmpresa = "con-empresa";
}
