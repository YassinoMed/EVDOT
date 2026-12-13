namespace MediaLib.Application.Tests.Fakes;

using MediaLib.Domain.Entities;

/// <summary>Fabriques d'entités partagées par les tests CRUD.</summary>
internal static class DonneesEssai
{
    public static DateTimeOffset Maintenant { get; } = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    public static Auteur Auteur(int id = 1, string nom = "Herbert", string prenom = "Frank") =>
        new(id, nom, prenom, null);

    public static Categorie Categorie(int id = 1, string libelle = "Science-fiction") =>
        new(id, libelle);

    public static Livre Livre(
        int id = 1,
        string titre = "Dune",
        string isbn = "9780000000001",
        int nombreExemplaires = 3,
        int nombreDisponibles = 3,
        int auteurId = 1,
        int categorieId = 1) =>
        new(
            id,
            titre,
            MediaLib.Domain.ValueObjects.Isbn.FromValue(isbn),
            null,
            1965,
            nombreExemplaires,
            nombreDisponibles,
            null,
            auteurId,
            categorieId);

    public static Utilisateur Utilisateur(string id = "membre-1", bool actif = true) =>
        new(
            id,
            $"{id}@exemple.test",
            "Membre",
            "Essai",
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            actif);
}
