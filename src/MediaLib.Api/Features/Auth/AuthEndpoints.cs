namespace MediaLib.Api.Features.Auth;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/auth").WithTags("Auth");

        groupe.MapPost("/inscription", async (
                InscriptionRequest demande,
                IAuthService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.InscrireAsync(demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created("/api/auth/moi", resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("Inscription")
            .WithSummary("Créer un compte Membre")
            .Produces<ProfilDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        groupe.MapPost("/connexion", async (
                ConnexionRequest demande,
                IAuthService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ConnecterAsync(demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("Connexion")
            .WithSummary("Ouvrir une session (JWT court et refresh opaque rotatif)")
            .Produces<TokenResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        groupe.MapPost("/refresh", async (
                RefreshTokenRequest demande,
                IAuthService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service
                    .RafraichirAsync(demande.RefreshToken, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("Refresh")
            .WithSummary("Rafraîchir la session avec rotation et détection de réutilisation")
            .Produces<TokenResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        groupe.MapPost("/deconnexion", async (
                IAuthService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.DeconnecterAsync(utilisateurId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization()
            .WithName("Deconnexion")
            .WithSummary("Révoquer tous les refresh tokens de l'utilisateur")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapGet("/moi", async (
                IAuthService service,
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
                    .ObtenirProfilAsync(utilisateurId, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization()
            .WithName("Moi")
            .WithSummary("Profil de l'utilisateur connecté")
            .Produces<ProfilDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return groupe;
    }
}
