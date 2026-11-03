using Ferreteria.Modules.Seguridad.Dominio;
using Ferreteria.SharedKernel;
using Ferreteria.SharedKernel.Datos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.Modules.Seguridad.Autenticacion;

/// <summary>
/// Permisos de una membresía. Se leen en un ámbito propio con la empresa fijada (RLS) y se guardan
/// 60 segundos en caché con clave prefijada por empresa (P3 §4).
/// </summary>
internal sealed class ServicioPermisos(IServiceScopeFactory ambitos, IMemoryCache cache)
{
    private static readonly TimeSpan Duracion = TimeSpan.FromSeconds(60);

    public async Task<IReadOnlySet<string>> ObtenerAsync(Guid empresaId, Guid membresiaId, CancellationToken ct)
    {
        var clave = $"t:{empresaId}:m:{membresiaId}:permisos";
        if (cache.TryGetValue(clave, out IReadOnlySet<string>? enCache) && enCache is not null)
        {
            return enCache;
        }

        await using var ambito = ambitos.CreateAsyncScope();
        ambito.ServiceProvider.GetRequiredService<ContextoEmpresa>().Establecer(empresaId);
        var db = ambito.ServiceProvider.GetRequiredService<AppDbContext>();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var codigos = await (
                from mr in db.Set<MembresiaRol>()
                join rp in db.Set<RolPermiso>() on mr.RolId equals rp.RolId
                where mr.MembresiaId == membresiaId
                select rp.PermisoCodigo)
            .Distinct()
            .ToListAsync(ct);
        await tx.CommitAsync(ct);

        IReadOnlySet<string> permisos = new HashSet<string>(codigos, StringComparer.Ordinal);
        cache.Set(clave, permisos, Duracion);
        return permisos;
    }
}
