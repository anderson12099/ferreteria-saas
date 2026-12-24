namespace Ferreteria.Modules.Seguridad.Contratos;

public sealed record EventoAuditoria(
    Guid EmpresaId,
    Guid? UsuarioId,
    string Accion,
    string Entidad,
    Guid EntidadId,
    string? Antes,
    string? Despues,
    string? Ip,
    string? CorrelacionId);

public interface IRegistroAuditoria
{
    void Agregar(EventoAuditoria evento);
}