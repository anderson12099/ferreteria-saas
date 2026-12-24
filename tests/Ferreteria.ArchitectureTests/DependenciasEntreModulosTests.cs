using System.Reflection;
using Ferreteria.Modules.Configuracion;
using Ferreteria.Modules.Importacion;
using Ferreteria.Modules.Inventario;
using Ferreteria.Modules.Pos;
using Ferreteria.Modules.Reportes;
using Ferreteria.Modules.Seguridad;
using Ferreteria.Modules.Tenancy;

namespace Ferreteria.ArchitectureTests;

/// <summary>
/// Verifica las dependencias permitidas entre módulos (P2 §3.1, ADR-011): un solo sentido, sin ciclos,
/// y ningún módulo depende del host de la API.
/// </summary>
public sealed class DependenciasEntreModulosTests
{
    private const string PrefijoModulo = "Ferreteria.Modules.";

    private static readonly Dictionary<Assembly, string[]> Permitidas = new()
    {
        [typeof(TenancyModule).Assembly] = [],
        [typeof(SeguridadModule).Assembly] = ["Ferreteria.Modules.Tenancy"],
        [typeof(ConfiguracionModule).Assembly] = ["Ferreteria.Modules.Seguridad", "Ferreteria.Modules.Tenancy"],
        [typeof(InventarioModule).Assembly] = ["Ferreteria.Modules.Tenancy", "Ferreteria.Modules.Importacion"],
        [typeof(ImportacionModule).Assembly] = [],
        [typeof(PosModule).Assembly] = ["Ferreteria.Modules.Tenancy", "Ferreteria.Modules.Inventario"],
        [typeof(ReportesModule).Assembly] = [],
    };

    [Fact]
    public void Cada_modulo_solo_depende_de_los_modulos_permitidos()
    {
        var violaciones = new List<string>();

        foreach (var (ensamblado, permitidas) in Permitidas)
        {
            var nombre = ensamblado.GetName().Name!;
            var referenciasAModulos = ensamblado
                .GetReferencedAssemblies()
                .Select(r => r.Name!)
                .Where(r => r.StartsWith(PrefijoModulo, StringComparison.Ordinal));

            violaciones.AddRange(referenciasAModulos
                .Where(r => !permitidas.Contains(r))
                .Select(r => $"{nombre} → {r}"));
        }

        Assert.Empty(violaciones);
    }

    [Fact]
    public void Ningun_modulo_depende_del_host_de_la_api()
    {
        var violaciones = Permitidas.Keys
            .Where(a => a.GetReferencedAssemblies().Any(r => r.Name == "Ferreteria.Api"))
            .Select(a => a.GetName().Name!)
            .ToList();

        Assert.Empty(violaciones);
    }
}
