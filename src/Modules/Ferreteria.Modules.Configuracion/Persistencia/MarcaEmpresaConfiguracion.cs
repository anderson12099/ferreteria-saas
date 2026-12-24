using Ferreteria.Modules.Configuracion.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ferreteria.Modules.Configuracion.Persistencia;

internal sealed class MarcaEmpresaConfiguracion : IEntityTypeConfiguration<MarcaEmpresa>
{
    public void Configure(EntityTypeBuilder<MarcaEmpresa> builder)
    {
        builder.ToTable("marca_empresa", Esquema.Cfg);
        builder.HasKey(marca => marca.TenantId);
        builder.Property(marca => marca.TenantId).ValueGeneratedNever();
        builder.Property(marca => marca.LogoRuta).HasMaxLength(300);
        builder.Property(marca => marca.ColorPrimario).HasMaxLength(7);
        builder.Property(marca => marca.ColorSecundario).HasMaxLength(7);
        builder.Property(marca => marca.ActualizadoEn).IsRequired();
        builder.HasOne("Ferreteria.Modules.Tenancy.Dominio.Empresa", navigationName: null)
            .WithMany()
            .HasForeignKey(nameof(MarcaEmpresa.TenantId))
            .HasPrincipalKey("Id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}