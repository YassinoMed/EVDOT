namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

/// <summary>
/// Courses critiques de circulation (stratégie de tests, Partie 22) : emprunt simultané sur le
/// dernier exemplaire, course de réservations (FIFO) et doublons de requêtes. Chaque test démarre
/// une base SQLite isolée (SqliteApiFactory) et passe par l'API réelle, jamais par des fakes.
/// </summary>
public sealed class CirculationConcurrenceTests
{
    [Fact]
    public async Task DeuxEmpruntsSimultanesSurLeDernierExemplaireProduisentExactementUnSucces()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-concurrence@circulation.test");
        var membreA = await MembreAsync(factory, client, "membre-a@circulation.test");
        var membreB = await MembreAsync(factory, client, "membre-b@circulation.test");

        var livreId = await CreerLivreExemplaireUniqueAsync(client, admin.Jeton, "dernier-exemplaire");

        var tacheA = EmprunterAsync(client, membreA.Jeton, livreId);
        var tacheB = EmprunterAsync(client, membreB.Jeton, livreId);
        await Task.WhenAll(tacheA, tacheB);
        using var reponseA = await tacheA;
        using var reponseB = await tacheB;

        var statuts = new[] { reponseA.StatusCode, reponseB.StatusCode };
        statuts.Count(statut => statut == HttpStatusCode.Created).ShouldBe(1);
        statuts.Count(statut => statut == HttpStatusCode.Conflict).ShouldBe(1);

        using var conflit = reponseA.StatusCode == HttpStatusCode.Conflict ? reponseA : reponseB;
        var code = await LireCodeAsync(conflit);
        (code == "indisponible" || code == "conflit-concurrence")
            .ShouldBeTrue($"le refus doit être une erreur métier 409, reçu : {code}");

        // État final : stock intact (invariant R6), un seul emprunt créé au total.
        var livre = await client.GetFromJsonAsync<LivreDetail>(
            $"/api/livres/{livreId}",
            CancellationToken.None);
        livre.ShouldNotBeNull();
        livre!.NombreExemplaires.ShouldBe(1);
        livre.NombreDisponibles.ShouldBe(0);

        var totalEmprunts = (await CompterEmpruntsAsync(client, membreA.Jeton))
            + (await CompterEmpruntsAsync(client, membreB.Jeton));
        totalEmprunts.ShouldBe(1);
    }

    [Fact]
    public async Task ReservationsSimultaneesSurLivreEpuiseRespectentLeFifoDeLaFile()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-fifo@circulation.test");
        var membreA = await MembreAsync(factory, client, "membre-a@fifo.test");
        var membreB = await MembreAsync(factory, client, "membre-b@fifo.test");
        var membreC = await MembreAsync(factory, client, "membre-c@fifo.test");

        var livreId = await CreerLivreExemplaireUniqueAsync(client, admin.Jeton, "fifo");

        // Le livre devient indisponible : l'unique exemplaire est emprunté.
        using var reponseEmprunt = await EmprunterAsync(client, membreA.Jeton, livreId);
        reponseEmprunt.StatusCode.ShouldBe(HttpStatusCode.Created);

        var tacheB = ReserverAsync(client, membreB.Jeton, livreId);
        var tacheC = ReserverAsync(client, membreC.Jeton, livreId);
        await Task.WhenAll(tacheB, tacheC);
        using var reponseB = await tacheB;
        using var reponseC = await tacheC;

        reponseB.StatusCode.ShouldBe(HttpStatusCode.Created);
        reponseC.StatusCode.ShouldBe(HttpStatusCode.Created);

        var reservationB = await reponseB.Content
            .ReadFromJsonAsync<ReservationDto>(CancellationToken.None);
        var reservationC = await reponseC.Content
            .ReadFromJsonAsync<ReservationDto>(CancellationToken.None);
        reservationB.ShouldNotBeNull();
        reservationC.ShouldNotBeNull();
        reservationB!.Statut.ShouldBe("EnAttente");
        reservationC!.Statut.ShouldBe("EnAttente");

        // File FIFO : rangs 1 et 2, et le rang 1 revient à la réservation arrivée en premier
        // (plus petit Id — ordre d'insertion, cf. journal 2026-12-06).
        var rangB = reservationB.Rang;
        var rangC = reservationC.Rang;
        rangB.ShouldNotBeNull();
        rangC.ShouldNotBeNull();
        new[] { rangB, rangC }.ShouldBe(new int?[] { 1, 2 }, ignoreOrder: true);

        var premiereArrivee = Math.Min(reservationB.Id, reservationC.Id);
        (rangB == 1 ? reservationB.Id : reservationC.Id).ShouldBe(premiereArrivee);
    }

    [Fact]
    public async Task AjoutsSimultanesDuMemeFavoriProduisentUnEtatIdempotent()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-favori@circulation.test");
        var membre = await MembreAsync(factory, client, "membre-favori@circulation.test");

        var livreId = await CreerLivreExemplaireUniqueAsync(client, admin.Jeton, "favori");

        // Double requête simultanée du même membre sur le même livre : le résultat ne doit
        // jamais être une erreur serveur et l'état final doit contenir exactement un favori.
        var tacheUn = AjouterFavoriAsync(client, membre.Jeton, livreId);
        var tacheDeux = AjouterFavoriAsync(client, membre.Jeton, livreId);
        await Task.WhenAll(tacheUn, tacheDeux);
        using var reponseUn = await tacheUn;
        using var reponseDeux = await tacheDeux;

        reponseUn.StatusCode.ShouldNotBe(HttpStatusCode.InternalServerError);
        reponseDeux.StatusCode.ShouldNotBe(HttpStatusCode.InternalServerError);

        var favoris = await LireFavorisAsync(client, membre.Jeton);
        favoris.Count(favori => favori.LivreId == livreId).ShouldBe(1);
    }

    private static async Task<(string Jeton, string Email)> MembreAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        using var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email, motDePasse = "Concurrence1A", nom = "Membre", prenom = "Test" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Concurrence1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content
            .ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        jetons.ShouldNotBeNull();
        return (jetons!.AccessToken, email);
    }

    private static async Task<(string Jeton, string Email)> AdminAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        await MembreAsync(factory, client, email);
        using var scope = factory.Services.CreateScope();
        var utilisateurs = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var utilisateur = await utilisateurs.FindByEmailAsync(email);
        utilisateur.ShouldNotBeNull();
        (await utilisateurs.AddToRoleAsync(utilisateur!, Roles.Admin)).Succeeded.ShouldBeTrue();

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Concurrence1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content
            .ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        jetons.ShouldNotBeNull();
        return (jetons!.AccessToken, email);
    }

    /// <summary>Crée un livre d'exemplaire unique via l'API (nécessite PeutGererCatalogue).</summary>
    private static async Task<int> CreerLivreExemplaireUniqueAsync(
        HttpClient client,
        string jetonAdmin,
        string suffixe)
    {
        using var reponseAuteurs = await client.GetAsync("/api/auteurs", CancellationToken.None);
        reponseAuteurs.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auteurs = await reponseAuteurs.Content
            .ReadFromJsonAsync<List<AuteurDto>>(CancellationToken.None);

        using var reponseCategories = await client.GetAsync("/api/categories", CancellationToken.None);
        reponseCategories.StatusCode.ShouldBe(HttpStatusCode.OK);
        var categories = await reponseCategories.Content
            .ReadFromJsonAsync<List<CategorieDto>>(CancellationToken.None);

        auteurs.ShouldNotBeNull();
        auteurs.ShouldNotBeEmpty();
        categories.ShouldNotBeNull();
        categories.ShouldNotBeEmpty();

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/livres")
        {
            Content = JsonContent.Create(new LivreCreer
            {
                Titre = $"Livre concurrence {suffixe}",
                Isbn = IsbnTreizeValide(),
                NombreExemplaires = 1,
                AuteurId = auteurs![0].Id,
                CategorieId = categories![0].Id,
            }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var livre = await reponse.Content
            .ReadFromJsonAsync<LivreDetail>(CancellationToken.None);
        livre.ShouldNotBeNull();
        return livre!.Id;
    }

    private static async Task<HttpResponseMessage> EmprunterAsync(
        HttpClient client,
        string jeton,
        int livreId)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/emprunts")
        {
            Content = JsonContent.Create(new EmpruntCreer { LivreId = livreId }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return await client.SendAsync(requete, CancellationToken.None);
    }

    private static async Task<HttpResponseMessage> ReserverAsync(
        HttpClient client,
        string jeton,
        int livreId)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/reservations")
        {
            Content = JsonContent.Create(new ReservationCreer { LivreId = livreId }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return await client.SendAsync(requete, CancellationToken.None);
    }

    private static async Task<HttpResponseMessage> AjouterFavoriAsync(
        HttpClient client,
        string jeton,
        int livreId)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Put, $"/api/favoris/{livreId}");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return await client.SendAsync(requete, CancellationToken.None);
    }

    private static async Task<List<FavoriDto>> LireFavorisAsync(HttpClient client, string jeton)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Get, "/api/favoris");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var favoris = await reponse.Content
            .ReadFromJsonAsync<List<FavoriDto>>(CancellationToken.None);
        favoris.ShouldNotBeNull();
        return favoris!;
    }

    private static async Task<int> CompterEmpruntsAsync(HttpClient client, string jeton)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Get, "/api/emprunts/moi");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var emprunts = await reponse.Content
            .ReadFromJsonAsync<List<EmpruntDto>>(CancellationToken.None);
        emprunts.ShouldNotBeNull();
        return emprunts!.Count;
    }

    private static async Task<string?> LireCodeAsync(HttpResponseMessage reponse)
    {
        var contenu = await reponse.Content.ReadAsStringAsync(CancellationToken.None);
        using var document = JsonDocument.Parse(contenu);
        return document.RootElement.TryGetProperty("code", out var code)
                && code.ValueKind == JsonValueKind.String
            ? code.GetString()
            : null;
    }

    /// <summary>ISBN-13 aléatoire avec clé de contrôle valide (les autres livres du seed ne gênent pas).</summary>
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
