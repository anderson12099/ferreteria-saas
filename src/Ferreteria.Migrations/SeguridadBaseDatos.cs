using Npgsql;

namespace Ferreteria.Migrations;

/// <summary>
/// Se ejecuta después de cada migración (idempotente). Protege automáticamente toda tabla nueva:
/// 1) DML + RLS forzado + política de aislamiento en toda tabla de negocio con tenant_id (ADR-017, ADR-019);
/// 2) solo lectura en catálogos globales y tablas de plataforma; 3) ten.empresa: cada empresa solo lee la suya.
/// </summary>
public static class SeguridadBaseDatos
{
    public const string RolAplicacion = "app_runtime";

    /// <summary>Esquemas de los módulos (ADR-013).</summary>
    public static readonly string[] Esquemas = ["ten", "seg", "cfg", "inv", "imp", "pos", "infra"];

    /// <summary>Tablas con tenant_id que, por diseño, no llevan RLS (tablas de plataforma, P4 §2).</summary>
    public static readonly string[] ExcepcionesRls = ["ten.suscripcion", "ten.empresa_modulo"];

    public const string NombrePolitica = "aislamiento_empresa";

    /// <summary>Tablas globales (sin tenant_id) que la aplicación sí debe escribir: la identidad del usuario (login, bloqueo).</summary>
    public static readonly string[] GlobalesEscribibles = ["seg.usuario"];

    /// <summary>Tablas de negocio inmutables: la aplicación puede consultar e insertar, nunca editar ni borrar.</summary>
    public static readonly string[] SoloInsertables = ["seg.auditoria"];

    /// <summary>
    /// Función SECURITY DEFINER para listar las membresías de un usuario antes de tener empresa activa
    /// (al iniciar sesión RLS impide leer seg.membresia). Devuelve solo las filas del usuario indicado.
    /// Requiere que el propietario de las tablas pueda saltar RLS (superusuario o BYPASSRLS).
    /// </summary>
    private const string ScriptFunciones = """
        do $$
        begin
          if to_regclass('seg.membresia') is not null and to_regclass('ten.empresa') is not null then
            execute $f$
              create or replace function seg.membresias_de_usuario(p_usuario uuid)
              returns table (membresia_id uuid, empresa_id uuid, nombre_comercial text, estado_membresia text, estado_empresa text)
              language sql stable security definer
              set search_path = pg_catalog, pg_temp
              as $q$
                select m.id, m.tenant_id, e.nombre_comercial, m.estado, e.estado
                from seg.membresia m
                join ten.empresa e on e.id = m.tenant_id
                where m.usuario_id = p_usuario
              $q$
            $f$;
            revoke all on function seg.membresias_de_usuario(uuid) from public;
            grant execute on function seg.membresias_de_usuario(uuid) to app_runtime;
          end if;
        end
        $$;
        """;

    private const string Script = """
        do $$
        declare
          t record;
          esquemas text[] := @esquemas;
          excepciones text[] := @excepciones;
          escribibles text[] := @escribibles;
          solo_insertables text[] := @soloInsertables;
          condicion text := 'tenant_id = nullif(current_setting(''app.tenant_id'', true), '''')::uuid';
          es_negocio boolean;
        begin
          if not exists (select 1 from pg_roles where rolname = 'app_runtime') then
            raise exception 'Falta el rol app_runtime (ver tools/db/init y docs/runbooks)';
          end if;

          for t in
            select n.nspname as esquema, c.relname as tabla
            from pg_class c join pg_namespace n on n.oid = c.relnamespace
            where c.relkind in ('r', 'p') and n.nspname = any(esquemas) and c.relname not like '\_\_%'
          loop
            execute format('grant usage on schema %I to app_runtime', t.esquema);

            es_negocio := exists (
                select 1 from information_schema.columns
                where table_schema = t.esquema and table_name = t.tabla and column_name = 'tenant_id')
              and (t.esquema || '.' || t.tabla) <> all(excepciones);

            if es_negocio then
              -- Tabla de negocio: DML para la aplicación, protegido por RLS forzado.
              if (t.esquema || '.' || t.tabla) = any(solo_insertables) then
                execute format('grant select, insert on %I.%I to app_runtime', t.esquema, t.tabla);
                execute format('revoke update, delete on %I.%I from app_runtime', t.esquema, t.tabla);
              else
                execute format('grant select, insert, update, delete on %I.%I to app_runtime', t.esquema, t.tabla);
              end if;
              execute format('alter table %I.%I enable row level security', t.esquema, t.tabla);
              execute format('alter table %I.%I force row level security', t.esquema, t.tabla);
              -- Se recrea siempre: si la condición cambia en el código, se aplica.
              execute format('drop policy if exists aislamiento_empresa on %I.%I', t.esquema, t.tabla);
              execute format('create policy aislamiento_empresa on %I.%I using (%s) with check (%s)',
                             t.esquema, t.tabla, condicion, condicion);
            elsif (t.esquema || '.' || t.tabla) = any(escribibles) then
              -- Tabla global que la aplicación escribe (identidad de usuarios).
              execute format('grant select, insert, update on %I.%I to app_runtime', t.esquema, t.tabla);
              execute format('revoke delete on %I.%I from app_runtime', t.esquema, t.tabla);
            else
              -- Catálogos globales y tablas de plataforma: solo lectura para la aplicación.
              -- Las escrituras de plataforma se harán con otro rol (decisión pendiente para P10.3).
              execute format('revoke insert, update, delete on %I.%I from app_runtime', t.esquema, t.tabla);
              execute format('grant select on %I.%I to app_runtime', t.esquema, t.tabla);
            end if;
          end loop;

          -- ten.empresa: la aplicación solo puede leer su propia empresa.
          if to_regclass('ten.empresa') is not null then
            alter table ten.empresa enable row level security;
            alter table ten.empresa force row level security;
            drop policy if exists solo_propia_empresa on ten.empresa;
            create policy solo_propia_empresa on ten.empresa for select
              using (id = nullif(current_setting('app.tenant_id', true), '')::uuid);
          end if;
        end
        $$;
        """;

    public static async Task AplicarAsync(NpgsqlConnection conexion, CancellationToken cancellationToken)
    {
        // Un bloque DO no admite parámetros: los arreglos se insertan como literales SQL seguros (valores fijos de código).
        var sql = Script
            .Replace("@esquemas", ArregloSql(Esquemas), StringComparison.Ordinal)
            .Replace("@excepciones", ArregloSql(ExcepcionesRls), StringComparison.Ordinal)
            .Replace("@escribibles", ArregloSql(GlobalesEscribibles), StringComparison.Ordinal)
            .Replace("@soloInsertables", ArregloSql(SoloInsertables), StringComparison.Ordinal);

        await using (var comando = new NpgsqlCommand(sql, conexion))
        {
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var funciones = new NpgsqlCommand(ScriptFunciones, conexion))
        {
            await funciones.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static string ArregloSql(IEnumerable<string> valores) =>
        "array[" + string.Join(",", valores.Select(v => "'" + v.Replace("'", "''", StringComparison.Ordinal) + "'")) + "]::text[]";
}
