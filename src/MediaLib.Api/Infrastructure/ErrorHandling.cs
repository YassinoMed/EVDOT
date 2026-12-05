namespace MediaLib.Api.Infrastructure;

using System.Diagnostics;
using System.Security.Claims;
using MediaLib.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

public static class ErrorHandling
{
    public static IResult Problem(this ErreurMetier erreur, HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(erreur);
        ArgumentNullException.ThrowIfNull(context);

        var problem = new ProblemDetails
        {
            Type = $"https://medialib.local/erreurs/{erreur.Code}",
            Title = erreur.Titre,
            Status = erreur.StatutHttp,
            Detail = erreur.Detail,
            Instance = context.Request.Path,
        };
        problem.Extensions["code"] = erreur.Code;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        return TypedResults.Json(
            problem,
            statusCode: erreur.StatutHttp,
            contentType: "application/problem+json");
    }

    public static IResult ValidationProblem(
        this HttpContext context,
        IDictionary<string, string[]> erreurs)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(erreurs);

        var problem = new ValidationProblemDetails(erreurs)
        {
            Type = "https://medialib.local/erreurs/validation",
            Title = "La requête est invalide.",
            Status = StatusCodes.Status400BadRequest,
            Detail = "Un ou plusieurs champs sont invalides.",
            Instance = context.Request.Path,
        };
        problem.Extensions["code"] = "validation";
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        return TypedResults.Json(
            problem,
            statusCode: StatusCodes.Status400BadRequest,
            contentType: "application/problem+json");
    }

    public static string? UtilisateurId(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        return principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");
    }
}
