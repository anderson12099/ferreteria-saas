using Ferreteria.Modules.Importacion;
using Ferreteria.Modules.Configuracion;
using Ferreteria.Modules.Inventario;
using Ferreteria.Modules.Pos;
using Ferreteria.Modules.Reportes;
using Ferreteria.Modules.Seguridad;
using Ferreteria.Modules.Tenancy;
using Ferreteria.SharedKernel.Datos;

namespace Ferreteria.Composicion;

/// <summary>Módulos que aportan entidades al modelo. Al crear un módulo nuevo, agregarlo aquí.</summary>
public static class ModulosDelSistema
{
    public static ModulosDatos Todos { get; } = new(
    [
        typeof(TenancyModule).Assembly,
        typeof(SeguridadModule).Assembly,
        typeof(ConfiguracionModule).Assembly,
        typeof(InventarioModule).Assembly,
        typeof(ImportacionModule).Assembly,
        typeof(PosModule).Assembly,
        typeof(ReportesModule).Assembly,
    ]);
}
