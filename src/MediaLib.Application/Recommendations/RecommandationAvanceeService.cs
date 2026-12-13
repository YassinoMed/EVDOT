namespace MediaLib.Application.Recommendations;

using System.Globalization;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

/// <summary>
/// Orchestration du moteur de recommandation hybride (ADR 0018) : dérive les
/// signaux des données existantes (emprunts, favoris, index assistant) puis
/// délègue le scoring normalisé à <see cref="ScoringRecommandation"/>.
/// Aucune nouvelle table en v1 : persistance des profils/feedbacks reportée (2b).
/// </summary>
public sealed class RecommandationAvanceeService(
    IUnitOfWork uow,
    IAssistantIndexStore indexStore,
    RecommandationOptions options,
    IClock clock) : IRecommandationAvanceeService
{
    public async Task<Resultat<RecommandationsResultat>> PourMoiAsync(
        string utilisateurId,
        int? limite,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            return Resultat<RecommandationsResultat>.Echec(ErreursMetier.UtilisateurRequis);
        }

        var livres = await uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var tousEmprunts = await uow.Emprunts.ListeAsync(ct).ConfigureAwait(false);
        var historique = (await uow.Emprunts.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false))
            .Select(emprunt => emprunt.LivreId)
            .Distinct()
            .ToHashSet();
        var favoris = (await uow.Favoris.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false))
            .Select(favori => favori.LivreId)
            .ToHashSet();

        var (empruntsParLivre, populariteRelative) = PopulariteGlobale(tousEmprunts);
        var contexte = await ConstruireContexteAsync(utilisateurId, historique, tousEmprunts, ct).ConfigureAwait(false);
        var vecteurs = await VecteursParLivreAsync(ct).ConfigureAwait(false);

        var candidats = livres
            .Where(livre => livre.NombreDisponibles > 0)
            .Where(livre => !historique.Contains(livre.Id))
            .Where(livre => !favoris.Contains(livre.Id));

        var items = new List<(double Score, RecommandationAvancee Item)>();
        foreach (var livre in candidats)
        {
            var candidat = new SignalLivre(
                livre.Id,
                livre.CategorieId,
                livre.AuteurId,
                livre.NombreDisponibles,
                populariteRelative(livre.Id),
                vecteurs.GetValueOrDefault(livre.Id));

            var score = ScoringRecommandation.CalculerPersonnalisee(candidat, contexte, options);
            if (score.ScoreTotal <= options.SeuilScore)
            {
                continue;
            }

            items.Add((score.ScoreTotal, await ConstruireItemAsync(livre, score, ct).ConfigureAwait(false)));
        }

        return Resultat<RecommandationsResultat>.Succes(
            Assembler(contexte.DemarrageAFroid, items, limite ?? options.LimiteDefaut, options.VersionModele));
    }

    public async Task<Resultat<RecommandationsResultat>> SimilairesAsync(
        int livreId,
        int? limite,
        CancellationToken ct = default)
    {
        var livres = await uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var reference = livres.FirstOrDefault(livre => livre.Id == livreId);
        if (reference is null)
        {
            return Resultat<RecommandationsResultat>.Echec(ErreurMetier.LivreIntrouvable);
        }

        var vecteurs = await VecteursParLivreAsync(ct).ConfigureAwait(false);
        var signalReference = new SignalLivre(
            reference.Id,
            reference.CategorieId,
            reference.AuteurId,
            reference.NombreDisponibles,
            0,
            vecteurs.GetValueOrDefault(reference.Id));

        var items = new List<(double Score, RecommandationAvancee Item)>();
        foreach (var livre in livres.Where(l => l.NombreDisponibles > 0 && l.Id != livreId))
        {
            var candidat = new SignalLivre(
                livre.Id,
                livre.CategorieId,
                livre.AuteurId,
                livre.NombreDisponibles,
                0,
                vecteurs.GetValueOrDefault(livre.Id));

            var score = ScoringRecommandation.CalculerSimilaire(candidat, signalReference, options);
            if (score is null || score.ScoreTotal <= options.SeuilScore)
            {
                continue;
            }

            items.Add((score.ScoreTotal, await ConstruireItemAsync(livre, score, ct).ConfigureAwait(false)));
        }

        return Resultat<RecommandationsResultat>.Succes(
            Assembler(demarrageAFroid: false, items, limite ?? options.LimiteDefaut, options.VersionModele));
    }

    public async Task<Resultat<RecommandationsResultat>> TendanceAsync(
        int? limite,
        CancellationToken ct = default)
    {
        var livres = await uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var tousEmprunts = await uow.Emprunts.ListeAsync(ct).ConfigureAwait(false);
        var (empruntsParLivre, populariteRelative) = PopulariteGlobale(tousEmprunts);

        var items = new List<(double Score, RecommandationAvancee Item)>();
        foreach (var livre in livres.Where(l => l.NombreDisponibles > 0 && empruntsParLivre.GetValueOrDefault(l.Id) > 0))
        {
            var relative = populariteRelative(livre.Id);
            var explications = new List<string>
            {
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Populaire : {empruntsParLivre.GetValueOrDefault(livre.Id)} emprunt(s) enregistrés."),
            };
            var composantes = new Dictionary<string, double>(StringComparer.Ordinal)
            {
                [ScoringRecommandation.ComposantePopularite] = relative,
            };
            items.Add(
                (relative,
                    await ConstruireItemAsync(livre, new ScoreRecommandation(relative, composantes, explications), ct)
                        .ConfigureAwait(false)));
        }

        return Resultat<RecommandationsResultat>.Succes(
            Assembler(demarrageAFroid: false, items, limite ?? options.LimiteDefaut, options.VersionModele));
    }

    public async Task<Resultat<bool>> EnregistrerFeedbackAsync(
        string utilisateurId,
        int livreId,
        string type,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            return Resultat<bool>.Echec(ErreursMetier.UtilisateurRequis);
        }

        var typesValides = new[] { "interesse", "pas-interesse", "deja-lu", "sans-interet" };
        if (!typesValides.Contains(type, StringComparer.Ordinal))
        {
            return Resultat<bool>.Echec(ErreurMetier.ParametreInvalide);
        }

        var livre = await uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false);
        if (livre is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.LivreIntrouvable);
        }

        // v1 : le feedback est tracé au journal d'audit (sans table dédiée, ADR 0018 §6).
        await uow.JournalAudit.AjouterAsync(
            new JournalAudit(
                0,
                utilisateurId,
                "recommandation-feedback",
                "Livre",
                livreId.ToString(CultureInfo.InvariantCulture),
                $"type={type}",
                clock.UtcNow,
                null),
            ct).ConfigureAwait(false);
        await uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    // ---- Construction des signaux ----

    private async Task<ContexteUtilisateur> ConstruireContexteAsync(
        string utilisateurId,
        HashSet<int> historique,
        IReadOnlyCollection<Emprunt> tousEmprunts,
        CancellationToken ct)
    {
        if (historique.Count == 0)
        {
            return new ContexteUtilisateur(
                DemarrageAFroid: true,
                new Dictionary<int, double>(),
                new Dictionary<int, double>(),
                new Dictionary<int, double>(),
                ProfilSemantique: null);
        }

        var livres = await uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);
        var categories = new Dictionary<int, int>();
        var auteurs = new Dictionary<int, int>();
        foreach (var livreId in historique)
        {
            if (livreParId.GetValueOrDefault(livreId) is not { } livre)
            {
                continue;
            }

            categories[livre.CategorieId] = categories.GetValueOrDefault(livre.CategorieId) + 1;
            auteurs[livre.AuteurId] = auteurs.GetValueOrDefault(livre.AuteurId) + 1;
        }

        // Co-emprunts : quels livres les lecteurs ayant un goût commun ont-ils aussi empruntés ?
        var coEmprunts = new Dictionary<int, int>();
        foreach (var ensemble in tousEmprunts
                     .Where(emprunt => emprunt.UtilisateurId != utilisateurId)
                     .GroupBy(emprunt => emprunt.UtilisateurId)
                     .Select(groupe => groupe.Select(emprunt => emprunt.LivreId).Distinct().ToHashSet())
                     .Where(ensemble => ensemble.Overlaps(historique)))
        {
            foreach (var livreId in ensemble.Where(livreId => !historique.Contains(livreId)))
            {
                coEmprunts[livreId] = coEmprunts.GetValueOrDefault(livreId) + 1;
            }
        }

        return new ContexteUtilisateur(
            DemarrageAFroid: false,
            NormaliserComptages(categories),
            NormaliserComptages(auteurs),
            NormaliserComptages(coEmprunts),
            await ProfilSemantiqueAsync(historique, ct).ConfigureAwait(false));
    }

    private async Task<float[]?> ProfilSemantiqueAsync(IReadOnlySet<int> historique, CancellationToken ct)
    {
        var vecteurs = await VecteursParLivreAsync(ct).ConfigureAwait(false);
        var retenus = historique
            .Select(livreId => vecteurs.GetValueOrDefault(livreId))
            .Where(vecteur => vecteur is { Length: > 0 })
            .ToList();
        if (retenus.Count == 0)
        {
            return null;
        }

        var dimension = retenus[0]!.Length;
        var moyenne = new double[dimension];
        foreach (var vecteur in retenus)
        {
            if (vecteur!.Length != dimension)
            {
                continue;
            }

            for (var i = 0; i < dimension; i++)
            {
                moyenne[i] += vecteur[i];
            }
        }

        double norme = 0;
        for (var i = 0; i < dimension; i++)
        {
            norme += moyenne[i] * moyenne[i];
        }

        if (norme <= double.Epsilon)
        {
            return null;
        }

        var profil = new float[dimension];
        for (var i = 0; i < dimension; i++)
        {
            profil[i] = (float)(moyenne[i] / Math.Sqrt(norme));
        }

        return profil;
    }

    private async Task<IReadOnlyDictionary<int, float[]>> VecteursParLivreAsync(CancellationToken ct)
    {
        var chunks = await indexStore.ListerActifsAsync(options.TailleMaxIndex, ct).ConfigureAwait(false);
        var vecteurs = new Dictionary<int, float[]>();
        foreach (var chunk in chunks)
        {
            if (chunk.TypeSource == "livre"
                && int.TryParse(chunk.SourceId, CultureInfo.InvariantCulture, out var livreId)
                && chunk.Vecteur is { Length: > 0 })
            {
                vecteurs[livreId] = chunk.Vecteur;
            }
        }

        return vecteurs;
    }

    /// <summary>Comptages d'emprunts par livre + fonction de popularité relative (max = 1.0).</summary>
    private static (IReadOnlyDictionary<int, int> EmpruntsParLivre, Func<int, double> Relatif) PopulariteGlobale(
        IReadOnlyCollection<Emprunt> tousEmprunts)
    {
        var comptages = new Dictionary<int, int>();
        foreach (var emprunt in tousEmprunts)
        {
            comptages[emprunt.LivreId] = comptages.GetValueOrDefault(emprunt.LivreId) + 1;
        }

        var maximum = comptages.Count == 0 ? 0 : comptages.Values.Max();
        return (comptages, livreId => maximum > 0 ? (double)comptages.GetValueOrDefault(livreId) / maximum : 0);
    }

    private static Dictionary<int, double> NormaliserComptages(IReadOnlyDictionary<int, int> comptages)
    {
        var maximum = comptages.Count == 0 ? 0 : comptages.Values.Max();
        if (maximum <= 0)
        {
            return new Dictionary<int, double>();
        }

        return comptages.ToDictionary(paire => paire.Key, paire => (double)paire.Value / maximum);
    }

    // ---- Assemblage de la réponse ----

    private async Task<RecommandationAvancee> ConstruireItemAsync(Livre livre, ScoreRecommandation score, CancellationToken ct)
    {
        var auteur = await uow.Auteurs.TrouverParIdAsync(livre.AuteurId, ct).ConfigureAwait(false);
        var categorie = await uow.Categories.TrouverParIdAsync(livre.CategorieId, ct).ConfigureAwait(false);
        return new RecommandationAvancee(
            livre.Id,
            livre.Titre,
            auteur?.NomComplet ?? string.Empty,
            categorie?.Libelle ?? string.Empty,
            score.ScoreTotal,
            score.Explications,
            score.Composantes);
    }

    private static RecommandationsResultat Assembler(
        bool demarrageAFroid,
        List<(double Score, RecommandationAvancee Item)> items,
        int limite,
        string versionModele)
    {
        var triees = items
            .OrderByDescending(pa => pa.Score)
            .ThenBy(pa => pa.Item.LivreId)
            .Take(Math.Max(1, limite))
            .Select(pa => pa.Item)
            .ToList();
        return new RecommandationsResultat(
            VersionModele: versionModele,
            DemarrageAFroid: demarrageAFroid,
            Items: triees);
    }
}
