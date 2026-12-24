using Ferreteria.Modules.Seguridad.Dominio;
using Ferreteria.SharedKernel.Datos;

namespace Ferreteria.Modules.Seguridad.Contratos;

internal sealed class RegistroAuditoria(AppDbContext db) : IRegistroAuditoria
{
    public void Agregar(EventoAuditoria evento)
    {
        ArgumentNullException.ThrowIfNull(evento);
        db.Set<Auditoria>().Add(Auditoria.Crear(evento));
    }
}