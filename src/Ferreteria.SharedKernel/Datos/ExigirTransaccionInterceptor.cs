using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ferreteria.SharedKernel.Datos;

/// <summary>
/// Con contexto de empresa, todo comando debe ir dentro de una transacción: fuera de ella RLS no tiene
/// la empresa fijada y devolvería 0 filas en silencio. Este interceptor convierte ese error silencioso
/// en una excepción clara (hallazgo M1 de la auditoría de P10.2).
/// </summary>
public sealed class ExigirTransaccionInterceptor : DbCommandInterceptor
{
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Verificar(command, eventData);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Verificar(command, eventData);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Verificar(command, eventData);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Verificar(command, eventData);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Verificar(command, eventData);
        return result;
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Verificar(command, eventData);
        return ValueTask.FromResult(result);
    }

    private static void Verificar(DbCommand comando, CommandEventData datos)
    {
        if (comando.Transaction is null && datos.Context is AppDbContext { EmpresaId: not null })
        {
            throw new InvalidOperationException(
                "Comando de datos de empresa fuera de una transacción: RLS no tendría la empresa fijada. " +
                "Abra una transacción (la API lo hace por petición).");
        }
    }
}
