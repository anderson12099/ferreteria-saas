using Ferreteria.SharedKernel.Datos;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.SharedKernel.Web;

/// <summary>
/// Envuelve cada endpoint de datos de empresa en una transacción: al iniciarla se fija app.tenant_id (ADR-019).
/// Confirma antes de escribir la respuesta; si el endpoint lanza una excepción o devuelve un error, revierte.
/// </summary>
public sealed class TransaccionEmpresaFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        if (db.EmpresaId is null || db.Database.CurrentTransaction is not null)
        {
            return await next(context);
        }

        var ct = context.HttpContext.RequestAborted;
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        var resultado = await next(context);

        if (EsError(resultado))
        {
            await transaccion.RollbackAsync(ct);
        }
        else
        {
            await transaccion.CommitAsync(ct);
        }

        return resultado;
    }

    private static bool EsError(object? resultado) =>
        resultado is IStatusCodeHttpResult { StatusCode: >= 400 };
}
