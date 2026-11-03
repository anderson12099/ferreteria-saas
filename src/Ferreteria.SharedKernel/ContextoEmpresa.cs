namespace Ferreteria.SharedKernel;

/// <summary>
/// Contexto de empresa por petición (scoped). Lo establece la autenticación (P10.3) una sola vez;
/// intentar cambiarlo a otra empresa dentro de la misma petición es un error de programación.
/// </summary>
public sealed class ContextoEmpresa : IContextoEmpresa
{
    public Guid? EmpresaId { get; private set; }

    public Guid? UsuarioId { get; private set; }

    public void Establecer(Guid empresaId, Guid? usuarioId = null)
    {
        if (empresaId == Guid.Empty)
        {
            throw new ArgumentException("La empresa no puede ser vacía.", nameof(empresaId));
        }

        if (EmpresaId is not null && EmpresaId != empresaId)
        {
            throw new InvalidOperationException("El contexto de empresa ya fue establecido para otra empresa en esta petición.");
        }

        EmpresaId = empresaId;
        UsuarioId = usuarioId;
    }
}
