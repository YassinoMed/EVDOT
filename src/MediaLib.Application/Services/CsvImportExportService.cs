namespace MediaLib.Application.Services;

using System.Globalization;
using System.Text;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using MediaLib.Shared.Dto;

/// <summary>
/// Import/export CSV du catalogue, séparateur « ; », en-tête obligatoire :
/// Titre;Isbn;Resume;AnneePublication;NombreExemplaires;AuteurNom;AuteurPrenom;Categorie
/// </summary>
public sealed class CsvImportExportService : IImportExportService
{
    private const int LignesMax = 1000;
    private static readonly string[] EnTete =
    [
        "Titre",
        "Isbn",
        "Resume",
        "AnneePublication",
        "NombreExemplaires",
        "AuteurNom",
        "AuteurPrenom",
        "Categorie",
    ];

    private readonly IUnitOfWork _uow;

    public CsvImportExportService(IUnitOfWork uow) => _uow = uow;

    public async Task<byte[]> ExporterCatalogueAsync(CancellationToken ct = default)
    {
        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        var categories = await _uow.Categories.ListeAsync(ct).ConfigureAwait(false);
        var auteurParId = auteurs.ToDictionary(auteur => auteur.Id);
        var categorieParId = categories.ToDictionary(categorie => categorie.Id);

        var lignes = new List<string>(livres.Count + 1)
        {
            EcrireLigne(EnTete),
        };

        foreach (var livre in livres.OrderBy(item => item.Titre, StringComparer.OrdinalIgnoreCase))
        {
            var auteur = auteurParId.GetValueOrDefault(livre.AuteurId);
            var categorie = categorieParId.GetValueOrDefault(livre.CategorieId);
            lignes.Add(EcrireLigne(
            [
                livre.Titre,
                livre.Isbn.Valeur,
                livre.Resume ?? string.Empty,
                livre.AnneePublication?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                livre.NombreExemplaires.ToString(CultureInfo.InvariantCulture),
                auteur?.Nom ?? string.Empty,
                auteur?.Prenom ?? string.Empty,
                categorie?.Libelle ?? string.Empty,
            ]));
        }

        var texte = string.Join("\r\n", lignes) + "\r\n";
        // BOM UTF-8 pour compatibilité Excel.
        var bom = new byte[] { 0xEF, 0xBB, 0xBF };
        var corps = Encoding.UTF8.GetBytes(texte);
        var contenu = new byte[bom.Length + corps.Length];
        bom.CopyTo(contenu, 0);
        corps.CopyTo(contenu, bom.Length);
        return contenu;
    }

    public async Task<Resultat<ImportResultatDto>> ImporterCatalogueAsync(
        Stream contenu,
        CancellationToken ct = default)
    {
        string texte;
        try
        {
            using var lecteur = new StreamReader(contenu, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            texte = await lecteur.ReadToEndAsync(ct).ConfigureAwait(false);
        }
        catch (IOException)
        {
            return Resultat<ImportResultatDto>.Echec(ErreursMetier.FormatCsvInvalide);
        }

        var enregistrements = CsvParser.Parse(texte);
        if (enregistrements.Count == 0)
        {
            return Resultat<ImportResultatDto>.Echec(ErreursMetier.FormatCsvInvalide);
        }

        if (!EstEnTeteValide(enregistrements[0]))
        {
            return Resultat<ImportResultatDto>.Echec(ErreursMetier.FormatCsvInvalide);
        }

        if (enregistrements.Count - 1 > LignesMax)
        {
            return Resultat<ImportResultatDto>.Echec(ErreursMetier.FormatCsvInvalide);
        }

        var erreurs = new List<ImportErreurDto>();
        var crees = 0;
        var misAJour = 0;
        var ignores = 0;

        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        var categories = await _uow.Categories.ListeAsync(ct).ConfigureAwait(false);

        for (var index = 1; index < enregistrements.Count; index++)
        {
            var champs = enregistrements[index];
            ct.ThrowIfCancellationRequested();

            if (champs.All(champ => string.IsNullOrWhiteSpace(champ)))
            {
                ignores++;
                continue;
            }

            var traitement = await TraiterLigneAsync(champs, auteurs, categories, ct).ConfigureAwait(false);
            if (traitement.Erreur is { } erreur)
            {
                erreurs.Add(new ImportErreurDto(index + 1, erreur));
                continue;
            }

            if (traitement.Cree)
            {
                crees++;
            }
            else if (traitement.MisAJour)
            {
                misAJour++;
            }
            else
            {
                ignores++;
            }
        }

        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<ImportResultatDto>.Succes(
            new ImportResultatDto(crees, misAJour, ignores, erreurs));
    }

    private static bool EstEnTeteValide(string[] enTete) =>
        enTete.Length >= EnTete.Length
        && string.Equals(enTete[0].Trim(), "Titre", StringComparison.OrdinalIgnoreCase)
        && string.Equals(enTete[1].Trim(), "Isbn", StringComparison.OrdinalIgnoreCase);

    private async Task<(bool Cree, bool MisAJour, string? Erreur)> TraiterLigneAsync(
        string[] champs,
        List<Auteur> auteurs,
        List<Categorie> categories,
        CancellationToken ct)
    {
        if (champs.Length < EnTete.Length)
        {
            return (false, false, "Le nombre de colonnes est insuffisant.");
        }

        var titre = champs[0].Trim();
        if (titre.Length < 2)
        {
            return (false, false, "Le titre est requis (2 caractères minimum).");
        }

        var isbn = Isbn.Creer(champs[1]);
        if (!isbn.EstSucces)
        {
            return (false, false, $"ISBN invalide (« {champs[1].Trim()} »).");
        }

        if (!int.TryParse(champs[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var annee))
        {
            annee = 0;
        }

        if (annee != 0 && (annee < 1000 || annee > 2100))
        {
            return (false, false, $"Année de publication invalide ({annee}).");
        }

        if (!int.TryParse(
                champs[4].Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var exemplaires)
            || exemplaires < 1 || exemplaires > 1000)
        {
            return (false, false, "Le nombre d'exemplaires doit être compris entre 1 et 1000.");
        }

        var auteurNom = champs[5].Trim();
        var auteurPrenom = champs[6].Trim();
        var categorieLibelle = champs[7].Trim();
        if (auteurNom.Length == 0 || auteurPrenom.Length == 0 || categorieLibelle.Length == 0)
        {
            return (false, false, "Auteur (nom, prénom) et catégorie sont requis.");
        }

        var auteur = auteurs.FirstOrDefault(item =>
            string.Equals(item.Nom, auteurNom, StringComparison.OrdinalIgnoreCase)
            && string.Equals(item.Prenom, auteurPrenom, StringComparison.OrdinalIgnoreCase));
        if (auteur is null)
        {
            auteur = new Auteur(0, auteurNom, auteurPrenom, null);
            await _uow.Auteurs.AjouterAsync(auteur, ct).ConfigureAwait(false);
            auteurs.Add(auteur);
        }

        var categorie = categories.FirstOrDefault(item =>
            string.Equals(item.Libelle, categorieLibelle, StringComparison.OrdinalIgnoreCase));
        if (categorie is null)
        {
            categorie = new Categorie(0, categorieLibelle);
            await _uow.Categories.AjouterAsync(categorie, ct).ConfigureAwait(false);
            categories.Add(categorie);
        }

        var existant = await _uow.Livres
            .TrouverParIsbnAsync(isbn.Valeur!.Valeur, ct)
            .ConfigureAwait(false);
        if (existant is null)
        {
            var livre = new Livre(
                0,
                titre,
                isbn.Valeur,
                champs[2].Trim().Length == 0 ? null : champs[2].Trim(),
                annee == 0 ? null : annee,
                exemplaires,
                exemplaires,
                null,
                auteur.Id,
                categorie.Id);
            await _uow.Livres.AjouterAsync(livre, ct).ConfigureAwait(false);
            return (true, false, null);
        }

        var enCours = await _uow.Emprunts
            .CompterEnCoursParLivreAsync(existant.Id, ct)
            .ConfigureAwait(false);
        var disponibles = exemplaires - enCours;
        if (disponibles < 0)
        {
            return (false, false,
                $"Stock incohérent : {enCours} emprunt(s) en cours pour {exemplaires} exemplaire(s).");
        }

        var miseAJour = existant.MettreAjour(
            titre,
            isbn.Valeur,
            champs[2].Trim().Length == 0 ? null : champs[2].Trim(),
            annee == 0 ? null : annee,
            exemplaires,
            disponibles,
            existant.CouvertureUrl,
            auteur.Id,
            categorie.Id);
        if (!miseAJour.EstSucces)
        {
            return (false, false, miseAJour.Erreur!.Detail);
        }

        return (false, true, null);
    }

    private static string EcrireLigne(IReadOnlyList<string> champs) =>
        string.Join(';', champs.Select(Echapper));

    private static string Echapper(string valeur)
    {
        if (valeur.Contains(';') || valeur.Contains('"') || valeur.Contains('\n') || valeur.Contains('\r'))
        {
            return $"\"{valeur.Replace("\"", "\"\"")}\"";
        }

        return valeur;
    }

    private static class CsvParser
    {
        public static List<string[]> Parse(string texte)
        {
            var enregistrements = new List<string[]>();
            var champs = new List<string>();
            var champ = new StringBuilder();
            var entreGuillemets = false;
            var champOuvert = false;

            for (var index = 0; index < texte.Length; index++)
            {
                var caractere = texte[index];

                if (entreGuillemets)
                {
                    if (caractere == '"')
                    {
                        if (index + 1 < texte.Length && texte[index + 1] == '"')
                        {
                            champ.Append('"');
                            index++;
                        }
                        else
                        {
                            entreGuillemets = false;
                        }
                    }
                    else
                    {
                        champ.Append(caractere);
                    }

                    continue;
                }

                switch (caractere)
                {
                    case '"':
                        entreGuillemets = true;
                        champOuvert = true;
                        break;
                    case ';':
                        champs.Add(champ.ToString());
                        champ.Clear();
                        champOuvert = true;
                        break;
                    case '\r':
                        break;
                    case '\n':
                        champs.Add(champ.ToString());
                        champ.Clear();
                        enregistrements.Add([.. champs]);
                        champs.Clear();
                        champOuvert = false;
                        break;
                    default:
                        champ.Append(caractere);
                        champOuvert = true;
                        break;
                }
            }

            if (champOuvert || champ.Length > 0 || champs.Count > 0)
            {
                champs.Add(champ.ToString());
                enregistrements.Add([.. champs]);
            }

            return enregistrements;
        }
    }
}
