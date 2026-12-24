using Ferreteria.Migrations;
using Ferreteria.Modules.Tenancy.Dominio;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Ferreteria.IsolationTests;

/// <summary>
/// Pruebas de aislamiento entre empresas (P3 §10). Todas se conectan con el rol app_runtime.
/// Las lecturas van dentro de una transacción porque el contexto de RLS es local a la transacción (ADR-019 revisado).
/// Pendientes para P10.3+ (requieren autenticación, endpoints, outbox o caché): T2/T3 vía HTTP, T9–T13, T15, T16.
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
public sealed class AislamientoTests(BaseDatosFixture bd)
{
    [Fact(DisplayName = "T1 · Una empresa solo lista sus propias sucursales")]
    public async Task T1_lista_solo_datos_propios()
    {
        await using var db = bd.CrearContexto(bd.EmpresaA);
        await using var tx = await db.Database.BeginTransactionAsync();

        var sucursales = await db.Set<Sucursal>().ToListAsync();

        Assert.NotEmpty(sucursales);
        Assert.All(sucursales, s => Assert.Equal(bd.EmpresaA, s.TenantId));
        Assert.DoesNotContain(sucursales, s => s.Id == bd.SucursalB);
    }

    [Fact(DisplayName = "T1b · El filtro de EF aísla por sí solo (conexión que salta RLS)")]
    public async Task T1b_filtro_de_ef_aisla_sin_rls()
    {
        await using var db = bd.CrearContextoPropietario(bd.EmpresaA);
        await using var tx = await db.Database.BeginTransactionAsync();

        var conFiltro = await db.Set<Sucursal>().Select(s => s.TenantId).Distinct().ToListAsync();
        var sinFiltro = await db.Set<Sucursal>().IgnoreQueryFilters().Select(s => s.TenantId).Distinct().ToListAsync();

        Assert.Equal(new[] { bd.EmpresaA }, conFiltro);
        Assert.Contains(bd.EmpresaB, sinFiltro); // control: la conexión realmente ve ambas empresas
    }

    [Fact(DisplayName = "T2 · Buscar por id un registro de otra empresa no lo encuentra")]
    public async Task T2_no_encuentra_registro_de_otra_empresa()
    {
        await using var db = bd.CrearContexto(bd.EmpresaA);
        await using var tx = await db.Database.BeginTransactionAsync();

        var sucursal = await db.Set<Sucursal>().FirstOrDefaultAsync(s => s.Id == bd.SucursalB);
        var propia = await db.Set<Sucursal>().FirstOrDefaultAsync(s => s.Id == bd.SucursalA);

        Assert.Null(sucursal);
        Assert.NotNull(propia); // control: el contexto sí está fijado
    }

    [Fact(DisplayName = "T2b · Aunque se omita el filtro de EF, RLS sigue bloqueando")]
    public async Task T2b_rls_bloquea_aunque_se_ignore_el_filtro()
    {
        await using var db = bd.CrearContexto(bd.EmpresaA);
        await using var tx = await db.Database.BeginTransactionAsync();

        var sucursal = await db.Set<Sucursal>().IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == bd.SucursalB);
        var propia = await db.Set<Sucursal>().IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == bd.SucursalA);

        Assert.Null(sucursal);
        Assert.NotNull(propia); // control: RLS deja ver lo propio
    }

    [Fact(DisplayName = "T3 · No se puede modificar un registro de otra empresa")]
    public async Task T3_no_modifica_registro_de_otra_empresa()
    {
        await using (var db = bd.CrearContexto(bd.EmpresaA))
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var filas = await db.Database.ExecuteSqlInterpolatedAsync(
                $"update ten.sucursal set nombre = 'Hackeada' where id = {bd.SucursalB}");
            var propias = await db.Database.ExecuteSqlInterpolatedAsync(
                $"update ten.sucursal set nombre = nombre where id = {bd.SucursalA}");
            await tx.CommitAsync();

            Assert.Equal(0, filas);
            Assert.Equal(1, propias); // control: sí puede modificar lo propio
        }

        await using var dbB = bd.CrearContexto(bd.EmpresaB);
        await using var txB = await dbB.Database.BeginTransactionAsync();
        var sucursalB = await dbB.Set<Sucursal>().SingleAsync(s => s.Id == bd.SucursalB);
        Assert.NotEqual("Hackeada", sucursalB.Nombre);
    }

    [Fact(DisplayName = "T4 · El tenant_id enviado por el cliente se ignora: se guarda en la empresa de la sesión")]
    public async Task T4_tenant_del_cliente_se_ignora()
    {
        var sucursal = Sucursal.Crear("SUC-T4", "Intento de cruzar empresas");

        await using (var db = bd.CrearContexto(bd.EmpresaA))
        {
            db.Set<Sucursal>().Add(sucursal);
            db.Entry(sucursal).Property(nameof(Sucursal.TenantId)).CurrentValue = bd.EmpresaB;
            await db.SaveChangesAsync();
        }

        await using var dbA = bd.CrearContexto(bd.EmpresaA);
        await using var tx = await dbA.Database.BeginTransactionAsync();
        var guardada = await dbA.Set<Sucursal>().SingleAsync(s => s.Id == sucursal.Id);
        Assert.Equal(bd.EmpresaA, guardada.TenantId);
    }

    [Fact(DisplayName = "T4b · No se puede cambiar la empresa de un registro existente")]
    public async Task T4b_no_cambia_la_empresa_de_un_registro()
    {
        await using var db = bd.CrearContexto(bd.EmpresaA);
        await using var tx = await db.Database.BeginTransactionAsync();
        var sucursal = await db.Set<Sucursal>().SingleAsync(s => s.Id == bd.SucursalA);

        // EF lo impide (tenant_id es parte de una llave) o, si no, el interceptor al guardar.
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            db.Entry(sucursal).Property(nameof(Sucursal.TenantId)).CurrentValue = bd.EmpresaB;
            await db.SaveChangesAsync();
        });
    }

    [Fact(DisplayName = "T4d · La base rechaza mover un registro a otra empresa (WITH CHECK de RLS)")]
    public async Task T4d_rls_rechaza_mover_a_otra_empresa()
    {
        await using var db = bd.CrearContexto(bd.EmpresaA);
        await using var tx = await db.Database.BeginTransactionAsync();

        var ex = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"update ten.sucursal set tenant_id = {bd.EmpresaB} where id = {bd.SucursalA}"));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState); // 42501: viola la política RLS
    }

    [Fact(DisplayName = "T4c · Sin contexto de empresa no se pueden crear registros de negocio")]
    public async Task T4c_sin_contexto_no_crea()
    {
        await using var db = bd.CrearContexto(null);
        db.Set<Sucursal>().Add(Sucursal.Crear("SUC-SIN", "Sin empresa"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact(DisplayName = "T5 · Una bodega no puede referenciar una sucursal de otra empresa (FK compuesta)")]
    public async Task T5_fk_compuesta_impide_referencias_cruzadas()
    {
        await using var db = bd.CrearContexto(bd.EmpresaA);
        db.Set<Bodega>().Add(Bodega.CrearPrincipal(bd.SucursalB, "BOD-T5", "Bodega cruzada"));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        var pg = Assert.IsType<PostgresException>(ex.InnerException);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, pg.SqlState);
    }

    [Fact(DisplayName = "T6 · Con app_runtime y sin fijar empresa, las tablas de negocio no devuelven filas")]
    public async Task T6_sin_contexto_rls_no_devuelve_filas()
    {
        await using var conexion = new NpgsqlConnection(bd.CadenaApp);
        await conexion.OpenAsync();

        foreach (var tabla in new[] { "ten.sucursal", "ten.bodega" })
        {
            await using var comando = new NpgsqlCommand($"select count(*) from {tabla}", conexion);
            Assert.Equal(0L, (long)(await comando.ExecuteScalarAsync())!);
        }
    }

    [Fact(DisplayName = "T7 · Con SQL directo y la empresa A fijada, solo se ven filas de A")]
    public async Task T7_sql_directo_solo_ve_su_empresa()
    {
        await using var conexion = new NpgsqlConnection(bd.CadenaApp);
        await conexion.OpenAsync();
        await using var tx = await conexion.BeginTransactionAsync();
        await FijarEmpresaAsync(conexion, tx, bd.EmpresaA);

        await using var comando = new NpgsqlCommand("select distinct tenant_id from ten.sucursal", conexion, tx);
        var empresas = new List<Guid>();
        await using (var lector = await comando.ExecuteReaderAsync())
        {
            while (await lector.ReadAsync())
            {
                empresas.Add(lector.GetGuid(0));
            }
        }

        Assert.Equal(new[] { bd.EmpresaA }, empresas);
    }

    [Fact(DisplayName = "T8 · El contexto de empresa no se filtra entre transacciones de la misma conexión")]
    public async Task T8_contexto_no_persiste_entre_transacciones()
    {
        await using var conexion = new NpgsqlConnection(bd.CadenaApp);
        await conexion.OpenAsync();

        await using (var tx1 = await conexion.BeginTransactionAsync())
        {
            await FijarEmpresaAsync(conexion, tx1, bd.EmpresaA);
            Assert.True(await ContarAsync(conexion, tx1) > 0);
            await tx1.CommitAsync();
        }

        // Misma conexión física, transacción nueva sin fijar empresa: no debe ver nada de A.
        await using (var tx2 = await conexion.BeginTransactionAsync())
        {
            Assert.Equal(0L, await ContarAsync(conexion, tx2));
            await tx2.CommitAsync();
        }

        // Fuera de toda transacción tampoco.
        await using var sinTx = new NpgsqlCommand("select count(*) from ten.sucursal", conexion);
        Assert.Equal(0L, (long)(await sinTx.ExecuteScalarAsync())!);
    }

    [Fact(DisplayName = "T14 · Toda tabla con tenant_id tiene RLS habilitado, forzado y con política")]
    public async Task T14_todas_las_tablas_de_negocio_tienen_rls()
    {
        const string sql = """
            select c.table_schema || '.' || c.table_name,
                   cl.relrowsecurity, cl.relforcerowsecurity,
                   exists (select 1 from pg_policies p
                           where p.schemaname = c.table_schema and p.tablename = c.table_name
                             and p.policyname = 'aislamiento_empresa')
            from information_schema.columns c
            join information_schema.tables t on t.table_schema = c.table_schema and t.table_name = c.table_name
            join pg_namespace n on n.nspname = c.table_schema
            join pg_class cl on cl.relnamespace = n.oid and cl.relname = c.table_name
            where c.column_name = 'tenant_id' and t.table_type = 'BASE TABLE'
              and c.table_schema = any(@esquemas)
            """;

        await using var conexion = new NpgsqlConnection(bd.CadenaPropietario);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("esquemas", SeguridadBaseDatos.Esquemas);

        var revisadas = 0;
        var fallas = new List<string>();
        await using (var lector = await comando.ExecuteReaderAsync())
        {
            while (await lector.ReadAsync())
            {
                var tabla = lector.GetString(0);
                if (SeguridadBaseDatos.ExcepcionesRls.Contains(tabla))
                {
                    continue;
                }

                revisadas++;
                if (!lector.GetBoolean(1) || !lector.GetBoolean(2) || !lector.GetBoolean(3))
                {
                    fallas.Add(tabla);
                }
            }
        }

        Assert.True(revisadas >= 2, "Se esperaban al menos ten.sucursal y ten.bodega.");
        Assert.Empty(fallas);
    }

    [Fact(DisplayName = "T14b · El rol app_runtime no es superusuario ni salta RLS")]
    public async Task T14b_rol_de_aplicacion_no_salta_rls()
    {
        await using var conexion = new NpgsqlConnection(bd.CadenaApp);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(
            "select rolsuper or rolbypassrls from pg_roles where rolname = current_user", conexion);

        Assert.False((bool)(await comando.ExecuteScalarAsync())!);
    }

    [Fact(DisplayName = "T14c · La aplicación no puede escribir catálogos globales ni empresas, y solo lee su empresa")]
    public async Task T14c_plataforma_y_catalogos_son_de_solo_lectura()
    {
        await using var conexion = new NpgsqlConnection(bd.CadenaApp);
        await conexion.OpenAsync();
        await using var tx = await conexion.BeginTransactionAsync();
        await FijarEmpresaAsync(conexion, tx, bd.EmpresaA);

        await using (var empresas = new NpgsqlCommand("select id from ten.empresa", conexion, tx))
        {
            var visibles = new List<Guid>();
            await using var lector = await empresas.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                visibles.Add(lector.GetGuid(0));
            }

            Assert.Equal(new[] { bd.EmpresaA }, visibles);
        }

        await using (var unidades = new NpgsqlCommand("select count(*) from inv.unidad_medida", conexion, tx))
        {
            Assert.True((long)(await unidades.ExecuteScalarAsync())! > 0); // el catálogo global sí se lee
        }

        await using var escritura = new NpgsqlCommand(
            "update inv.unidad_medida set nombre = nombre where codigo = 'UND'", conexion, tx);
        var ex = await Assert.ThrowsAsync<PostgresException>(() => escritura.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState);
    }

    [Fact(DisplayName = "T14d · La auditoría solo admite inserción y está aislada por empresa")]
    public async Task T14d_auditoria_es_append_only_y_aislada()
    {
        var id = Guid.CreateVersion7();
        await using (var conexion = new NpgsqlConnection(bd.CadenaApp))
        {
            await conexion.OpenAsync();
            await using var tx = await conexion.BeginTransactionAsync();
            await FijarEmpresaAsync(conexion, tx, bd.EmpresaA);
            await using var insertar = new NpgsqlCommand(
                "insert into seg.auditoria (id, tenant_id, ocurrido_en, accion, entidad) values (@id, @tenant, @ahora, 'test', 'cfg.marca_empresa')",
                conexion,
                tx);
            insertar.Parameters.AddWithValue("id", id);
            insertar.Parameters.AddWithValue("tenant", bd.EmpresaA);
            insertar.Parameters.AddWithValue("ahora", DateTimeOffset.UtcNow);
            Assert.Equal(1, await insertar.ExecuteNonQueryAsync());
            await tx.CommitAsync();
        }

        await using (var conexion = new NpgsqlConnection(bd.CadenaApp))
        {
            await conexion.OpenAsync();
            await using var tx = await conexion.BeginTransactionAsync();
            await FijarEmpresaAsync(conexion, tx, bd.EmpresaB);
            await using var leer = new NpgsqlCommand("select count(*) from seg.auditoria where id = @id", conexion, tx);
            leer.Parameters.AddWithValue("id", id);
            Assert.Equal(0L, (long)(await leer.ExecuteScalarAsync())!);
            await tx.CommitAsync();
        }

        foreach (var comandoSql in new[]
        {
            "update seg.auditoria set accion = 'alterada' where id = @id",
            "delete from seg.auditoria where id = @id",
        })
        {
            await using var conexion = new NpgsqlConnection(bd.CadenaApp);
            await conexion.OpenAsync();
            await using var tx = await conexion.BeginTransactionAsync();
            await FijarEmpresaAsync(conexion, tx, bd.EmpresaA);
            await using var modificar = new NpgsqlCommand(comandoSql, conexion, tx);
            modificar.Parameters.AddWithValue("id", id);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => modificar.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState);
        }
    }

    private static async Task FijarEmpresaAsync(NpgsqlConnection conexion, NpgsqlTransaction tx, Guid empresa)
    {
        await using var comando = new NpgsqlCommand("select set_config('app.tenant_id', @t, true)", conexion, tx);
        comando.Parameters.AddWithValue("t", empresa.ToString());
        await comando.ExecuteNonQueryAsync();
    }

    private static async Task<long> ContarAsync(NpgsqlConnection conexion, NpgsqlTransaction tx)
    {
        await using var comando = new NpgsqlCommand("select count(*) from ten.sucursal", conexion, tx);
        return (long)(await comando.ExecuteScalarAsync())!;
    }
}
