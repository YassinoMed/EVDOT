namespace MediaLib.Infrastructure.Assistant;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;

/// <summary>
/// Réindexation de l'index public de l'assistant : catalogue uniquement
/// (livres, auteurs, catégories). Aucune donnée personnelle n'est jamais indexée.
/// Idempotent : les fragments inchangés (même hash de contenu) conservent leur vecteur.
/// </summary>
public sealed class AssistantIndexer(
    IUnitOfWork uow,
    IEmbeddingProvider embeddings,
    IAssistantIndexStore store,
    IClock horloge) : IAssistantIndexer
{
    private const int TailleLotEmbedding = 16;

    public async Task<AssistantReindexResultat> ReindexerAsync(CancellationToken ct = default)
    {
        var livres = await uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var auteurs = await uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        var categories = await uow.Categories.ListeAsync(ct).ConfigureAwait(false);

        var auteurParId = auteurs.ToDictionary(a => a.Id);
        var categorieParId = categories.ToDictionary(c => c.Id);
        var titreParAuteur = livres
            .GroupBy(l => l.AuteurId)
            .ToDictionary(g => g.Key, g => g.Select(l => l.Titre).ToList());
        var titreParCategorie = livres
            .GroupBy(l => l.CategorieId)
            .ToDictionary(g => g.Key, g => g.Select(l => l.Titre).ToList());

        var documents = new List<(string Type, string SourceId, string Titre, string? Url, string Contenu)>();
        foreach (var livre in livres)
        {
            var auteur = auteurParId.GetValueOrDefault(livre.AuteurId);
            var categorie = categorieParId.GetValueOrDefault(livre.CategorieId);
            var contenu = new StringBuilder(700);
            contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Livre : {livre.Titre}"));
            contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Auteur : {auteur?.NomComplet ?? "inconnu"}"));
            contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Catégorie : {categorie?.Libelle ?? "inconnue"}"));
            if (livre.AnneePublication is { } annee)
            {
                contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Année : {annee}"));
            }

            contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"ISBN : {livre.Isbn.Valeur}"));
            contenu.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"Disponibilité : {livre.NombreDisponibles} exemplaire(s) disponible(s) sur {livre.NombreExemplaires}."));
            if (!string.IsNullOrWhiteSpace(livre.Resume))
            {
                contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Résumé : {livre.Resume}"));
            }

            documents.Add(("livre", livre.Id.ToString(CultureInfo.InvariantCulture), livre.Titre, $"/livres/{livre.Id}", contenu.ToString()));
        }

        foreach (var auteur in auteurs)
        {
            var contenu = new StringBuilder(500);
            contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Auteur : {auteur.NomComplet}"));
            if (!string.IsNullOrWhiteSpace(auteur.Biographie))
            {
                contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Biographie : {auteur.Biographie}"));
            }

            if (titreParAuteur.TryGetValue(auteur.Id, out var ouvrages) && ouvrages.Count > 0)
            {
                contenu.AppendLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Ouvrages au catalogue : {string.Join(", ", ouvrages.Take(20))}"));
            }

            documents.Add(("auteur", auteur.Id.ToString(CultureInfo.InvariantCulture), auteur.NomComplet, $"/auteurs/{auteur.Id}", contenu.ToString()));
        }

        foreach (var categorie in categories)
        {
            var contenu = new StringBuilder(400);
            contenu.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Catégorie : {categorie.Libelle}"));
            if (titreParCategorie.TryGetValue(categorie.Id, out var ouvrages) && ouvrages.Count > 0)
            {
                contenu.AppendLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Ouvrages au catalogue : {string.Join(", ", ouvrages.Take(20))}"));
            }

            documents.Add(("categorie", categorie.Id.ToString(CultureInfo.InvariantCulture), categorie.Libelle, $"/categories/{categorie.Id}", contenu.ToString()));
        }

        try
        {
            var existants = (await store.ListerTousAsync(ct).ConfigureAwait(false))
                .GroupBy(c => (c.TypeSource, c.SourceId))
                .ToDictionary(g => g.Key, g => g.First());
            var maintenant = horloge.UtcNow;
            var fragments = new List<AssistantIndexChunk>(documents.Count);
            var aPlonger = new List<(AssistantIndexChunk Fragment, string Texte)>();

            foreach (var (type, sourceId, titre, url, contenu) in documents)
            {
                var texte = Tronquer(contenu.Trim(), AssistantIndexChunk.ContenuLongueurMax);
                var hash = Empreinte(texte);
                if (existants.TryGetValue((type, sourceId), out var ancien)
                    && string.Equals(ancien.ContenuHash, hash, StringComparison.Ordinal)
                    && ancien.Vecteur.Length > 0)
                {
                    fragments.Add(new AssistantIndexChunk(
                        Guid.NewGuid(), type, sourceId, titre, texte, url, hash, ancien.Vecteur, maintenant));
                    continue;
                }

                var fragment = new AssistantIndexChunk(
                    Guid.NewGuid(), type, sourceId, titre, texte, url, hash, [], maintenant);
                fragments.Add(fragment);
                aPlonger.Add((fragment, texte));
            }

            foreach (var lot in aPlonger.Chunk(TailleLotEmbedding))
            {
                var vecteurs = await embeddings
                    .GenererAsync(lot.Select(t => t.Texte).ToList(), EmbeddingUsage.Document, ct)
                    .ConfigureAwait(false);
                if (vecteurs.Count != lot.Length)
                {
                    throw new AssistantProviderException(
                        "Le fournisseur d'embedding a retourné un nombre de vecteurs inattendu.");
                }

                for (var i = 0; i < lot.Length; i++)
                {
                    lot[i].Fragment.DefinirVecteur(vecteurs[i]);
                }
            }

            await store.RemplacerAsync(fragments, ct).ConfigureAwait(false);
            await store
                .MarquerEtatAsync(horloge.UtcNow, fragments.Count, "succes", null, ct)
                .ConfigureAwait(false);

            return new AssistantReindexResultat(
                documents.Count,
                fragments.Count,
                Math.Max(0, existants.Count - documents.Count),
                TimeSpan.Zero);
        }
        catch (AssistantProviderException)
        {
            await store
                .MarquerEtatAsync(horloge.UtcNow, 0, "echec", "Fournisseur d'embedding indisponible", ct)
                .ConfigureAwait(false);
            throw;
        }
    }

    private static string Tronquer(string valeur, int longueurMax) =>
        valeur.Length <= longueurMax ? valeur : valeur[..longueurMax];

    private static string Empreinte(string texte)
    {
        var octets = SHA256.HashData(Encoding.UTF8.GetBytes(texte));
        return Convert.ToHexString(octets);
    }
}
