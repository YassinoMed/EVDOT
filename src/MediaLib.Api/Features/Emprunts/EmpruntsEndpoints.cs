namespace MediaLib.Api.Features.Emprunts;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class EmpruntsEndpoints
{
    public static IEndpointRouteBuilder MapEmpruntsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/emprunts").WithTags("Emprunts");

        groupe.MapPost("", async (
                EmpruntCreer demande,
                IEmpruntService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service
                    .EmprunterAsync(utilisateurId, demande, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created($"/api/emprunts/{resultat.Valeur!.Id}", resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("CreerEmprunt")
            .WithSummary("Emprunter un livre (R1 à R3)")
            .Produces<EmpruntDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPost("/{id:int}/prolonger", async (
                int id,
                IEmpruntService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var peutGererCatalogue = principal.IsInRole(Roles.Bibliothecaire)
                    || principal.IsInRole(Roles.Admin);
                var resultat = await service
                    .ProlongerAsync(id, utilisateurId, peutGererCatalogue, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("ProlongerEmprunt")
            .WithSummary("Prolonger un emprunt de 21 jours (2 prolongations maximum)")
            .Produces<EmpruntDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapGet("/moi", async (
                IEmpruntService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var emprunts = await service.MesEmpruntsAsync(utilisateurId, ct).ConfigureAwait(false);
                return TypedResults.Ok(emprunts);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("MesEmprunts")
            .WithSummary("Mes emprunts")
            .Produces<List<EmpruntDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapPost("/{id:int}/retour", async (
                int id,
                IEmpruntService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var peutGererCatalogue = principal.IsInRole(Roles.Bibliothecaire)
                    || principal.IsInRole(Roles.Admin);
                var resultat = await service
                    .RetournerAsync(id, utilisateurId, peutGererCatalogue, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("RetournerLivre")
            .WithSummary("Retourner un emprunt propre ou gérer par le personnel")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapGet("", async (
                bool? enRetard,
                int page,
                int taille,
                IEmpruntService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service
                    .ListerAsync(enRetard == true, page <= 0 ? 1 : page, taille <= 0 ? 20 : taille, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ListerEmprunts")
            .WithSummary("Suivi des emprunts paginé (Bibliothecaire ou Admin)")
            .Produces<PagedResult<EmpruntAdminDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
