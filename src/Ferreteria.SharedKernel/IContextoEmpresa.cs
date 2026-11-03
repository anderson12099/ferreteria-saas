namespace Ferreteria.SharedKernel;

/// <summary>
/// Empresa y usuario de la petición actual. Se resuelve solo desde la sesión autenticada (ADR-018),
/// nunca desde la URL, el cuerpo o un encabezado.
/// </summary>
public interface IContextoEmpresa
{
    Guid? EmpresaId { get; }

    Guid? UsuarioId { get; }
}
