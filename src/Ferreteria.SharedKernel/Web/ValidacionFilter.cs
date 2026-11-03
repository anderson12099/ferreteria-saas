using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Ferreteria.SharedKernel.Web;

/// <summary>Valida el argumento de tipo T con FluentValidation y responde 400 con errores por campo.</summary>
public sealed class ValidacionFilter<T> : IEndpointFilter
    where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var validador = context.HttpContext.RequestServices.GetService<IValidator<T>>();
        var argumento = context.Arguments.OfType<T>().FirstOrDefault();

        if (validador is not null && argumento is not null)
        {
            var resultado = await validador.ValidateAsync(argumento, context.HttpContext.RequestAborted);
            if (!resultado.IsValid)
            {
                var errores = resultado.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

                return TypedResults.ValidationProblem(
                    errores,
                    title: "Datos no válidos",
                    extensions: new Dictionary<string, object?> { ["codigo"] = "VALIDACION" });
            }
        }

        return await next(context);
    }
}
