namespace Ferreteria.SharedKernel.Seguridad;

public sealed record DefinicionPermiso(string Codigo, string Modulo, string Descripcion);

/// <summary>
/// Catálogo de permisos modulo.recurso.accion (ADR-020). Se carga a seg.permiso por migración y
/// cada código se registra como política de autorización "permiso:{codigo}".
/// Al agregar un permiso aquí hay que generar una migración.
/// </summary>
public static class CatalogoPermisos
{
    public const string SucursalesVer = "ten.sucursales.ver";
    public const string SucursalesGestionar = "ten.sucursales.gestionar";
    public const string EmpresaConfigurar = "ten.empresa.configurar";
    public const string UsuariosVer = "seg.usuarios.ver";
    public const string UsuariosGestionar = "seg.usuarios.gestionar";
    public const string RolesGestionar = "seg.roles.gestionar";
    public const string ProductosVer = "inv.productos.ver";
    public const string ProductosGestionar = "inv.productos.gestionar";
    public const string PreciosGestionar = "inv.precios.gestionar";
    public const string InventarioVer = "inv.inventario.ver";
    public const string InventarioAjustar = "inv.inventario.ajustar";
    public const string Importar = "imp.importar";
    public const string Vender = "pos.vender";
    public const string CajaOperar = "pos.caja.operar";
    public const string VentasVer = "pos.ventas.ver";
    public const string VentasAnular = "pos.ventas.anular";
    public const string DevolucionesRegistrar = "pos.devoluciones.registrar";
    public const string DescuentosAutorizar = "pos.descuentos.autorizar";
    public const string ReportesVer = "rep.reportes.ver";
    public const string MarcaVer = "cfg.marca.ver";
    public const string MarcaGestionar = "cfg.marca.gestionar";

    public static readonly IReadOnlyList<DefinicionPermiso> Todos =
    [
        new(SucursalesVer, "TEN", "Ver sucursales"),
        new(SucursalesGestionar, "TEN", "Crear y editar sucursales"),
        new(EmpresaConfigurar, "TEN", "Configurar la empresa"),
        new(UsuariosVer, "SEG", "Ver usuarios"),
        new(UsuariosGestionar, "SEG", "Crear, editar y desactivar usuarios"),
        new(RolesGestionar, "SEG", "Gestionar roles y permisos"),
        new(ProductosVer, "INV", "Consultar productos y precios"),
        new(ProductosGestionar, "INV", "Crear y editar productos"),
        new(PreciosGestionar, "INV", "Cambiar precios"),
        new(InventarioVer, "INV", "Consultar existencias y kárdex"),
        new(InventarioAjustar, "INV", "Ajustar inventario"),
        new(Importar, "IMP", "Importar productos desde Excel"),
        new(Vender, "POS", "Registrar ventas"),
        new(CajaOperar, "POS", "Abrir y cerrar caja"),
        new(VentasVer, "POS", "Consultar ventas"),
        new(VentasAnular, "POS", "Anular ventas"),
        new(DevolucionesRegistrar, "POS", "Registrar devoluciones"),
        new(DescuentosAutorizar, "POS", "Autorizar descuentos"),
        new(ReportesVer, "REP", "Consultar reportes"),
        new(MarcaVer, "CFG", "Consultar la marca de la empresa"),
        new(MarcaGestionar, "CFG", "Cambiar el logotipo y colores de la empresa"),
    ];
}
