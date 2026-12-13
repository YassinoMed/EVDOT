namespace MediaLib.Api.IntegrationTests;

using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Infrastructure.Assistant;
using Shouldly;
using Xunit;

/// <summary>Routeur d'embeddings (ADR 0017) : Gemini primaire, NVIDIA de secours, 503 si les deux KO.</summary>
public sealed class AssistantEmbeddingRouterTests
{
    private static readonly float[] VecteurPrimaire = [9f];
    private static readonly float[] VecteurSecours = [1f, 2f];

    [Fact]
    public async Task UtiliseLePrimaireQuandIlRepond()
    {
        var primaire = new FakeEmbeddings(lever: false, vecteur: VecteurPrimaire);
        var secours = new FakeEmbeddings(lever: false, vecteur: [1f]);
        var routeur = new AssistantEmbeddingRouter(primaire, secours);

        var vecteurs = await routeur.GenererAsync(["texte"], EmbeddingUsage.Requete);

        vecteurs[0].ShouldBe(VecteurPrimaire);
        primaire.Appels.ShouldBe(1);
        secours.Appels.ShouldBe(0);
    }

    [Fact]
    public async Task BasculeSurNvidiaQuandGeminiEchoue()
    {
        var primaire = new FakeEmbeddings(lever: true);
        var secours = new FakeEmbeddings(lever: false, vecteur: VecteurSecours);
        var routeur = new AssistantEmbeddingRouter(primaire, secours);

        var vecteurs = await routeur.GenererAsync(["texte"], EmbeddingUsage.Document);

        vecteurs[0].ShouldBe(VecteurSecours);
        secours.Appels.ShouldBe(1);
    }

    [Fact]
    public async Task RenvoieIndisponibleQuandLesDeuxFournisseursEchouent()
    {
        var routeur = new AssistantEmbeddingRouter(new FakeEmbeddings(lever: true), new FakeEmbeddings(lever: true));

        await Should.ThrowAsync<AssistantUnavailableException>(() =>
            routeur.GenererAsync(["texte"], EmbeddingUsage.Requete));
    }

    private sealed class FakeEmbeddings(bool lever, float[]? vecteur = null) : IEmbeddingProvider
    {
        public int Appels { get; private set; }

        public Task<IReadOnlyList<float[]>> GenererAsync(
            IReadOnlyList<string> textes,
            EmbeddingUsage usage,
            CancellationToken ct = default)
        {
            Appels++;
            if (lever)
            {
                throw new AssistantProviderException("Fournisseur indisponible.");
            }

            IReadOnlyList<float[]> resultat = textes.Select(_ => vecteur ?? [0f]).ToList();
            return Task.FromResult(resultat);
        }
    }
}
