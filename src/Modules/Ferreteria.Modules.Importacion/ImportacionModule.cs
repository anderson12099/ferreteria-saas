using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.Modules.Importacion;

/// <summary>Registro del módulo IMP. Las funcionalidades se agregan desde P11.</summary>
public static class ImportacionModule
{
    public const string Codigo = "IMP";

    public static IServiceCollection AddImportacionModule(this IServiceCollection services) => services;
}
