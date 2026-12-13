namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

/// <summary>
/// E6-2 / ADR 0019 — cache de lecture du catalogue (HybridCache) : la liste paginée
/// est mise en cache puis servie sans erreur, et toute écriture /api invalide le
/// tag « catalogue » pour que la liste reflète immédiatement la mutation.
/// </summary>
public sealed class CacheCatalogueTests
{
    [Fact]
    public async Task ListeLivresMiseEnCachePuisServieSansErreur()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();

        // Deux appels identiques : le second est servi depuis le cache (L1).
        using var premiere = await client.GetAsync("/api/livres?page=1&taille=10", CancellationToken.None);
        using var seconde = await client.GetAsync("/api/livres?page=1&taille=10", CancellationToken.None);

        premiere.StatusCode.ShouldBe(HttpStatusCode.OK);
        seconde.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await seconde.Content
            .ReadFromJsonAsync<PagedResult<LivreResume>>(CancellationToken.None);
        page.ShouldNotBeNull();
    }

    [Fact]
    public async Task ApresCreationDeLivreLaListeRefleteImmediateLeNouveauLivre()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await CreerAdminAsync(factory, client, $"cache-{Guid.NewGuid():N}@test.local");
        var titre = $"Livre cache {Guid.NewGuid():N}";

        // Amorce le cache de la liste complète.
        using var avant = await client.GetAsync("/api/livres?tri=titre&sens=asc&taille=100", CancellationToken.None);
        avant.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Écriture : création d'un livre (doit invalider le tag « catalogue »).
        var auteurs = await client.GetFromJsonAsync<List<AuteurDto>>("/api/auteurs", CancellationToken.None);
        var categories = await client.GetFromJsonAsync<List<CategorieDto>>("/api/categories", CancellationToken.None);
        auteurs.ShouldNotBeNull();
        auteurs.ShouldNotBeEmpty();
        categories.ShouldNotBeNull();
        categories.ShouldNotBeEmpty();

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/livres")
        {
            Content = JsonContent.Create(new LivreCreer
            {
                Titre = titre,
                Isbn = IsbnTreizeValide(),
                NombreExemplaires = 1,
                AuteurId = auteurs![0].Id,
                CategorieId = categories![0].Id,
            }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        using var creation = await client.SendAsync(requete, CancellationToken.None);
        creation.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Lecture après écriture : le nouveau livre doit apparaître immédiatement.
        using var apres = await client.GetAsync("/api/livres?tri=titre&sens=asc&taille=100", CancellationToken.None);
        apres.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await apres.Content
            .ReadFromJsonAsync<PagedResult<LivreResume>>(CancellationToken.None);
        page.ShouldNotBeNull();
        page!.Items.ShouldContain(livre => livre.Titre == titre);
    }

    private static async Task<string> CreerAdminAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        using var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email, motDePasse = "Cache1234A", nom = "Cache", prenom = "Test" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var scope = factory.Services.CreateScope();
        var utilisateurs = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var utilisateur = await utilisateurs.FindByEmailAsync(email);
        utilisateur.ShouldNotBeNull();
        (await utilisateurs.AddToRoleAsync(utilisateur!, Roles.Admin)).Succeeded.ShouldBeTrue();

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Cache1234A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content
            .ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        jetons.ShouldNotBeNull();
        return jetons!.AccessToken;
    }

    /// <summary>ISBN-13 aléatoire avec clé de contrôle valide.</summary>
    private static string IsbnTreizeValide()
    {
        var chiffres = new List<int> { 9, 7, 8 };
        for (var i = 0; i < 9; i++)
        {
            chiffres.Add(Random.Shared.Next(0, 10));
        }

        var somme = 0;
        for (var i = 0; i < 12; i++)
        {
            somme += chiffres[i] * (i % 2 == 0 ? 1 : 3);
        }

        chiffres.Add((10 - (somme % 10)) % 10);
        return string.Concat(chiffres);
    }
}
