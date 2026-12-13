namespace MediaLib.Api.Features.Auth;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Ports;
using MediaLib.Application.Services.AuthExternes;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

/// <summary>
/// Endpoints d'authentification externe (ADR 0020, Phase 4.5) : démarrage de flux,
/// rappel (code+state échangés côté serveur), gestion des comptes liés. Les secrets
/// restent côté serveur ; les erreurs internes des fournisseurs ne sont jamais
/// détaillées au client.
/// </summary>
public static class AuthExternesEndpoints
{
    public static IEndpointRouteBuilder MapAuthExternesEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/auth/external").WithTags("Auth externe");

        // Démarrage du flux de connexion (le BFF redirige le navigateur vers urlAutorisation).
        groupe.MapGet("/{fournisseur}", async (
                string fournisseur,
                IAuthentificationExterneService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var urlRetour = context.Request.Query["urlRetour"].ToString();
                if (string.IsNullOrWhiteSpace(urlRetour))
                {
                    urlRetour = "/";
                }

                var resultat = await service.DemarrerConnexionAsync(fournisseur, urlRetour, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("DemarrerConnexionExterne")
            .WithSummary("Démarrer une connexion Google/GitHub (renvoie l'URL d'autorisation)")
            .Produces<DemandeAutorisationExterne>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // Rappel : échange code+state contre jetons (connexion/inscription) ou liaison.
        groupe.MapPost("/callback", async (
                RappelExterneDemande demande,
                IAuthentificationExterneService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.TerminerAsync(demande.Code, demande.Etat, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .RequireRateLimiting("auth")
            .WithName("RappelConnexionExterne")
            .WithSummary("Rappel du fournisseur : valide code+state puis émet les jetons ou lie le compte")
            .Produces<ResultatConnexionExterne>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // Démarrage du flux de liaison : exige une session MediaLib authentifiée.
        groupe.MapGet("/{fournisseur}/lier", async (
                string fournisseur,
                ClaimsPrincipal principal,
                IAuthentificationExterneService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var urlRetour = context.Request.Query["urlRetour"].ToString();
                if (string.IsNullOrWhiteSpace(urlRetour))
                {
                    urlRetour = "/profil/securite";
                }

                var resultat = await service
                    .DemarrerLiaisonAsync(utilisateurId, fournisseur, urlRetour, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("DemarrerLiaisonExterne")
            .WithSummary("Démarrer la liaison d'un compte Google/GitHub au profil courant")
            .Produces<DemandeAutorisationExterne>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // Comptes externes rattachés + état du mot de passe local.
        groupe.MapGet("/comptes", async (
                ClaimsPrincipal principal,
                IAuthentificationExterneService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.ComptesAsync(utilisateurId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("ComptesExternes")
            .WithSummary("Lister les identités externes rattachées au profil")
            .Produces<ComptesExternesDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // Dé-liaison : refusée si dernière méthode d'authentification utilisable.
        groupe.MapDelete("/comptes/{fournisseur}", async (
                string fournisseur,
                ClaimsPrincipal principal,
                IAuthentificationExterneService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.DeLierAsync(utilisateurId, fournisseur, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("DeLierCompteExterne")
            .WithSummary("Détacher un compte externe du profil courant")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}

/// <summary>Corps du rappel externe (code + état opaque) — jamais de secret côté client.</summary>
public sealed record RappelExterneDemande(string Code, string Etat);
