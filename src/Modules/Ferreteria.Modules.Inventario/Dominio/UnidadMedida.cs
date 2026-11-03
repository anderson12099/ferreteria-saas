namespace Ferreteria.Modules.Inventario.Dominio;

/// <summary>Catálogo global de unidades (P4 §4.3). Sin tenant_id: es igual para todas las empresas.</summary>
internal sealed class UnidadMedida
{
    private UnidadMedida()
    {
    }

    public UnidadMedida(string codigo, string nombre, bool permiteDecimales)
    {
        Codigo = codigo;
        Nombre = nombre;
        PermiteDecimales = permiteDecimales;
    }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Metros, kilos y libras sí (venta por medida o peso, ADR-029); unidades no.</summary>
    public bool PermiteDecimales { get; private set; }
}
