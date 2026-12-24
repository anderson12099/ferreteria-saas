using System.Net;
using Ferreteria.Modules.Seguridad.Contratos;

namespace Ferreteria.Modules.Seguridad.Dominio;

internal sealed class Auditoria
{
    private Auditoria()
    {
    }

    public Guid Id { get; private set; }

    public Guid? TenantId { get; private set; }

    public Guid? UsuarioId { get; private set; }

    public DateTimeOffset OcurridoEn { get; private set; }

    public string Accion { get; private set; } = string.Empty;

    public string Entidad { get; private set; } = string.Empty;

    public Guid? EntidadId { get; private set; }

    public string? Antes { get; private set; }

    public string? Despues { get; private set; }

    public IPAddress? Ip { get; private set; }

    public string? CorrelacionId { get; private set; }

    public static Auditoria Crear(EventoAuditoria evento) => new()
    {
        Id = Guid.CreateVersion7(),
        TenantId = evento.EmpresaId,
        UsuarioId = evento.UsuarioId,
        OcurridoEn = DateTimeOffset.UtcNow,
        Accion = evento.Accion,
        Entidad = evento.Entidad,
        EntidadId = evento.EntidadId,
        Antes = evento.Antes,
        Despues = evento.Despues,
        Ip = IPAddress.TryParse(evento.Ip, out var direccion) ? direccion : null,
        CorrelacionId = evento.CorrelacionId,
    };
}