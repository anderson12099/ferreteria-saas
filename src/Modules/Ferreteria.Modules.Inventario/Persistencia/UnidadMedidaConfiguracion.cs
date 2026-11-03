using Ferreteria.Modules.Inventario.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ferreteria.Modules.Inventario.Persistencia;

internal sealed class UnidadMedidaConfiguracion : IEntityTypeConfiguration<UnidadMedida>
{
    public void Configure(EntityTypeBuilder<UnidadMedida> b)
    {
        b.ToTable("unidad_medida", "inv");
        b.HasKey(x => x.Codigo);
        b.Property(x => x.Nombre).IsRequired();

        b.HasData(
            new UnidadMedida("UND", "Unidad", false),
            new UnidadMedida("CJ", "Caja", false),
            new UnidadMedida("BULTO", "Bulto", false),
            new UnidadMedida("ROLLO", "Rollo", false),
            new UnidadMedida("MT", "Metro", true),
            new UnidadMedida("KG", "Kilogramo", true),
            new UnidadMedida("LB", "Libra", true),
            new UnidadMedida("GL", "Galón", true),
            new UnidadMedida("LT", "Litro", true));
    }
}
