using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.Modules.Pos;

/// <summary>Registro del módulo POS. Las funcionalidades se agregan desde P11.</summary>
public static class PosModule
{
    public const string Codigo = "POS";

    public static IServiceCollection AddPosModule(this IServiceCollection services) => services;
}
