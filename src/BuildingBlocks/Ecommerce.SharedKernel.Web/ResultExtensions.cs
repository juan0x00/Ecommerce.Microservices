using Ecommerce.SharedKernel;
using Microsoft.AspNetCore.Http;

namespace Ecommerce.SharedKernel.Web;

/// <summary>Convierte errores de aplicación en códigos HTTP coherentes entre servicios.</summary>
public static class ResultExtensions
{
    public static IResult ToProblem(this Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("No se puede convertir un resultado exitoso en ProblemDetails.");
        }

        return BuildProblem(result.Error);
    }

    public static IResult ToProblem<T>(this Result<T> result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("No se puede convertir un resultado exitoso en ProblemDetails.");
        }

        return BuildProblem(result.Error);
    }

    public static IResult ToHttpResult(this Result result) =>
        result.IsSuccess ? Results.NoContent() : result.ToProblem();

    private static IResult BuildProblem(Error error)
    {
        var statusCode = error.Code switch
        {
            "NotFound" => StatusCodes.Status404NotFound,
            "Conflict" => StatusCodes.Status409Conflict,
            "Validation" => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status400BadRequest
        };

        return Results.Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: statusCode);
    }
}
