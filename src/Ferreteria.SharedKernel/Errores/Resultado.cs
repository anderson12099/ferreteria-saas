namespace Ferreteria.SharedKernel.Errores;

/// <summary>Resultado de una operación de negocio: valor o error esperado, sin excepciones (ADR-016).</summary>
public sealed class Resultado<T>
{
    private Resultado(T? valor, ErrorNegocio? error)
    {
        Valor = valor;
        Error = error;
    }

    public T? Valor { get; }

    public ErrorNegocio? Error { get; }

    public bool Exito => Error is null;

    public static Resultado<T> Ok(T valor) => new(valor, null);

    public static Resultado<T> Falla(ErrorNegocio error) => new(default, error);

    public static implicit operator Resultado<T>(ErrorNegocio error) => Falla(error);
}
