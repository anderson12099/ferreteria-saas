using Ferreteria.Modules.Tenancy.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ferreteria.Modules.Tenancy.Persistencia;

internal sealed class BodegaConfiguracion : IEntityTypeConfiguration<Bodega>
{
    public void Configure(EntityTypeBuilder<Bodega> b)
    {
        b.ToTable("bodega", Esquema.Ten);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasAlternateKey(x => new { x.TenantId, x.Id });

        b.Property(x => x.Codigo).IsRequired();
        b.Property(x => x.Nombre).IsRequired();
        b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();

        // Una sola bodega principal por sucursal.
        b.HasIndex(x => new { x.TenantId, x.SucursalId }).IsUnique().HasFilter("es_principal");

        b.HasOne<Empresa>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);

        // FK compuesta: una bodega solo puede pertenecer a una sucursal de su misma empresa (prueba T5).
        b.HasOne<Sucursal>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.SucursalId })
            .HasPrincipalKey(s => new { s.TenantId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
