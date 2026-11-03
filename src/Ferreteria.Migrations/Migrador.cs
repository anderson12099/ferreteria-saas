using Ferreteria.Composicion;
using Ferreteria.SharedKernel;
using Ferreteria.SharedKernel.Datos;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Ferreteria.Migrations;

/// <summary>Aplica las migraciones pendientes y luego la seguridad de la base (RLS + permisos).</summary>
public static class Migrador
{
    public static async Task EjecutarAsync(string cadenaPropietario, CancellationToken cancellationToken)
    {
        await using (var db = ConfiguracionDatos.CrearContexto(cadenaPropietario, new ContextoEmpresa(), ModulosDelSistema.Todos))
        {
            await db.Database.MigrateAsync(cancellationToken);
        }

        await using var conexion = new NpgsqlConnection(cadenaPropietario);
        await conexion.OpenAsync(cancellationToken);
        await SeguridadBaseDatos.AplicarAsync(conexion, cancellationToken);
    }
}
