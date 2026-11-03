using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ferreteria.SharedKernel.Datos;

/// <summary>
/// Al iniciar cada transacción ejecuta set_config('app.tenant_id', empresa, true): el valor vale solo
/// dentro de esa transacción, así que es seguro con el pooler de Supabase en modo transacción (ADR-019 revisado).
/// Sin contexto se fija vacío y las políticas RLS no devuelven filas.
/// Consecuencia de diseño: las lecturas de datos de empresa deben ocurrir dentro de una transacción
/// (la API abrirá una por petición en P10.3); fuera de ella, RLS no devuelve filas (falla segura).
/// </summary>
public sealed class ContextoRlsInterceptor : DbTransactionInterceptor
{
    internal const string Sentencia = "select set_config('app.tenant_id', @tenant, true)";

    public override DbTransaction TransactionStarted(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result)
    {
        using var comando = CrearComando(connection, eventData, result);
        comando.ExecuteNonQuery();
        return result;
    }

    public override async ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result,
        CancellationToken cancellationToken = default)
    {
        await using var comando = CrearComando(connection, eventData, result);
        await comando.ExecuteNonQueryAsync(cancellationToken);
        return result;
    }

    private static DbCommand CrearComando(DbConnection conexion, TransactionEndEventData datos, DbTransaction transaccion)
    {
        var empresa = (datos.Context as AppDbContext)?.EmpresaId;

        var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = Sentencia;

        var parametro = comando.CreateParameter();
        parametro.ParameterName = "tenant";
        parametro.Value = empresa?.ToString() ?? string.Empty;
        comando.Parameters.Add(parametro);

        return comando;
    }
}
