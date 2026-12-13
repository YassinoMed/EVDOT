namespace MediaLib.Application.Services;

using MediaLib.Application.Exceptions;
using MediaLib.Application.Observabilite;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class EmpruntService : IEmpruntService
{
    private readonly IUnitOfWork _uow;
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly ITransactionManager _transactions;
    private readonly IClock _clock;

    public EmpruntService(
        IUnitOfWork uow,
        IUtilisateurRepository utilisateurs,
        ITransactionManager transactions,
        IClock clock)
    {
        _uow = uow;
        _utilisateurs = utilisateurs;
        _transactions = transactions;
        _clock = clock;
    }

    public async Task<Resultat<EmpruntDto>> EmprunterAsync(
        string utilisateurId,
        EmpruntCreer dto,
        CancellationToken ct = default)
    {
        for (var essai = 0; essai < 2; essai++)
        {
            // R1/R2 : l'invariant « limite d'emprunts + stock » dépend d'un comptage concurrent.
            await using var transaction = await _transactions
                .BeginSerializableTransactionAsync(ct)
                .ConfigureAwait(false);
            try
            {
                var utilisateur = await _utilisateurs.TrouverParIdAsync(utilisateurId, ct).ConfigureAwait(false);
                if (utilisateur is null)
                {
                    return Resultat<EmpruntDto>.Echec(ErreurMetier.UtilisateurIntrouvable);
                }

                if (!utilisateur.Actif || utilisateur.EstVerrouille(_clock.UtcNow))
                {
                    // Message générique : ne jamais révéler l'état réel du compte.
                    return Resultat<EmpruntDto>.Echec(ErreurMetier.IdentifiantsInvalides);
                }

                var enCours = await _uow.Emprunts
                    .CompterEnCoursParUtilisateurAsync(utilisateurId, ct)
                    .ConfigureAwait(false);
                if (enCours >= 5)
                {
                    return Resultat<EmpruntDto>.Echec(ErreurMetier.LimiteEmpruntsAtteinte);
                }

                var livre = await _uow.Livres.TrouverParIdAsync(dto.LivreId, ct).ConfigureAwait(false);
                if (livre is null)
                {
                    return Resultat<EmpruntDto>.Echec(ErreurMetier.LivreIntrouvable);
                }

                var emprunt = new Emprunt(0, livre.Id, utilisateur.Id, _clock.UtcNow);
                var disponible = livre.Emprunter();
                if (!disponible.EstSucces)
                {
                    return Resultat<EmpruntDto>.Echec(disponible.Erreur!);
                }

                await AffecterExemplaireAsync(emprunt, livre.Id, ct).ConfigureAwait(false);
                await HonorerReservationAsync(emprunt, ct).ConfigureAwait(false);

                await _uow.Emprunts.AjouterAsync(emprunt, ct).ConfigureAwait(false);
                await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
                await transaction.CommitAsync(ct).ConfigureAwait(false);

                var detail = await MapperEmpruntMembreAsync(emprunt.Id, ct).ConfigureAwait(false);
                if (detail is not null)
                {
                    MetriquesMetier.EmpruntCree();
                }

                return detail is null
                    ? Resultat<EmpruntDto>.Echec(new ErreurMetier(
                        "emprunt-echec", "Échec d'emprunt", "Impossible de finaliser l'emprunt.", 500))
                    : Resultat<EmpruntDto>.Succes(detail);
            }
            catch (ConcurrencyException)
            {
                await transaction.RollbackAsync(ct).ConfigureAwait(false);
                _uow.Clear();

                if (essai == 1)
                {
                    return Resultat<EmpruntDto>.Echec(ErreurMetier.ConflitConcurrence);
                }
            }
            catch
            {
                await transaction.RollbackAsync(ct).ConfigureAwait(false);
                throw;
            }
        }

        return Resultat<EmpruntDto>.Echec(ErreurMetier.ConflitConcurrence);
    }

    public async Task<Resultat<bool>> RetournerAsync(
        int empruntId,
        string utilisateurId,
        bool peutGererCatalogue,
        CancellationToken ct = default)
    {
        await using var transaction = await _transactions.BeginTransactionAsync(ct).ConfigureAwait(false);
        try
        {
            var emprunt = await _uow.Emprunts.TrouverParIdAsync(empruntId, ct).ConfigureAwait(false);
            if (emprunt is null || (emprunt.UtilisateurId != utilisateurId && !peutGererCatalogue))
            {
                return Resultat<bool>.Echec(ErreurMetier.EmpruntIntrouvable);
            }

            var enRetard = emprunt.EnRetard(_clock.UtcNow);

            var rendu = emprunt.Retourner(_clock.UtcNow);
            if (!rendu.EstSucces)
            {
                return Resultat<bool>.Echec(rendu.Erreur!);
            }

            var livre = await _uow.Livres.TrouverParIdAsync(emprunt.LivreId, ct).ConfigureAwait(false);
            if (livre is null)
            {
                return Resultat<bool>.Echec(ErreurMetier.LivreIntrouvable);
            }

            var disponible = livre.RetournerExemplaire();
            if (!disponible.EstSucces)
            {
                return Resultat<bool>.Echec(disponible.Erreur!);
            }

            await RestituerExemplaireAsync(emprunt, ct).ConfigureAwait(false);
            await CreerAmendeSiRetardAsync(emprunt, enRetard, ct).ConfigureAwait(false);
            await NotifierReservationsEnAttenteAsync(livre, ct).ConfigureAwait(false);

            await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
            MetriquesMetier.EmpruntRetourne();
            return Resultat<bool>.Succes(true);
        }
        catch (ConcurrencyException)
        {
            await transaction.RollbackAsync(ct).ConfigureAwait(false);
            return Resultat<bool>.Echec(ErreurMetier.ConflitConcurrence);
        }
        catch
        {
            await transaction.RollbackAsync(ct).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<Resultat<EmpruntDto>> ProlongerAsync(
        int empruntId,
        string utilisateurId,
        bool peutGererCatalogue,
        CancellationToken ct = default)
    {
        await using var transaction = await _transactions.BeginTransactionAsync(ct).ConfigureAwait(false);
        try
        {
            var emprunt = await _uow.Emprunts.TrouverParIdAsync(empruntId, ct).ConfigureAwait(false);
            if (emprunt is null || (emprunt.UtilisateurId != utilisateurId && !peutGererCatalogue))
            {
                return Resultat<EmpruntDto>.Echec(ErreurMetier.EmpruntIntrouvable);
            }

            var fileAttente = (await _uow.Reservations
                    .ParLivreAsync(emprunt.LivreId, ct)
                    .ConfigureAwait(false))
                .Any(reservation => reservation.Statut == StatutReservation.EnAttente);

            var prolongation = emprunt.Prolonger(_clock.UtcNow, fileAttente);
            if (!prolongation.EstSucces)
            {
                return Resultat<EmpruntDto>.Echec(prolongation.Erreur!);
            }

            await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);

            var detail = await MapperEmpruntMembreAsync(emprunt.Id, ct).ConfigureAwait(false);
            if (detail is not null)
            {
                MetriquesMetier.EmpruntProlonge();
            }

            return detail is null
                ? Resultat<EmpruntDto>.Echec(ErreurMetier.EmpruntIntrouvable)
                : Resultat<EmpruntDto>.Succes(detail);
        }
        catch (ConcurrencyException)
        {
            await transaction.RollbackAsync(ct).ConfigureAwait(false);
            return Resultat<EmpruntDto>.Echec(ErreurMetier.ConflitConcurrence);
        }
        catch
        {
            await transaction.RollbackAsync(ct).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<List<EmpruntDto>> MesEmpruntsAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var emprunts = await _uow.Emprunts.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        return await MapperEmpruntsMembreAsync(emprunts, ct).ConfigureAwait(false);
    }

    public async Task<Resultat<PagedResult<EmpruntAdminDto>>> ListerAsync(
        bool uniquementEnRetard,
        int page,
        int taille,
        CancellationToken ct = default)
    {
        if (page < 1 || taille is < 1 or > 100)
        {
            return Resultat<PagedResult<EmpruntAdminDto>>.Echec(ErreurMetier.ParametreInvalide);
        }

        var (items, total) = await _uow.Emprunts
            .RechercherAsync(page, taille, uniquementEnRetard, _clock.UtcNow, ct)
            .ConfigureAwait(false);

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);
        var auteurParId = auteurs.ToDictionary(auteur => auteur.Id);

        var resultat = new List<EmpruntAdminDto>(items.Count);
        foreach (var emprunt in items.OrderByDescending(item => item.DateEmprunt))
        {
            var utilisateur = await _utilisateurs
                .TrouverParIdAsync(emprunt.UtilisateurId, ct)
                .ConfigureAwait(false);
            var livre = livreParId.GetValueOrDefault(emprunt.LivreId);
            var auteur = auteurParId.GetValueOrDefault(livre?.AuteurId ?? 0);

            resultat.Add(new EmpruntAdminDto(
                emprunt.Id,
                emprunt.LivreId,
                livre?.Titre ?? string.Empty,
                auteur?.NomComplet ?? string.Empty,
                utilisateur?.Id ?? emprunt.UtilisateurId,
                utilisateur?.Email ?? string.Empty,
                utilisateur?.NomComplet ?? string.Empty,
                emprunt.DateEmprunt,
                emprunt.DateRetourPrevue,
                emprunt.DateRetourEffective,
                emprunt.EnRetard(_clock.UtcNow),
                emprunt.NombreProlongations));
        }

        return Resultat<PagedResult<EmpruntAdminDto>>.Succes(
            new PagedResult<EmpruntAdminDto>(resultat, page, taille, total));
    }

    private async Task AffecterExemplaireAsync(Emprunt emprunt, int livreId, CancellationToken ct)
    {
        var exemplaire = await _uow.Exemplaires.PremierDisponibleAsync(livreId, ct).ConfigureAwait(false);
        if (exemplaire is null)
        {
            return;
        }

        var affectation = exemplaire.Emprunter();
        if (!affectation.EstSucces)
        {
            return;
        }

        emprunt.AffecterExemplaire(exemplaire.Id);
    }

    private async Task HonorerReservationAsync(Emprunt emprunt, CancellationToken ct)
    {
        var reservation = (await _uow.Reservations
                .ParLivreAsync(emprunt.LivreId, ct)
                .ConfigureAwait(false))
            .FirstOrDefault(item => item.UtilisateurId == emprunt.UtilisateurId && item.EstActive);

        if (reservation is null)
        {
            return;
        }

        reservation.Honorer(_clock.UtcNow);
    }

    private async Task RestituerExemplaireAsync(Emprunt emprunt, CancellationToken ct)
    {
        if (emprunt.ExemplaireId is not { } exemplaireId)
        {
            return;
        }

        var exemplaire = await _uow.Exemplaires.TrouverParIdAsync(exemplaireId, ct).ConfigureAwait(false);
        if (exemplaire is null)
        {
            return;
        }

        exemplaire.Retourner();
    }

    private async Task CreerAmendeSiRetardAsync(Emprunt emprunt, bool enRetard, CancellationToken ct)
    {
        if (!enRetard)
        {
            return;
        }

        var amende = Amende.CreerPourRetard(
            emprunt.Id,
            emprunt.UtilisateurId,
            emprunt.DateRetourPrevue,
            emprunt.DateRetourEffective!.Value,
            _clock.UtcNow);

        if (!amende.EstSucces)
        {
            return;
        }

        await _uow.Amendes.AjouterAsync(amende.Valeur!, ct).ConfigureAwait(false);
        await _uow.Notifications.AjouterAsync(
            Notification.Creer(
                emprunt.UtilisateurId,
                TypeNotification.Amende,
                "Amende de retard",
                $"Une amende de {amende.Valeur!.Montant:0.00} € a été enregistrée pour un retour en retard.",
                "/emprunts/mes-emprunts",
                _clock.UtcNow),
            ct).ConfigureAwait(false);
    }

    private async Task NotifierReservationsEnAttenteAsync(Livre livre, CancellationToken ct)
    {
        if (livre.NombreDisponibles <= 0)
        {
            return;
        }

        var suivante = await _uow.Reservations
            .PremierEnAttenteAsync(livre.Id, ct)
            .ConfigureAwait(false);
        if (suivante is null)
        {
            return;
        }

        var maintenant = _clock.UtcNow;
        var miseADisposition = suivante.MarquerDisponible(maintenant);
        if (!miseADisposition.EstSucces)
        {
            return;
        }

        await _uow.Notifications.AjouterAsync(
            Notification.Creer(
                suivante.UtilisateurId,
                TypeNotification.ReservationDisponible,
                "Livre disponible",
                $"« {livre.Titre} » vous est réservé. Retirez-le avant le {suivante.DateExpiration:dd/MM/yyyy}.",
                "/reservations",
                maintenant),
            ct).ConfigureAwait(false);
    }

    private async Task<List<EmpruntDto>> MapperEmpruntsMembreAsync(
        IEnumerable<Emprunt> emprunts,
        CancellationToken ct)
    {
        var liste = emprunts.ToList();
        if (liste.Count == 0)
        {
            return [];
        }

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);
        var auteurParId = auteurs.ToDictionary(auteur => auteur.Id);

        return liste
            .OrderByDescending(emprunt => emprunt.DateEmprunt)
            .Select(emprunt => MapperEmpruntMembre(emprunt, livreParId, auteurParId))
            .ToList();
    }

    private async Task<EmpruntDto?> MapperEmpruntMembreAsync(int id, CancellationToken ct)
    {
        var emprunt = await _uow.Emprunts.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (emprunt is null)
        {
            return null;
        }

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        return MapperEmpruntMembre(
            emprunt,
            livres.ToDictionary(livre => livre.Id),
            auteurs.ToDictionary(auteur => auteur.Id));
    }

    private EmpruntDto MapperEmpruntMembre(
        Emprunt emprunt,
        IReadOnlyDictionary<int, Livre> livres,
        IReadOnlyDictionary<int, Auteur> auteurs)
    {
        var livre = livres.GetValueOrDefault(emprunt.LivreId);
        var auteur = livre is null ? null : auteurs.GetValueOrDefault(livre.AuteurId);

        return new EmpruntDto(
            emprunt.Id,
            emprunt.LivreId,
            livre?.Titre ?? string.Empty,
            auteur?.NomComplet ?? string.Empty,
            emprunt.DateEmprunt,
            emprunt.DateRetourPrevue,
            emprunt.DateRetourEffective,
            emprunt.EnRetard(_clock.UtcNow),
            emprunt.NombreProlongations);
    }
}
