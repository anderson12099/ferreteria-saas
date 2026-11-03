using Ferreteria.Modules.Tenancy.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ferreteria.Modules.Tenancy.Persistencia;

internal sealed class EmpresaConfiguracion : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> b)
    {
        b.ToTable("empresa", Esquema.Ten, t =>
        {
            t.HasCheckConstraint("ck_empresa_tipo_documento", "tipo_documento in ('NIT','CC','CE')");
            t.HasCheckConstraint("ck_empresa_estado", "estado in ('prueba','activa','suspendida','cancelada')");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TipoDocumento).IsRequired();
        b.Property(x => x.NumeroDocumento).IsRequired();
        b.Property(x => x.RazonSocial).IsRequired();
        b.Property(x => x.NombreComercial).IsRequired();
        b.Property(x => x.Estado).IsRequired();
        b.Property(x => x.ZonaHoraria).IsRequired();
        b.Property(x => x.Moneda).IsRequired().HasMaxLength(3).IsFixedLength();
        b.HasIndex(x => new { x.TipoDocumento, x.NumeroDocumento }).IsUnique();
    }
}
