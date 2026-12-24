using Ferreteria.Modules.Seguridad.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ferreteria.Modules.Seguridad.Persistencia;

internal sealed class AuditoriaConfiguracion : IEntityTypeConfiguration<Auditoria>
{
    public void Configure(EntityTypeBuilder<Auditoria> builder)
    {
        builder.ToTable("auditoria", Esquema.Seg);
        builder.HasKey(auditoria => auditoria.Id);
        builder.Property(auditoria => auditoria.Id).ValueGeneratedNever();
        builder.Property(auditoria => auditoria.Accion).IsRequired();
        builder.Property(auditoria => auditoria.Entidad).IsRequired();
        builder.Property(auditoria => auditoria.Antes).HasColumnType("jsonb");
        builder.Property(auditoria => auditoria.Despues).HasColumnType("jsonb");
        builder.Property(auditoria => auditoria.Ip).HasColumnType("inet");
        builder.Property(auditoria => auditoria.OcurridoEn).IsRequired();
        builder.HasIndex(auditoria => new { auditoria.TenantId, auditoria.OcurridoEn });
    }
}