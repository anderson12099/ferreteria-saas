using Ferreteria.Modules.Tenancy.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ferreteria.Modules.Tenancy.Persistencia;

internal sealed class SucursalConfiguracion : IEntityTypeConfiguration<Sucursal>
{
    public void Configure(EntityTypeBuilder<Sucursal> b)
    {
        b.ToTable("sucursal", Esquema.Ten);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();

        // UNIQUE (tenant_id, id): destino de las llaves foráneas compuestas (ADR-017).
        b.HasAlternateKey(x => new { x.TenantId, x.Id });

        b.Property(x => x.Codigo).IsRequired();
        b.Property(x => x.Nombre).IsRequired();
        b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();

        b.HasOne<Empresa>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
    }
}
