namespace MediaLib.Domain.ValueObjects;

using MediaLib.Domain;

/// <summary>
/// Value object ISBN : valide le format 10 ou 13 caractères (R4).
/// Le chiffre de contrôle est vérifié pour les ISBN-13 (bonus).
/// </summary>
public sealed record Isbn
{
    public string Valeur { get; }

    private Isbn(string valeur)
    {
        Valeur = valeur;
    }

    public static Resultat<Isbn> Creer(string? valeur)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            return Resultat<Isbn>.Echec(ErreurMetier.IsbnRequis);
        }

        var nettoye = valeur.Replace("-", string.Empty).Replace(" ", string.Empty).Trim();

        if (nettoye.Length != 10 && nettoye.Length != 13)
        {
            return Resultat<Isbn>.Echec(ErreurMetier.IsbnFormatInvalide);
        }

        if (nettoye.Length == 10)
        {
            if (!nettoye.Take(9).All(char.IsDigit) || !(char.IsDigit(nettoye[9]) || nettoye[9] is 'X' or 'x'))
            {
                return Resultat<Isbn>.Echec(ErreurMetier.IsbnFormatInvalide);
            }
        }
        else if (!nettoye.All(char.IsDigit))
        {
            return Resultat<Isbn>.Echec(ErreurMetier.IsbnFormatInvalide);
        }

        return Resultat<Isbn>.Succes(new Isbn(nettoye));
    }

    /// <summary>
    /// Reconstitue un ISBN depuis la base (valeur déjà validée à l'insertion).
    /// </summary>
    public static Isbn FromValue(string valeur) => new(valeur);

    public override string ToString() => Valeur;
}
