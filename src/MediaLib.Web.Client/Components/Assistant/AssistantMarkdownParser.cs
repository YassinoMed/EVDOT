using System.Text;

namespace MediaLib.Web.Client.Components.Assistant;

/// <summary>Bloc du sous-ensemble Markdown rendu par l'assistant.</summary>
public abstract record MarkdownBloc;

/// <summary>Paragraphe composé de fragments inline.</summary>
public sealed record MarkdownParagraphe(IReadOnlyList<MarkdownInline> Inlines) : MarkdownBloc;

/// <summary>Liste à puces ou numérotée.</summary>
public sealed record MarkdownListe(bool Numerotee, IReadOnlyList<IReadOnlyList<MarkdownInline>> Elements) : MarkdownBloc;

/// <summary>
/// Fragment inline : texte brut éventuellement stylé, ou marqueur de citation.
/// Aucun HTML n'est conservé.
/// </summary>
public sealed record MarkdownInline(
    string Texte,
    bool Gras = false,
    bool Italique = false,
    bool Code = false,
    string? Citation = null,
    bool CitationConnue = false);

/// <summary>
/// Parseur volontairement minimal : paragraphes, sauts de ligne, gras, italique,
/// code inline, listes et marqueurs de citation. Aucune regex complexe, aucune
/// interprétation HTML, aucune génération de lien.
/// </summary>
public static class AssistantMarkdownParser
{
    public const int LongueurMax = 6000;

    public static IReadOnlyList<MarkdownBloc> Analyser(
        string? contenu,
        IReadOnlyCollection<string>? citationsConnues = null)
    {
        var texte = Normaliser(contenu);
        if (texte.Length == 0)
        {
            return [];
        }

        var connues = ConstruireConnues(citationsConnues);

        var blocs = new List<MarkdownBloc>();
        var paragraphe = new List<string>();
        var elements = new List<IReadOnlyList<MarkdownInline>>();
        bool? listeNumerotee = null;

        void ViderParagraphe()
        {
            if (paragraphe.Count == 0)
            {
                return;
            }

            blocs.Add(new MarkdownParagraphe(ParserInline(string.Join('\n', paragraphe), connues)));
            paragraphe.Clear();
        }

        void ViderListe()
        {
            if (listeNumerotee is null)
            {
                return;
            }

            blocs.Add(new MarkdownListe(listeNumerotee.Value, [.. elements]));
            elements.Clear();
            listeNumerotee = null;
        }

        foreach (var ligne in texte.Split('\n'))
        {
            var courante = ligne.TrimEnd();
            if (string.IsNullOrWhiteSpace(courante))
            {
                ViderParagraphe();
                ViderListe();
                continue;
            }

            if (DetecterElementDeListe(courante, out var numerotee, out var contenuLigne))
            {
                ViderParagraphe();
                if (listeNumerotee != numerotee)
                {
                    ViderListe();
                    listeNumerotee = numerotee;
                }

                elements.Add(ParserInline(contenuLigne, connues));
                continue;
            }

            if (listeNumerotee is not null)
            {
                ViderListe();
            }

            paragraphe.Add(courante);
        }

        ViderParagraphe();
        ViderListe();
        return blocs;
    }

    /// <summary>Liste les marqueurs de citation présents dans un texte, sans doublon.</summary>
    public static IReadOnlyList<string> ExtraireMarqueurs(string? contenu)
    {
        var texte = Normaliser(contenu);
        var marqueurs = new List<string>();
        var vus = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 0; index < texte.Length; index++)
        {
            if (texte[index] == '['
                && EssayerLireMarqueur(texte, index, out var marqueur, out var fin)
                && vus.Add(marqueur))
            {
                marqueurs.Add(marqueur);
                index = fin - 1;
            }
        }

        return marqueurs;
    }

    private static HashSet<string> ConstruireConnues(IReadOnlyCollection<string>? citationsConnues)
    {
        var connues = new HashSet<string>(StringComparer.Ordinal);
        if (citationsConnues is null)
        {
            return connues;
        }

        foreach (var identifiant in citationsConnues)
        {
            var nettoye = identifiant?.Trim();
            if (string.IsNullOrEmpty(nettoye))
            {
                continue;
            }

            connues.Add(nettoye);
            if (nettoye[0] == '[' && nettoye[^1] == ']')
            {
                connues.Add(nettoye[1..^1]);
            }
            else
            {
                connues.Add($"[{nettoye}]");
            }
        }

        return connues;
    }

    private static string Normaliser(string? contenu)
    {
        if (string.IsNullOrWhiteSpace(contenu))
        {
            return string.Empty;
        }

        var texte = contenu.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim();
        return texte.Length <= LongueurMax ? texte : texte[..LongueurMax];
    }

    private static bool DetecterElementDeListe(string ligne, out bool numerotee, out string contenu)
    {
        numerotee = false;
        contenu = string.Empty;

        if (ligne.Length >= 2
            && (ligne[0] == '-' || ligne[0] == '*' || ligne[0] == '+')
            && ligne[1] == ' ')
        {
            contenu = ligne[2..].Trim();
            return contenu.Length > 0;
        }

        var chiffres = 0;
        while (chiffres < ligne.Length && chiffres < 3 && char.IsAsciiDigit(ligne[chiffres]))
        {
            chiffres++;
        }

        if (chiffres == 0 || chiffres + 1 >= ligne.Length)
        {
            return false;
        }

        if (ligne[chiffres] is not ('.' or ')') || ligne[chiffres + 1] != ' ')
        {
            return false;
        }

        contenu = ligne[(chiffres + 2)..].Trim();
        if (contenu.Length == 0)
        {
            return false;
        }

        numerotee = true;
        return true;
    }

    private static List<MarkdownInline> ParserInline(string texte, HashSet<string> citationsConnues)
    {
        var resultat = new List<MarkdownInline>();
        var tampon = new StringBuilder();

        void ViderTampon()
        {
            if (tampon.Length == 0)
            {
                return;
            }

            resultat.Add(new MarkdownInline(tampon.ToString()));
            tampon.Clear();
        }

        var index = 0;
        while (index < texte.Length)
        {
            var caractere = texte[index];

            if (caractere == '`')
            {
                var fin = texte.IndexOf('`', index + 1);
                if (fin > index + 1)
                {
                    ViderTampon();
                    resultat.Add(new MarkdownInline(texte[(index + 1)..fin], Code: true));
                    index = fin + 1;
                    continue;
                }
            }

            if (caractere == '*' && index + 1 < texte.Length && texte[index + 1] == '*')
            {
                var fin = texte.IndexOf("**", index + 2, StringComparison.Ordinal);
                if (fin > index + 2)
                {
                    ViderTampon();
                    resultat.Add(new MarkdownInline(texte[(index + 2)..fin], Gras: true));
                    index = fin + 2;
                    continue;
                }
            }

            if (caractere == '*')
            {
                var fin = texte.IndexOf('*', index + 1);
                if (fin > index + 1)
                {
                    ViderTampon();
                    resultat.Add(new MarkdownInline(texte[(index + 1)..fin], Italique: true));
                    index = fin + 1;
                    continue;
                }
            }

            if (caractere == '['
                && EssayerLireMarqueur(texte, index, out var marqueur, out var finMarqueur))
            {
                ViderTampon();
                resultat.Add(new MarkdownInline(
                    marqueur,
                    Citation: marqueur,
                    CitationConnue: citationsConnues.Contains(marqueur)));
                index = finMarqueur;
                continue;
            }

            tampon.Append(caractere);
            index++;
        }

        ViderTampon();
        return resultat;
    }

    private static bool EssayerLireMarqueur(
        string texte,
        int debut,
        out string marqueur,
        out int fin)
    {
        marqueur = string.Empty;
        fin = debut;

        if (debut + 2 >= texte.Length
            || texte[debut] != '['
            || texte[debut + 1] is not ('S' or 'P' or 'A'))
        {
            return false;
        }

        var index = debut + 2;
        while (index < texte.Length && char.IsAsciiDigit(texte[index]))
        {
            index++;
        }

        if (index == debut + 2 || index >= texte.Length || texte[index] != ']')
        {
            return false;
        }

        marqueur = texte[debut..(index + 1)];
        fin = index + 1;
        return true;
    }
}
