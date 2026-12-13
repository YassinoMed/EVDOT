namespace MediaLib.Api.Features.Compte;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class CompteProfilEndpoints
{
    public static IEndpointRouteBuilder MapCompteProfilEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/compte").WithTags("Compte");

        groupe.MapPut("/profil", async (
                ProfilMajRequest demande,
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
                    .ModifierProfilAsync(utilisateurId, demande, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization()
            .WithName("ModifierProfil")
            .WithSummary("Modifier ses informations personnelles (e-mail, nom, prénom)")
            .Produces<ProfilDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
