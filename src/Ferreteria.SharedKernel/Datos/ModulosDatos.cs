using System.Reflection;

namespace Ferreteria.SharedKernel.Datos;

/// <summary>Ensamblados de los módulos cuyas configuraciones de EF Core forman el modelo (ADR-013).</summary>
public sealed class ModulosDatos(IReadOnlyList<Assembly> ensamblados)
{
    public IReadOnlyList<Assembly> Ensamblados { get; } = ensamblados;
}
