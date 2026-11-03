using System.Reflection;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Ferreteria.SharedKernel.Datos;

/// <summary>
/// Único DbContext del sistema (ADR-013). Cada módulo aporta sus configuraciones con entidades internal
/// y su propio esquema. A toda entidad <see cref="IEntidadEmpresa"/> se le aplica un filtro global por empresa.
/// </summary>
public sealed class AppDbContext : DbContext
{
    private static readonly MethodInfo MetodoFiltro =
        typeof(AppDbContext).GetMethod(nameof(AplicarFiltroEmpresa), BindingFlags.Instance | BindingFlags.NonPublic)!;

    private readonly IContextoEmpresa contexto;
    private readonly ModulosDatos modulos;

    public AppDbContext(DbContextOptions<AppDbContext> options, IContextoEmpresa contexto, ModulosDatos modulos)
        : base(options)
    {
        this.contexto = contexto;
        this.modulos = modulos;

        // EF no abre transacción para un SaveChanges de una sola sentencia. Aquí se exige siempre,
        // porque el contexto de RLS (set_config local) se fija al iniciar cada transacción (ADR-019).
        Database.AutoTransactionBehavior = AutoTransactionBehavior.Always;
    }

    /// <summary>Empresa de la petición; null si no hay contexto (procesos de plataforma, migraciones).</summary>
    public Guid? EmpresaId => contexto.EmpresaId;

    /// <summary>
    /// Valor usado por el filtro global. Sin contexto se usa Guid.Empty: ninguna fila coincide,
    /// así que un olvido nunca expone datos (falla segura).
    /// </summary>
    internal Guid EmpresaFiltro => contexto.EmpresaId ?? Guid.Empty;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var ensamblado in modulos.Ensamblados)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(ensamblado);
        }

        AplicarNombresSnakeCase(modelBuilder);

        foreach (var tipo in modelBuilder.Model.GetEntityTypes().ToList())
        {
            if (typeof(IEntidadEmpresa).IsAssignableFrom(tipo.ClrType) && tipo.BaseType is null)
            {
                MetodoFiltro.MakeGenericMethod(tipo.ClrType).Invoke(this, [modelBuilder]);
            }
        }
    }

    private void AplicarFiltroEmpresa<T>(ModelBuilder modelBuilder)
        where T : class, IEntidadEmpresa
        => modelBuilder.Entity<T>().HasQueryFilter(e => e.TenantId == EmpresaFiltro);

    /// <summary>Columnas en snake_case (convención ADR-033) cuando la configuración no fija otro nombre.</summary>
    private static void AplicarNombresSnakeCase(ModelBuilder modelBuilder)
    {
        foreach (var tipo in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var propiedad in tipo.GetProperties())
            {
                if (propiedad.GetColumnName() == propiedad.Name)
                {
                    propiedad.SetColumnName(ASnakeCase(propiedad.Name));
                }
            }

            // Llaves, índices y FK en minúscula (pk_, ak_, ix_, fk_), coherente con ADR-033.
            foreach (var llave in tipo.GetKeys())
            {
                if (llave.GetName() is { } nombre)
                {
                    llave.SetName(nombre.ToLowerInvariant());
                }
            }

            foreach (var fk in tipo.GetForeignKeys())
            {
                if (fk.GetConstraintName() is { } nombre)
                {
                    fk.SetConstraintName(nombre.ToLowerInvariant());
                }
            }

            foreach (var indice in tipo.GetIndexes())
            {
                if (indice.GetDatabaseName() is { } nombre)
                {
                    indice.SetDatabaseName(nombre.ToLowerInvariant());
                }
            }
        }
    }

    internal static string ASnakeCase(string nombre)
    {
        var sb = new StringBuilder(nombre.Length + 8);
        for (var i = 0; i < nombre.Length; i++)
        {
            var c = nombre[i];
            if (char.IsUpper(c))
            {
                if (i > 0 && (char.IsLower(nombre[i - 1]) || (i + 1 < nombre.Length && char.IsLower(nombre[i + 1]) && char.IsUpper(nombre[i - 1]))))
                {
                    sb.Append('_');
                }

                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }
}
