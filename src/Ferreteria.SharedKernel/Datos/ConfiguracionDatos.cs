using Microsoft.EntityFrameworkCore;

namespace Ferreteria.SharedKernel.Datos;

/// <summary>Configuración común del AppDbContext para la API, el migrador y las pruebas.</summary>
public static class ConfiguracionDatos
{
    public const string EnsambladoMigraciones = "Ferreteria.Migrations";
    public const string TablaHistorial = "__ef_migraciones";
    public const string EsquemaHistorial = "infra";

    private static readonly AsignacionEmpresaInterceptor Asignacion = new();
    private static readonly ContextoRlsInterceptor Rls = new();
    private static readonly ExigirTransaccionInterceptor ExigirTransaccion = new();

    public static DbContextOptionsBuilder Configurar(DbContextOptionsBuilder opciones, string cadenaConexion)
    {
        opciones
            .UseNpgsql(cadenaConexion, npgsql => npgsql
                .MigrationsAssembly(EnsambladoMigraciones)
                .MigrationsHistoryTable(TablaHistorial, EsquemaHistorial))
            .AddInterceptors(Asignacion, Rls, ExigirTransaccion);
        return opciones;
    }

    public static AppDbContext CrearContexto(string cadenaConexion, IContextoEmpresa contexto, ModulosDatos modulos)
    {
        var constructor = new DbContextOptionsBuilder<AppDbContext>();
        Configurar(constructor, cadenaConexion);
        return new AppDbContext(constructor.Options, contexto, modulos);
    }
}
