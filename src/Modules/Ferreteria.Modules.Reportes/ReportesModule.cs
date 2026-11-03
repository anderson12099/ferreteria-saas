using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.Modules.Reportes;

/// <summary>Registro del módulo REP. Las funcionalidades se agregan desde P11.</summary>
public static class ReportesModule
{
    public const string Codigo = "REP";

    public static IServiceCollection AddReportesModule(this IServiceCollection services) => services;
}
