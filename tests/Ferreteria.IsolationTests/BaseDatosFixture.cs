using Ferreteria.Composicion;
using Ferreteria.Migrations;
using Ferreteria.Modules.Seguridad.Contratos;
using Ferreteria.Modules.Tenancy.Dominio;
using Ferreteria.SharedKernel;
using Ferreteria.SharedKernel.Datos;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Ferreteria.IsolationTests;

/// <summary>
/// PostgreSQL real en Docker, con las migraciones y la seguridad aplicadas por el migrador (igual que en producción).
/// Siembra dos empresas, A y B, cada una con una sucursal y su bodega principal.
/// </summary>
public sealed class BaseDatosFixture : IAsyncLifetime
{
    private const string ClaveAppRuntime = "clave_pruebas_app_runtime";

    private readonly PostgreSqlContainer contenedor = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .WithDatabase("ferreteria")
        .Build();

    /// <summary>Superusuario del contenedor: solo para preparar datos y migrar.</summary>
    public string CadenaPropietario { get; private set; } = string.Empty;

    /// <summary>Rol de la aplicación: sin superusuario ni BYPASSRLS (ADR-019).</summary>
    public string CadenaApp { get; private set; } = string.Empty;

    public Guid EmpresaA { get; private set; }

    public Guid EmpresaB { get; private set; }

    public Guid SucursalA { get; private set; }

    public Guid SucursalB { get; private set; }

    public const string Clave = "clave-de-pruebas-123";
    public const string AdminA = "admin-a@pruebas.co";
    public const string CajeroA = "cajero-a@pruebas.co";
    public const string AdminB = "admin-b@pruebas.co";
    public const string MultiEmpresa = "multi@pruebas.co";

    public async Task InitializeAsync()
    {
        await contenedor.StartAsync();
        CadenaPropietario = contenedor.GetConnectionString();

        await EjecutarComoPropietarioAsync(
            $"create role app_runtime login password '{ClaveAppRuntime}' nosuperuser nobypassrls nocreatedb nocreaterole;" +
            "grant connect on database ferreteria to app_runtime;");

        await Migrador.EjecutarAsync(CadenaPropietario, CancellationToken.None);

        CadenaApp = new NpgsqlConnectionStringBuilder(CadenaPropietario)
        {
            Username = "app_runtime",
            Password = ClaveAppRuntime,
        }.ConnectionString;

        await SembrarAsync();
    }

    public Task DisposeAsync() => contenedor.DisposeAsync().AsTask();

    /// <summary>Contexto EF conectado como app_runtime para la empresa indicada (o sin empresa).</summary>
    public AppDbContext CrearContexto(Guid? empresa)
    {
        var contexto = new ContextoEmpresa();
        if (empresa is { } id)
        {
            contexto.Establecer(id);
        }

        return ConfiguracionDatos.CrearContexto(CadenaApp, contexto, ModulosDelSistema.Todos);
    }

    /// <summary>Contexto EF como superusuario (salta RLS): sirve para probar el filtro de EF por sí solo.</summary>
    public AppDbContext CrearContextoPropietario(Guid empresa)
    {
        var contexto = new ContextoEmpresa();
        contexto.Establecer(empresa);
        return ConfiguracionDatos.CrearContexto(CadenaPropietario, contexto, ModulosDelSistema.Todos);
    }

    public async Task EjecutarComoPropietarioAsync(string sql)
    {
        await using var conexion = new NpgsqlConnection(CadenaPropietario);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync();
    }

    private async Task SembrarAsync()
    {
        var empresaA = Empresa.Crear("NIT", "900000001", 1, "Ferretería A S.A.S.", "Ferretería A");
        var empresaB = Empresa.Crear("NIT", "900000002", 2, "Ferretería B S.A.S.", "Ferretería B");
        EmpresaA = empresaA.Id;
        EmpresaB = empresaB.Id;

        // Las empresas son tabla de plataforma: app_runtime solo puede leer la suya, así que se crean con el propietario.
        await using (var db = ConfiguracionDatos.CrearContexto(CadenaPropietario, new ContextoEmpresa(), ModulosDelSistema.Todos))
        {
            db.Set<Empresa>().AddRange(empresaA, empresaB);
            await db.SaveChangesAsync();
        }

        SucursalA = await CrearSucursalConBodegaAsync(EmpresaA, "SUC01", "Principal A");
        SucursalB = await CrearSucursalConBodegaAsync(EmpresaB, "SUC01", "Principal B");

        await using (var db = CrearContextoPropietario(EmpresaA))
        {
            await AltaSeguridad.CrearRolesYAdministradorAsync(db, AdminA, "Admin A", Clave, CancellationToken.None);
            await AltaSeguridad.AgregarUsuarioAsync(db, CajeroA, "Cajero A", Clave, PlantillasRoles.Cajero, CancellationToken.None);
            await AltaSeguridad.AgregarUsuarioAsync(db, MultiEmpresa, "Multi", Clave, PlantillasRoles.General, CancellationToken.None);
        }

        await using (var db = CrearContextoPropietario(EmpresaB))
        {
            await AltaSeguridad.CrearRolesYAdministradorAsync(db, AdminB, "Admin B", Clave, CancellationToken.None);
            await AltaSeguridad.AgregarUsuarioAsync(db, MultiEmpresa, "Multi", Clave, PlantillasRoles.General, CancellationToken.None);
        }
    }

    /// <summary>Crea un usuario adicional en la empresa A (para pruebas que lo modifican, como el bloqueo).</summary>
    public async Task CrearUsuarioEnAAsync(string correo, string rol)
    {
        await using var db = CrearContextoPropietario(EmpresaA);
        await AltaSeguridad.AgregarUsuarioAsync(db, correo, correo, Clave, rol, CancellationToken.None);
    }

    private async Task<Guid> CrearSucursalConBodegaAsync(Guid empresa, string codigo, string nombre)
    {
        await using var db = CrearContexto(empresa);
        var sucursal = Sucursal.Crear(codigo, nombre);
        db.Set<Sucursal>().Add(sucursal);
        db.Set<Bodega>().Add(Bodega.CrearPrincipal(sucursal.Id, "BOD-" + codigo, "Bodega " + nombre));
        await db.SaveChangesAsync();
        return sucursal.Id;
    }
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionBaseDatos : ICollectionFixture<BaseDatosFixture>
{
    public const string Nombre = "Base de datos";
}
