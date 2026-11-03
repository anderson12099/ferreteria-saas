using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.Modules.Inventario;

/// <summary>Registro del módulo INV. Las funcionalidades se agregan desde P11.</summary>
public static class InventarioModule
{
    public const string Codigo = "INV";

    public static IServiceCollection AddInventarioModule(this IServiceCollection services) => services;
}
