using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Api.Http;

internal static class AuthenticationProblemDetailsWriter
{
    public static Task WriteUnauthorizedAsync(HttpContext context)
    {
        return WriteAsync(
            context,
            StatusCodes.Status401Unauthorized,
            "Unauthorized",
            "auth.unauthorized",
            "Se requiere un token válido.");
    }

    public static Task WriteForbiddenAsync(HttpContext context)
    {
        return WriteAsync(
            context,
            StatusCodes.Status403Forbidden,
            "Forbidden",
            "auth.forbidden",
            "No tiene permisos para acceder a este recurso.");
    }

    private static Task WriteAsync(
        HttpContext context,
        int statusCode,
        string title,
        string code,
        string detail)
    {
        context.Response.StatusCode = statusCode;
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problemDetails.Extensions["code"] = code;

        return context.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}
