using Ferreteria.SharedKernel.Errores;
using Microsoft.AspNetCore.Http;

namespace Ferreteria.SharedKernel.Web;

/// <summary>Conversión de resultados de negocio a respuestas HTTP con ProblemDetails (RFC 9457).</summary>
public static class RespuestasHttp
{
    public static IResult Problema(ErrorNegocio error) =>
        TypedResults.Problem(
            detail: error.Mensaje,
            statusCode: error.Estado,
            title: TituloPara(error.Estado),
            extensions: new Dictionary<string, object?> { ["codigo"] = error.Codigo });

    public static IResult AHttp<T>(this Resultado<T> resultado) =>
        resultado.Exito ? TypedResults.Ok(resultado.Valor) : Problema(resultado.Error!);

    private static string TituloPara(int estado) => estado switch
    {
        400 => "Solicitud no válida",
        401 => "No autenticado",
        403 => "Acceso denegado",
        404 => "No encontrado",
        409 => "Conflicto",
        423 => "Bloqueado",
        _ => "Error",
    };
}
