namespace Ferreteria.SharedKernel.Errores;

/// <summary>
/// Error esperado de negocio con código estable MODULO.CODIGO (P2 §7). Se convierte en ProblemDetails
/// con la extensión "codigo", que el frontend traduce a mensajes (P7 §7).
/// </summary>
public sealed record ErrorNegocio(string Codigo, string Mensaje, int Estado = 400)
{
    public static ErrorNegocio NoEncontrado(string codigo, string mensaje) => new(codigo, mensaje, 404);

    public static ErrorNegocio Conflicto(string codigo, string mensaje) => new(codigo, mensaje, 409);

    public static ErrorNegocio Prohibido(string codigo, string mensaje) => new(codigo, mensaje, 403);

    public static ErrorNegocio NoAutenticado(string codigo, string mensaje) => new(codigo, mensaje, 401);
}
