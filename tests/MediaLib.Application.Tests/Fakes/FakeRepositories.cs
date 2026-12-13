namespace MediaLib.Application.Tests.Fakes;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public List<Livre> LivreItems { get; } = [];

    public List<Auteur> AuteurItems { get; } = [];

    public List<Categorie> CategorieItems { get; } = [];

    public List<Emprunt> EmpruntItems { get; } = [];

    public List<RefreshToken> RefreshTokenItems { get; } = [];

    public List<Reservation> ReservationItems { get; } = [];

    public List<Notification> NotificationItems { get; } = [];

    public List<Amende> AmendeItems { get; } = [];

    public List<Favori> FavoriItems { get; } = [];

    public List<Avis> AvisItems { get; } = [];

    public List<Exemplaire> ExemplaireItems { get; } = [];

    public List<JournalAudit> JournalAuditItems { get; } = [];

    public int Enregistrements { get; private set; }

    public ILivreRepository Livres { get; }

    public IAuteurRepository Auteurs { get; }

    public ICategorieRepository Categories { get; }

    public IEmpruntRepository Emprunts { get; }

    public IRefreshTokenRepository RefreshTokens { get; }

    public IReservationRepository Reservations { get; }

    public INotificationRepository Notifications { get; }

    public IAmendeRepository Amendes { get; }

    public IFavoriRepository Favoris { get; }

    public IAvisRepository Avis { get; }

    public IExemplaireRepository Exemplaires { get; }

    public IJournalAuditRepository JournalAudit { get; }

    public FakeUnitOfWork()
    {
        Livres = new FakeLivreRepository(this);
        Auteurs = new FakeAuteurRepository(this);
        Categories = new FakeCategorieRepository(this);
        Emprunts = new FakeEmpruntRepository(this);
        RefreshTokens = new FakeRefreshTokenRepository(this);
        Reservations = new FakeReservationRepository(this);
        Notifications = new FakeNotificationRepository(this);
        Amendes = new FakeAmendeRepository(this);
        Favoris = new FakeFavoriRepository(this);
        Avis = new FakeAvisRepository(this);
        Exemplaires = new FakeExemplaireRepository(this);
        JournalAudit = new FakeJournalAuditRepository(this);
    }

    public Task<int> EnregistrerAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Enregistrements++;
        return Task.FromResult(1);
    }

    public void Clear()
    {
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    private sealed class FakeLivreRepository(FakeUnitOfWork owner) : ILivreRepository
    {
        public Task<Livre?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.LivreItems.SingleOrDefault(livre => livre.Id == id));

        public Task<Livre?> TrouverParIsbnAsync(string isbn, CancellationToken ct = default) =>
            Task.FromResult(owner.LivreItems.SingleOrDefault(livre => livre.Isbn.Valeur == isbn));

        public Task<List<Livre>> ListeAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.LivreItems.ToList());

        public Task<(List<Livre> Items, int Total)> RechercherAsync(
            LivreFiltre filtre,
            CancellationToken ct = default)
        {
            var auteurs = owner.AuteurItems.ToDictionary(auteur => auteur.Id);
            var requete = owner.LivreItems.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(filtre.Titre))
            {
                var titre = filtre.Titre!.Trim();
                requete = requete.Where(livre => livre.Titre.Contains(titre, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(filtre.Auteur))
            {
                var auteur = filtre.Auteur!.Trim();
                requete = requete.Where(livre => auteurs.TryGetValue(livre.AuteurId, out var trouve)
                    && trouve.NomComplet.Contains(auteur, StringComparison.OrdinalIgnoreCase));
            }

            if (filtre.CategorieId is { } categorieId)
            {
                requete = requete.Where(livre => livre.CategorieId == categorieId);
            }

            var tri = (filtre.Tri ?? "titre").Trim().ToLowerInvariant();
            var descendant = string.Equals(filtre.Sens?.Trim(), "desc", StringComparison.OrdinalIgnoreCase);
            var livres = ((tri, descendant) switch
            {
                ("auteur", true) => requete.OrderByDescending(
                    livre => auteurs.GetValueOrDefault(livre.AuteurId)?.NomComplet ?? string.Empty),
                ("auteur", false) => requete.OrderBy(
                    livre => auteurs.GetValueOrDefault(livre.AuteurId)?.NomComplet ?? string.Empty),
                ("annee", true) => requete.OrderByDescending(livre => livre.AnneePublication),
                ("annee", false) => requete.OrderBy(livre => livre.AnneePublication),
                ("disponibilites", true) => requete.OrderByDescending(livre => livre.NombreDisponibles),
                ("disponibilites", false) => requete.OrderBy(livre => livre.NombreDisponibles),
                (_, true) => requete.OrderByDescending(livre => livre.Titre),
                _ => requete.OrderBy(livre => livre.Titre),
            }).ThenBy(livre => livre.Id).ToList();

            var total = livres.Count;
            var items = livres
                .Skip((filtre.Page - 1) * filtre.Taille)
                .Take(filtre.Taille)
                .ToList();
            return Task.FromResult((items, total));
        }

        public Task AjouterAsync(Livre livre, CancellationToken ct = default)
        {
            owner.LivreItems.Add(livre);
            return Task.CompletedTask;
        }

        public void Supprimer(Livre livre) => owner.LivreItems.Remove(livre);

        public Task<int> CompterAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.LivreItems.Count);
    }

    private sealed class FakeAuteurRepository(FakeUnitOfWork owner) : IAuteurRepository
    {
        public Task<Auteur?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.AuteurItems.SingleOrDefault(auteur => auteur.Id == id));

        public Task<bool> ExisteAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.AuteurItems.Any(auteur => auteur.Id == id));

        public Task<List<Auteur>> ListeAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.AuteurItems.ToList());

        public Task<int> CompterLivresAsync(int auteurId, CancellationToken ct = default) =>
            Task.FromResult(owner.LivreItems.Count(livre => livre.AuteurId == auteurId));

        public Task AjouterAsync(Auteur auteur, CancellationToken ct = default)
        {
            owner.AuteurItems.Add(auteur);
            return Task.CompletedTask;
        }

        public void Supprimer(Auteur auteur) => owner.AuteurItems.Remove(auteur);
    }

    private sealed class FakeCategorieRepository(FakeUnitOfWork owner) : ICategorieRepository
    {
        public Task<Categorie?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.CategorieItems.SingleOrDefault(categorie => categorie.Id == id));

        public Task<bool> ExisteAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.CategorieItems.Any(categorie => categorie.Id == id));

        public Task<List<Categorie>> ListeAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.CategorieItems.ToList());

        public Task<int> CompterLivresAsync(int categorieId, CancellationToken ct = default) =>
            Task.FromResult(owner.LivreItems.Count(livre => livre.CategorieId == categorieId));

        public Task AjouterAsync(Categorie categorie, CancellationToken ct = default)
        {
            owner.CategorieItems.Add(categorie);
            return Task.CompletedTask;
        }

        public void Supprimer(Categorie categorie) => owner.CategorieItems.Remove(categorie);
    }

    private sealed class FakeEmpruntRepository(FakeUnitOfWork owner) : IEmpruntRepository
    {
        public Task<Emprunt?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.SingleOrDefault(emprunt => emprunt.Id == id));

        public Task<List<Emprunt>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems
                .Where(emprunt => emprunt.UtilisateurId == utilisateurId)
                .ToList());

        public Task<bool> AEmprunteAsync(string utilisateurId, int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.Any(emprunt =>
                emprunt.UtilisateurId == utilisateurId && emprunt.LivreId == livreId));

        public Task<int> CompterEnCoursParUtilisateurAsync(string utilisateurId, CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.Count(emprunt =>
                emprunt.UtilisateurId == utilisateurId && emprunt.DateRetourEffective is null));

        public Task<int> CompterParLivreAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.Count(emprunt => emprunt.LivreId == livreId));

        public Task<int> CompterEnCoursParLivreAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.Count(emprunt =>
                emprunt.LivreId == livreId && emprunt.DateRetourEffective is null));

        public Task<List<Emprunt>> EnRetardAsync(DateTimeOffset maintenant, CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.Where(emprunt => emprunt.EnRetard(maintenant)).ToList());

        public Task<List<Emprunt>> ListeAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.ToList());

        public Task<(List<Emprunt> Items, int Total)> RechercherAsync(
            int page,
            int taille,
            bool enRetard,
            DateTimeOffset maintenant,
            CancellationToken ct = default)
        {
            var requete = owner.EmpruntItems
                .Where(emprunt => !enRetard || emprunt.EnRetard(maintenant))
                .OrderBy(emprunt => emprunt.DateRetourPrevue)
                .ToList();
            var total = requete.Count;
            var items = requete
                .Skip((page - 1) * taille)
                .Take(taille)
                .ToList();
            return Task.FromResult((items, total));
        }

        public Task<int> CompterEnCoursAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.Count(emprunt => emprunt.DateRetourEffective is null));

        public Task<int> CompterEnRetardAsync(DateTimeOffset maintenant, CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.Count(emprunt => emprunt.EnRetard(maintenant)));

        public Task<int> CompterAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.EmpruntItems.Count);

        public Task AjouterAsync(Emprunt emprunt, CancellationToken ct = default)
        {
            owner.EmpruntItems.Add(emprunt);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeRefreshTokenRepository(FakeUnitOfWork owner) : IRefreshTokenRepository
    {
        public Task<RefreshToken?> TrouverParEmpreinteAsync(string empreinte, CancellationToken ct = default) =>
            Task.FromResult(owner.RefreshTokenItems.SingleOrDefault(jeton => jeton.TokenHash == empreinte));

        public Task AjouterAsync(RefreshToken jeton, CancellationToken ct = default)
        {
            owner.RefreshTokenItems.Add(jeton);
            return Task.CompletedTask;
        }

        public void Supprimer(RefreshToken jeton) => owner.RefreshTokenItems.Remove(jeton);

        public Task<List<RefreshToken>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default) =>
            Task.FromResult(owner.RefreshTokenItems
                .Where(jeton => jeton.UtilisateurId == utilisateurId)
                .ToList());
    }

    private sealed class FakeReservationRepository(FakeUnitOfWork owner) : IReservationRepository
    {
        public Task<Reservation?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems.SingleOrDefault(reservation => reservation.Id == id));

        public Task<List<Reservation>> ParUtilisateurAsync(
            string utilisateurId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems
                .Where(reservation => reservation.UtilisateurId == utilisateurId)
                .ToList());

        public Task<List<Reservation>> ParLivreAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems
                .Where(reservation => reservation.LivreId == livreId)
                .OrderBy(reservation => reservation.DateCreation)
                .ToList());

        public Task<List<Reservation>> ListeAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems.ToList());

        public Task<bool> ExisteActiveAsync(
            string utilisateurId,
            int livreId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems.Any(reservation =>
                reservation.UtilisateurId == utilisateurId
                && reservation.LivreId == livreId
                && reservation.EstActive));

        public Task<int> CompterActivesParUtilisateurAsync(
            string utilisateurId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems.Count(reservation =>
                reservation.UtilisateurId == utilisateurId && reservation.EstActive));

        public Task<int> CompterActivesParLivreAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems.Count(reservation =>
                reservation.LivreId == livreId && reservation.EstActive));

        public Task<int> CompterEnAttenteAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems.Count(reservation =>
                reservation.Statut == StatutReservation.EnAttente));

        public Task<Reservation?> PremierEnAttenteAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.ReservationItems
                .Where(reservation =>
                    reservation.LivreId == livreId
                    && reservation.Statut == StatutReservation.EnAttente)
                .OrderBy(reservation => reservation.DateCreation)
                .FirstOrDefault());

        public Task AjouterAsync(Reservation reservation, CancellationToken ct = default)
        {
            owner.ReservationItems.Add(reservation);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNotificationRepository(FakeUnitOfWork owner) : INotificationRepository
    {
        public Task<Notification?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.NotificationItems.SingleOrDefault(notification => notification.Id == id));

        public Task<List<Notification>> ParUtilisateurAsync(
            string utilisateurId,
            bool nonLuesSeulement,
            int limite,
            CancellationToken ct = default)
        {
            var requete = owner.NotificationItems
                .Where(notification => notification.UtilisateurId == utilisateurId);
            if (nonLuesSeulement)
            {
                requete = requete.Where(notification => !notification.EstLue);
            }

            return Task.FromResult(requete
                .OrderByDescending(notification => notification.DateCreation)
                .Take(limite)
                .ToList());
        }

        public Task<int> CompterNonLuesAsync(string utilisateurId, CancellationToken ct = default) =>
            Task.FromResult(owner.NotificationItems.Count(notification =>
                notification.UtilisateurId == utilisateurId && !notification.EstLue));

        public Task<int> CompterAsync(string utilisateurId, CancellationToken ct = default) =>
            Task.FromResult(owner.NotificationItems.Count(notification =>
                notification.UtilisateurId == utilisateurId));

        public Task AjouterAsync(Notification notification, CancellationToken ct = default)
        {
            owner.NotificationItems.Add(notification);
            return Task.CompletedTask;
        }

        public Task AjouterRangeAsync(
            IReadOnlyCollection<Notification> notifications,
            CancellationToken ct = default)
        {
            owner.NotificationItems.AddRange(notifications);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAmendeRepository(FakeUnitOfWork owner) : IAmendeRepository
    {
        public Task<Amende?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.AmendeItems.SingleOrDefault(amende => amende.Id == id));

        public Task<List<Amende>> ParUtilisateurAsync(
            string utilisateurId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.AmendeItems
                .Where(amende => amende.UtilisateurId == utilisateurId)
                .ToList());

        public Task<List<Amende>> ListeAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.AmendeItems.ToList());

        public Task<int> CompterImpayeesAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.AmendeItems.Count(amende => amende.Statut == StatutAmende.Impayee));

        public Task<int> SommeImpayeeCentimesAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.AmendeItems
                .Where(amende => amende.Statut == StatutAmende.Impayee)
                .Sum(amende => amende.MontantCentimes));

        public Task AjouterAsync(Amende amende, CancellationToken ct = default)
        {
            owner.AmendeItems.Add(amende);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeFavoriRepository(FakeUnitOfWork owner) : IFavoriRepository
    {
        public Task<Favori?> TrouverAsync(
            string utilisateurId,
            int livreId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.FavoriItems.SingleOrDefault(favori =>
                favori.UtilisateurId == utilisateurId && favori.LivreId == livreId));

        public Task<bool> ExisteAsync(
            string utilisateurId,
            int livreId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.FavoriItems.Any(favori =>
                favori.UtilisateurId == utilisateurId && favori.LivreId == livreId));

        public Task<List<Favori>> ParUtilisateurAsync(
            string utilisateurId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.FavoriItems
                .Where(favori => favori.UtilisateurId == utilisateurId)
                .ToList());

        public Task<List<Favori>> ListerTousAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.FavoriItems.ToList());

        public Task<int> CompterParUtilisateurAsync(
            string utilisateurId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.FavoriItems.Count(favori => favori.UtilisateurId == utilisateurId));

        public Task AjouterAsync(Favori favori, CancellationToken ct = default)
        {
            owner.FavoriItems.Add(favori);
            return Task.CompletedTask;
        }

        public void Supprimer(Favori favori) => owner.FavoriItems.Remove(favori);
    }

    private sealed class FakeAvisRepository(FakeUnitOfWork owner) : IAvisRepository
    {
        public Task<Avis?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.AvisItems.SingleOrDefault(avis => avis.Id == id));

        public Task<List<Avis>> ParLivreApprouvesAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.AvisItems
                .Where(avis => avis.LivreId == livreId && avis.Statut == StatutAvis.Approuve)
                .ToList());

        public Task<List<Avis>> ParUtilisateurAsync(
            string utilisateurId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.AvisItems
                .Where(avis => avis.UtilisateurId == utilisateurId)
                .ToList());

        public Task<bool> ExisteAsync(
            string utilisateurId,
            int livreId,
            CancellationToken ct = default) =>
            Task.FromResult(owner.AvisItems.Any(avis =>
                avis.UtilisateurId == utilisateurId && avis.LivreId == livreId));

        public Task<(List<Avis> Items, int Total)> RechercherAsync(
            string? statut,
            int page,
            int taille,
            CancellationToken ct = default)
        {
            IEnumerable<Avis> requete = owner.AvisItems;
            if (statut is not null && Enum.TryParse<StatutAvis>(statut, ignoreCase: true, out var statutParse))
            {
                requete = requete.Where(avis => avis.Statut == statutParse);
            }

            var liste = requete
                .OrderBy(avis => avis.Statut)
                .ThenByDescending(avis => avis.DateCreation)
                .ToList();
            var total = liste.Count;
            var items = liste.Skip((page - 1) * taille).Take(taille).ToList();
            return Task.FromResult((items, total));
        }

        public Task<int> CompterEnAttenteAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.AvisItems.Count(avis => avis.Statut == StatutAvis.EnAttente));

        public Task<(double? Moyenne, int Nombre)> MoyenneParLivreAsync(
            int livreId,
            CancellationToken ct = default)
        {
            var approuves = owner.AvisItems
                .Where(avis => avis.LivreId == livreId && avis.Statut == StatutAvis.Approuve)
                .ToList();
            return Task.FromResult(approuves.Count == 0
                ? ((double?)null, 0)
                : (Math.Round(approuves.Average(avis => (double)avis.Note), 1), approuves.Count));
        }

        public Task<IReadOnlyDictionary<int, (double Moyenne, int Nombre)>> MoyennesParLivresAsync(
            IReadOnlyCollection<int> livreIds,
            CancellationToken ct = default)
        {
            var dictionnaire = owner.AvisItems
                .Where(avis => avis.Statut == StatutAvis.Approuve && livreIds.Contains(avis.LivreId))
                .GroupBy(avis => avis.LivreId)
                .ToDictionary(
                    groupe => groupe.Key,
                    groupe => (Math.Round(groupe.Average(avis => (double)avis.Note), 1), groupe.Count()));
            return Task.FromResult<IReadOnlyDictionary<int, (double Moyenne, int Nombre)>>(dictionnaire);
        }

        public Task AjouterAsync(Avis avis, CancellationToken ct = default)
        {
            owner.AvisItems.Add(avis);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeExemplaireRepository(FakeUnitOfWork owner) : IExemplaireRepository
    {
        public Task<Exemplaire?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(owner.ExemplaireItems.SingleOrDefault(exemplaire => exemplaire.Id == id));

        public Task<Exemplaire?> TrouverParCodeBarresAsync(
            string codeBarres,
            CancellationToken ct = default) =>
            Task.FromResult(owner.ExemplaireItems.SingleOrDefault(exemplaire =>
                exemplaire.CodeBarres == codeBarres));

        public Task<List<Exemplaire>> ParLivreAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.ExemplaireItems
                .Where(exemplaire => exemplaire.LivreId == livreId)
                .ToList());

        public Task<Exemplaire?> PremierDisponibleAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.ExemplaireItems
                .Where(exemplaire =>
                    exemplaire.LivreId == livreId && exemplaire.Etat == EtatExemplaire.Disponible)
                .OrderBy(exemplaire => exemplaire.CodeBarres)
                .FirstOrDefault());

        public Task<int> CompterParLivreAsync(int livreId, CancellationToken ct = default) =>
            Task.FromResult(owner.ExemplaireItems.Count(exemplaire => exemplaire.LivreId == livreId));

        public Task<int> CompterDisponiblesAsync(CancellationToken ct = default) =>
            Task.FromResult(owner.ExemplaireItems.Count(exemplaire =>
                exemplaire.Etat == EtatExemplaire.Disponible));

        public Task AjouterAsync(Exemplaire exemplaire, CancellationToken ct = default)
        {
            owner.ExemplaireItems.Add(exemplaire);
            return Task.CompletedTask;
        }

        public void Supprimer(Exemplaire exemplaire) => owner.ExemplaireItems.Remove(exemplaire);
    }

    private sealed class FakeJournalAuditRepository(FakeUnitOfWork owner) : IJournalAuditRepository
    {
        public Task AjouterAsync(JournalAudit entree, CancellationToken ct = default)
        {
            owner.JournalAuditItems.Add(entree);
            return Task.CompletedTask;
        }

        public Task<(List<JournalAudit> Items, int Total)> RechercherAsync(
            JournalAuditFiltre filtre,
            CancellationToken ct = default)
        {
            IEnumerable<JournalAudit> requete = owner.JournalAuditItems;
            if (!string.IsNullOrWhiteSpace(filtre.Action))
            {
                var action = filtre.Action!.Trim();
                requete = requete.Where(entree => entree.Action.Contains(action));
            }

            if (!string.IsNullOrWhiteSpace(filtre.UtilisateurId))
            {
                var utilisateurId = filtre.UtilisateurId!.Trim();
                requete = requete.Where(entree => entree.UtilisateurId == utilisateurId);
            }

            if (filtre.Du is { } du)
            {
                requete = requete.Where(entree => entree.Date >= du);
            }

            if (filtre.Au is { } au)
            {
                requete = requete.Where(entree => entree.Date <= au);
            }

            var liste = requete
                .OrderByDescending(entree => entree.Date)
                .ThenByDescending(entree => entree.Id)
                .ToList();
            var total = liste.Count;
            var items = liste.Skip((filtre.Page - 1) * filtre.Taille).Take(filtre.Taille).ToList();
            return Task.FromResult((items, total));
        }
    }
}
