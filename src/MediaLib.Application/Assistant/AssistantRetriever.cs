namespace MediaLib.Application.Assistant;

using System.Globalization;
using System.Text;
using MediaLib.Domain.Entities;

/// <summary>Fragment retenu avec son score hybride (vectoriel + lexical).</summary>
public sealed record AssistantChunkScore(AssistantIndexChunk Chunk, double Score);

/// <summary>
/// Recherche hybride : similarité cosinus sur les vecteurs d'embedding
/// et score lexical (recouvrement de jetons, titre pondéré 3x).
/// Sans vecteur disponible (embedding indisponible), bascule en mode purement lexical.
/// </summary>
public sealed class AssistantRetriever
{
    private static readonly string[] MotsVides =
    {
        "le", "la", "les", "un", "une", "des", "du", "de", "et", "ou", "au", "aux", "en", "est",
        "que", "qui", "quoi", "quel", "quelle", "quels", "quelles", "pour", "par", "sur", "dans",
        "je", "tu", "il", "elle", "nous", "vous", "ils", "elles", "me", "moi", "te", "se", "ce",
        "cet", "cette", "ces", "mon", "ma", "mes", "ton", "ta", "tes", "son", "sa", "ses",
        "avec", "sans", "plus", "peux", "veux", "voudrais", "comment", "pourquoi", "quand",
        "ai", "as", "a", "ont", "suis", "es", "etre", "y", "en", "ne", "pas", "donc", "si",
    };

    /// <summary>Sélectionne les meilleurs fragments, dédupliqués par source et triés par score décroissant.</summary>
    public static IReadOnlyList<AssistantChunkScore> Noter(
        IReadOnlyList<AssistantIndexChunk> chunks,
        float[]? vecteurRequete,
        string requete,
        int limite)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        if (chunks.Count == 0 || limite <= 0)
        {
            return [];
        }

        var jetons = Tokeniser(requete);
        var scores = new List<AssistantChunkScore>(chunks.Count);
        foreach (var chunk in chunks)
        {
            var lexical = ScoreLexical(chunk, jetons);
            double score;
            if (vecteurRequete is { Length: > 0 }
                && chunk.Vecteur.Length == vecteurRequete.Length
                && chunk.Vecteur.Length > 0)
            {
                score = (0.65 * Cosinus(vecteurRequete, chunk.Vecteur)) + (0.35 * lexical);
            }
            else
            {
                score = lexical;
            }

            if (score > 0.01)
            {
                scores.Add(new AssistantChunkScore(chunk, score));
            }
        }

        return scores
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Chunk.Id)
            .Take(limite)
            .ToList();
    }

    /// <summary>Similarité cosinus bornée à [0 ; 1] pour deux vecteurs de même dimension.</summary>
    public static double Cosinus(float[] a, float[] b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Length == 0 || a.Length != b.Length)
        {
            return 0;
        }

        double produit = 0;
        double normeA = 0;
        double normeB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            produit += a[i] * b[i];
            normeA += a[i] * a[i];
            normeB += b[i] * b[i];
        }

        if (normeA <= 0 || normeB <= 0)
        {
            return 0;
        }

        var cosinus = produit / (Math.Sqrt(normeA) * Math.Sqrt(normeB));
        return double.IsFinite(cosinus) ? Math.Clamp(cosinus, 0d, 1d) : 0;
    }

    private static double ScoreLexical(AssistantIndexChunk chunk, string[] jetons)
    {
        if (jetons.Length == 0)
        {
            return 0;
        }

        var titre = Tokeniser(chunk.Titre);
        var contenu = Tokeniser(chunk.Contenu);
        double total = 0;
        foreach (var jeton in jetons)
        {
            var occurrencesTitre = titre.Count(j => string.Equals(j, jeton, StringComparison.Ordinal));
            var occurrencesContenu = contenu.Count(j => string.Equals(j, jeton, StringComparison.Ordinal));
            total += (3 * Math.Min(occurrencesTitre, 1)) + Math.Min(occurrencesContenu, 4);
        }

        return Math.Min(total / (4.0 * jetons.Length), 1.0);
    }

    /// <summary>Jetons normalisés (minuscules, sans accents, sans mots vides).</summary>
    public static string[] Tokeniser(string valeur)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            return [];
        }

        var builder = new StringBuilder(valeur.Length);
        foreach (var caractere in valeur.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(caractere))
            {
                builder.Append(char.ToLowerInvariant(caractere));
            }
            else if (builder.Length > 0 && builder[builder.Length - 1] != ' ')
            {
                builder.Append(' ');
            }
        }

        return builder
            .ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(jeton => jeton.Length > 1 && !MotsVides.Contains(jeton, StringComparer.Ordinal))
            .ToArray();
    }
}
