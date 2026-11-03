using Ferreteria.Modules.Seguridad.Dominio;
using Ferreteria.SharedKernel.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ferreteria.Modules.Seguridad.Persistencia;

internal static class Esquema
{
    public const string Seg = "seg";
}

internal sealed class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.ToTable("usuario", Esquema.Seg);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Email).IsRequired();
        b.Property(x => x.EmailNormalizado).IsRequired();
        b.Property(x => x.NombreCompleto).IsRequired();
        b.Property(x => x.PasswordHash).IsRequired();
        b.Property(x => x.SelloSeguridad).IsRequired();
        b.HasIndex(x => x.EmailNormalizado).IsUnique();
    }
}

internal sealed class MembresiaConfiguracion : IEntityTypeConfiguration<Membresia>
{
    public void Configure(EntityTypeBuilder<Membresia> b)
    {
        b.ToTable("membresia", Esquema.Seg, t =>
            t.HasCheckConstraint("ck_membresia_estado", "estado in ('activa','suspendida')"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasAlternateKey(x => new { x.TenantId, x.Id });
        b.Property(x => x.Estado).IsRequired();
        b.HasIndex(x => new { x.TenantId, x.UsuarioId }).IsUnique();
        b.HasIndex(x => x.UsuarioId);
        b.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PermisoConfiguracion : IEntityTypeConfiguration<Permiso>
{
    public void Configure(EntityTypeBuilder<Permiso> b)
    {
        b.ToTable("permiso", Esquema.Seg);
        b.HasKey(x => x.Codigo);
        b.Property(x => x.ModuloCodigo).IsRequired();
        b.Property(x => x.Descripcion).IsRequired();
        b.HasData(CatalogoPermisos.Todos.Select(p => new Permiso(p.Codigo, p.Modulo, p.Descripcion)));
    }
}

internal sealed class RolConfiguracion : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> b)
    {
        b.ToTable("rol", Esquema.Seg);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasAlternateKey(x => new { x.TenantId, x.Id });
        b.Property(x => x.Nombre).IsRequired();
        b.HasIndex(x => new { x.TenantId, x.Nombre }).IsUnique();
    }
}

internal sealed class RolPermisoConfiguracion : IEntityTypeConfiguration<RolPermiso>
{
    public void Configure(EntityTypeBuilder<RolPermiso> b)
    {
        b.ToTable("rol_permiso", Esquema.Seg);
        b.HasKey(x => new { x.TenantId, x.RolId, x.PermisoCodigo });
        b.HasOne<Rol>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.RolId })
            .HasPrincipalKey(r => new { r.TenantId, r.Id })
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Permiso>().WithMany().HasForeignKey(x => x.PermisoCodigo).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MembresiaRolConfiguracion : IEntityTypeConfiguration<MembresiaRol>
{
    public void Configure(EntityTypeBuilder<MembresiaRol> b)
    {
        b.ToTable("membresia_rol", Esquema.Seg);
        b.HasKey(x => new { x.TenantId, x.MembresiaId, x.RolId });
        b.HasOne<Membresia>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.MembresiaId })
            .HasPrincipalKey(m => new { m.TenantId, m.Id })
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Rol>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.RolId })
            .HasPrincipalKey(r => new { r.TenantId, r.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
