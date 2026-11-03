using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ferreteria.SharedKernel.Datos;

/// <summary>
/// Al guardar: asigna tenant_id desde el contexto a toda entidad nueva (ignora cualquier valor enviado por el cliente, prueba T4)
/// e impide cambiar la empresa de una entidad existente.
/// </summary>
public sealed class AsignacionEmpresaInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Aplicar(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Aplicar(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Aplicar(DbContext? db)
    {
        if (db is not AppDbContext app)
        {
            return;
        }

        foreach (EntityEntry entrada in app.ChangeTracker.Entries<IEntidadEmpresa>().ToList())
        {
            var tenant = entrada.Property(nameof(IEntidadEmpresa.TenantId));

            switch (entrada.State)
            {
                case EntityState.Added:
                    tenant.CurrentValue = app.EmpresaId
                        ?? throw new InvalidOperationException(
                            $"No se puede crear {entrada.Metadata.ClrType.Name} sin contexto de empresa.");
                    break;

                case EntityState.Modified when tenant.IsModified:
                    throw new InvalidOperationException(
                        $"No se puede cambiar la empresa de {entrada.Metadata.ClrType.Name}.");
            }
        }
    }
}
