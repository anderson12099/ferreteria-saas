using Ferreteria.SharedKernel.Seguridad;

namespace Ferreteria.Modules.Seguridad.Contratos;

/// <summary>Plantillas de roles al crear una empresa (P4 §4.2, RN-SEG-002). Bodeguero eliminado.</summary>
public static class PlantillasRoles
{
    public const string Administrador = "Administrador";
    public const string General = "General";
    public const string Cajero = "Cajero";

    public static readonly IReadOnlyDictionary<string, (string Descripcion, string[] Permisos)> Todas =
        new Dictionary<string, (string, string[])>
        {
            [Administrador] = ("Dueño del sistema en la ferretería: todos los permisos",
                CatalogoPermisos.Todos.Select(p => p.Codigo).ToArray()),
            [General] = ("Vende y consulta; no modifica productos, precios ni inventario", new[]
            {
                CatalogoPermisos.SucursalesVer, CatalogoPermisos.ProductosVer, CatalogoPermisos.InventarioVer,
                CatalogoPermisos.Vender, CatalogoPermisos.CajaOperar, CatalogoPermisos.VentasVer, CatalogoPermisos.ReportesVer,
                CatalogoPermisos.MarcaVer,
            }),
            [Cajero] = ("Vende y maneja su caja", new[]
            {
                CatalogoPermisos.ProductosVer, CatalogoPermisos.Vender, CatalogoPermisos.CajaOperar, CatalogoPermisos.VentasVer,
                CatalogoPermisos.MarcaVer,
            }),
        };
}
