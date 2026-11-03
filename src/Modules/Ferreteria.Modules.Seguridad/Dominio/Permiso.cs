namespace Ferreteria.Modules.Seguridad.Dominio;

/// <summary>Catálogo global de permisos, cargado por migración desde CatalogoPermisos (SharedKernel).</summary>
internal sealed class Permiso
{
    private Permiso()
    {
    }

    public Permiso(string codigo, string moduloCodigo, string descripcion)
    {
        Codigo = codigo;
        ModuloCodigo = moduloCodigo;
        Descripcion = descripcion;
    }

    public string Codigo { get; private set; } = string.Empty;

    public string ModuloCodigo { get; private set; } = string.Empty;

    public string Descripcion { get; private set; } = string.Empty;
}
