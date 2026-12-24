using Ferreteria.Modules.Tenancy.Dominio;
using Ferreteria.SharedKernel.Datos;
using Microsoft.EntityFrameworkCore;

namespace Ferreteria.Modules.Tenancy.Contratos;

internal sealed class ConsultaEmpresa(AppDbContext db) : IConsultaEmpresa
{
    public Task<string?> ObtenerNombreComercialAsync(Guid empresaId, CancellationToken cancellationToken) =>
        db.Set<Empresa>()
            .AsNoTracking()
            .Where(empresa => empresa.Id == empresaId)
            .Select(empresa => empresa.NombreComercial)
            .SingleOrDefaultAsync(cancellationToken);
}