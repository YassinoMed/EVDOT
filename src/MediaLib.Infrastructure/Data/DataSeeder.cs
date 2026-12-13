namespace MediaLib.Infrastructure.Data;

using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

public static class DataSeeder
{
    private static readonly (string Nom, string Prenom)[] Auteurs =
    [
        ("Hugo", "Victor"),
        ("Austen", "Jane"),
        ("Camus", "Albert"),
        ("Orwell", "George"),
        ("Asimov", "Isaac"),
        ("Christie", "Agatha"),
        ("Rowling", "J.K."),
        ("Proust", "Marcel"),
        ("Beauvoir", "Simone de"),
        ("Dard", "Frédéric"),
    ];

    private static readonly string[] Categories =
    [
        "Roman",
        "Science-fiction",
        "Histoire",
        "Sciences",
        "Jeunesse",
    ];

    private static readonly string[] Titres =
    [
        "Le Petit Prince",
        "1984",
        "L'Étranger",
        "À la recherche du temps perdu",
        "Les Misérables",
        "Orgueil et Préjugés",
        "Fondation",
        "Le crime de l'Orient-Express",
        "Harry Potter à l'école des sorciers",
        "Le deuxième sexe",
        "San Antonio",
        "Les particules élémentaires",
        "Une histoire mondiale",
        "Cosmos",
        "Le petit Nicolas",
        "Madame Bovary",
        "L'Écume des jours",
        "Dune",
        "Le vieux qui lisait des romans d'amour",
        "Nos années sauvages",
        "Le nom du vent",
        "Aveugles",
        "Sapiens",
        "La horde du contrevent",
        "L'Île du docteur Moreau",
        "Charlotte",
        "Vingt mille lieues sous les mers",
        "Le grand Meaulnes",
        "Stupeur et tremblements",
        "Les racines du ciel",
    ];

    public static async Task SeedAsync(
        AppDbContext db,
        UserManager<AppUser> users,
        RoleManager<IdentityRole> roles,
        IConfiguration configuration,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(roles);
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (var role in new[] { "Bibliothecaire", "Admin", "Membre" })
        {
            if (!await roles.RoleExistsAsync(role).ConfigureAwait(false))
            {
                var resultat = await roles
                    .CreateAsync(new IdentityRole(role))
                    .ConfigureAwait(false);
                if (!resultat.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
                }
            }
        }

        await EnsureAuteursAsync(db, ct).ConfigureAwait(false);
        await EnsureCategoriesAsync(db, ct).ConfigureAwait(false);
        await EnsureLivresAsync(db, ct).ConfigureAwait(false);

        if (!configuration.GetValue<bool?>("Seed:Comptes:Enabled") ?? false)
        {
            return;
        }

        var motDePasse = configuration["Seed:Comptes:MotDePasse"]
            ?? configuration["Seed:MotDePasse"];
        if (string.IsNullOrWhiteSpace(motDePasse))
        {
            throw new InvalidOperationException(
                "Seed:Comptes:MotDePasse est requise lorsque Seed:Comptes:Enabled=true.");
        }

        await EnsureCompteAsync(users, "membre@medialib.local", "Membre", "Test", "Membre", motDePasse)
            .ConfigureAwait(false);
        await EnsureCompteAsync(
                users,
                "biblio@medialib.local",
                "Bibliothecaire",
                "Biblio",
                "Test",
                motDePasse)
            .ConfigureAwait(false);
        await EnsureCompteAsync(users, "admin@medialib.local", "Admin", "Admin", "Test", motDePasse)
            .ConfigureAwait(false);

        // Charge de démonstration additive et idempotente (livres déjà seedés ;
        // ajoute membres, emprunts, retards, amendes, réservations, favoris, avis, notifications).
        if (configuration.GetValue<bool>("Seed:Demo:Enabled"))
        {
            await ChargerDemoAsync(db, users, motDePasse, ct).ConfigureAwait(false);
        }
    }

    private static readonly (string Email, string Prenom)[] MembresDemo =
    [
        ("membre1.demo@medialib.local", "Camille"),
        ("membre2.demo@medialib.local", "Malik"),
        ("membre3.demo@medialib.local", "Inès"),
    ];

    /// <summary>
    /// Charge de démonstration : réutilise le catalogue seedé (aucun livre dupliqué),
    /// crée 3 membres de démo avec un historique réaliste — emprunt en cours, emprunt
    /// en retard, emprunt rendu avec amende non payée, réservation active sur un livre
    /// épuisé, favoris, avis approuvés et notifications. Idempotent : ne s'exécute que
    /// si les membres de démo n'ont encore aucun emprunt.
    /// </summary>
    private static async Task ChargerDemoAsync(
        AppDbContext db,
        UserManager<AppUser> users,
        string motDePasse,
        CancellationToken ct)
    {
        foreach (var (email, prenom) in MembresDemo)
        {
            await EnsureCompteAsync(users, email, "Membre", prenom, "Demo", motDePasse)
                .ConfigureAwait(false);
        }

        var idsDemo = MembresDemo.Select(membre => membre.Email).ToList();
        var utilisateurs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var email in idsDemo)
        {
            var utilisateur = await users.FindByEmailAsync(email).ConfigureAwait(false);
            if (utilisateur?.Email is { } emailNormalise)
            {
                utilisateurs[emailNormalise] = utilisateur.Id;
            }
        }

        if (utilisateurs.Count < MembresDemo.Length)
        {
            return;
        }

        var dejaCharge = await db.Emprunts
            .AnyAsync(emprunt => utilisateurs.Values.Contains(emprunt.UtilisateurId), ct)
            .ConfigureAwait(false);
        if (dejaCharge)
        {
            return;
        }

        var maintenant = DateTimeOffset.UtcNow;
        var livres = await db.Livres
            .OrderBy(livre => livre.NombreExemplaires)
            .ThenBy(livre => livre.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        if (livres.Count < 4)
        {
            return;
        }

        // 1. Emprunt en cours (membre1) sur un livre à exemplaire unique → le rend épuisé.
        var livreEmpruntEnCours = livres[0];
        var empruntEnCours = Emprunt.Creer(
            livreEmpruntEnCours.Id, utilisateurs[idsDemo[0]], maintenant.AddDays(-5)).Valeur!;
        if (livreEmpruntEnCours.Emprunter().EstSucces)
        {
            db.Emprunts.Add(empruntEnCours);
        }

        // 2. Emprunt en retard (membre2) : échéance dépassée de 9 jours, non rendu.
        var livreEnRetard = livres[1];
        var empruntEnRetard = Emprunt.Creer(
            livreEnRetard.Id, utilisateurs[idsDemo[1]], maintenant.AddDays(-30)).Valeur!;
        if (livreEnRetard.Emprunter().EstSucces)
        {
            db.Emprunts.Add(empruntEnRetard);
            db.Notifications.Add(new Notification(
                0,
                utilisateurs[idsDemo[1]],
                TypeNotification.EmpruntEnRetard,
                "Emprunt en retard",
                $"« {livreEnRetard.Titre} » devait être rendu le {empruntEnRetard.DateRetourPrevue:dd/MM/yyyy}.",
                $"/livres/{livreEnRetard.Id}",
                maintenant));
        }

        // 3. Emprunt rendu en retard (membre3) : amende de 4 jours, non payée.
        var livreRendu = livres[2];
        var empruntRendu = Emprunt.Creer(
            livreRendu.Id, utilisateurs[idsDemo[2]], maintenant.AddDays(-25)).Valeur!;
        if (livreRendu.Emprunter().EstSucces)
        {
            empruntRendu.Retourner(maintenant.AddDays(-1));
            db.Emprunts.Add(empruntRendu);
            var amende = Amende.CreerPourRetard(
                empruntRendu.Id,
                utilisateurs[idsDemo[2]],
                empruntRendu.DateRetourPrevue,
                empruntRendu.DateRetourEffective!.Value,
                maintenant);
            if (amende.EstSucces)
            {
                db.Amendes.Add(amende.Valeur!);
                db.Notifications.Add(new Notification(
                    0,
                    utilisateurs[idsDemo[2]],
                    TypeNotification.Amende,
                    "Amende de retard",
                    $"Une amende de {amende.Valeur!.Montant:0.00} € est due pour « {livreRendu.Titre} ».",
                    "/amendes",
                    maintenant));
            }
        }

        // 4. Réservation active (membre2) sur le livre épuisé par l'emprunt en cours.
        if (livreEmpruntEnCours.NombreDisponibles == 0)
        {
            db.Reservations.Add(new Reservation(
                0, livreEmpruntEnCours.Id, utilisateurs[idsDemo[1]], maintenant));
        }

        // 5. Favoris (membre1 et membre2 sur d'autres livres).
        db.Favoris.Add(new Favori(0, utilisateurs[idsDemo[0]], livres[3].Id, maintenant));
        db.Favoris.Add(new Favori(0, utilisateurs[idsDemo[1]], livres[4].Id, maintenant));

        // 6. Avis approuvés (modération déjà effectuée).
        db.Avis.Add(new Avis(
            0, livres[3].Id, utilisateurs[idsDemo[0]], 5,
            "Un excellent choix, lecture passionnante du début à la fin.",
            maintenant.AddDays(-2), StatutAvis.Approuve, maintenant.AddDays(-1), "admin@medialib.local"));
        db.Avis.Add(new Avis(
            0, livres[4].Id, utilisateurs[idsDemo[2]], 4,
            "Très bon ouvrage, quelques longueurs au milieu.",
            maintenant.AddDays(-3), StatutAvis.Approuve, maintenant.AddDays(-2), "admin@medialib.local"));

        // 7. Notification de bienvenue pour les trois membres.
        foreach (var (email, prenom) in MembresDemo)
        {
            db.Notifications.Add(new Notification(
                0,
                utilisateurs[email],
                TypeNotification.Systeme,
                "Bienvenue à la médiathèque",
                $"Bonjour {prenom} ! Explorez le catalogue et embauchez vos premiers livres.",
                "/catalogue",
                maintenant.AddDays(-10)));
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private static async Task EnsureAuteursAsync(AppDbContext db, CancellationToken ct)
    {
        var existants = await db.Auteurs
            .AsNoTracking()
            .Select(auteur => new { auteur.Nom, auteur.Prenom })
            .ToListAsync(ct)
            .ConfigureAwait(false);
        var nomsExistants = existants
            .Select(auteur => (auteur.Nom, auteur.Prenom))
            .ToHashSet();

        foreach (var (nom, prenom) in Auteurs)
        {
            if (!nomsExistants.Contains((nom, prenom)))
            {
                db.Auteurs.Add(new Auteur(0, nom, prenom, null));
            }
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private static async Task EnsureCategoriesAsync(AppDbContext db, CancellationToken ct)
    {
        var existantes = await db.Categories
            .AsNoTracking()
            .Select(categorie => categorie.Libelle)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        var libellesExistants = existantes.ToHashSet(StringComparer.Ordinal);

        foreach (var libelle in Categories)
        {
            if (!libellesExistants.Contains(libelle))
            {
                db.Categories.Add(new Categorie(0, libelle));
            }
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private static async Task EnsureLivresAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.Livres.AnyAsync(ct).ConfigureAwait(false))
        {
            return;
        }

        var auteurs = await db.Auteurs
            .AsNoTracking()
            .OrderBy(auteur => auteur.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        var categories = await db.Categories
            .AsNoTracking()
            .OrderBy(categorie => categorie.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        if (auteurs.Count < 10 || categories.Count < 5)
        {
            throw new InvalidOperationException(
                "Les auteurs et catégories doivent être initialisés avant les livres.");
        }

        var random = new Random(42);
        for (var index = 0; index < Titres.Length; index++)
        {
            var exemplaires = random.Next(1, 6);
            db.Livres.Add(new Livre(
                0,
                Titres[index],
                Isbn.FromValue(GenererIsbn13(index + 1)),
                $"Résumé déterministe du livre {index + 1}.",
                1950 + (index % 50),
                exemplaires,
                exemplaires,
                null,
                auteurs[index % auteurs.Count].Id,
                categories[index % categories.Count].Id));
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private static async Task EnsureCompteAsync(
        UserManager<AppUser> users,
        string email,
        string role,
        string nom,
        string prenom,
        string motDePasse)
    {
        var utilisateur = await users.FindByEmailAsync(email).ConfigureAwait(false);
        if (utilisateur is null)
        {
            utilisateur = new AppUser
            {
                UserName = email,
                Email = email,
                Nom = nom,
                Prenom = prenom,
                DateInscription = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                Actif = true,
                EmailConfirmed = true,
                LockoutEnabled = true,
            };

            var creation = await users.CreateAsync(utilisateur, motDePasse).ConfigureAwait(false);
            if (!creation.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", creation.Errors.Select(erreur => erreur.Description)));
            }
        }
        else
        {
            utilisateur.Actif = true;
            utilisateur.LockoutEnabled = true;
            var activation = await users.UpdateAsync(utilisateur).ConfigureAwait(false);
            if (!activation.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", activation.Errors.Select(erreur => erreur.Description)));
            }
        }

        var roles = await users.GetRolesAsync(utilisateur).ConfigureAwait(false);
        if (!roles.Contains(role, StringComparer.Ordinal))
        {
            var ajout = await users.AddToRoleAsync(utilisateur, role).ConfigureAwait(false);
            if (!ajout.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", ajout.Errors.Select(erreur => erreur.Description)));
            }
        }
    }

    private static string GenererIsbn13(int sequence)
    {
        var corps = $"978207{sequence:D6}";
        var somme = 0;
        for (var index = 0; index < 12; index++)
        {
            somme += (corps[index] - '0') * (index % 2 == 0 ? 1 : 3);
        }

        var chiffreControle = (10 - (somme % 10)) % 10;
        return corps + chiffreControle;
    }
}
