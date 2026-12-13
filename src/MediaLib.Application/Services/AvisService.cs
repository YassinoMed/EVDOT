namespace MediaLib.Application.Services;

using MediaLib.Application.Observabilite;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class AvisService : IAvisService
{
    private readonly IUnitOfWork _uow;
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IClock _clock;

    public AvisService(IUnitOfWork uow, IUtilisateurRepository utilisateurs, IClock clock)
    {
        _uow = uow;
        _utilisateurs = utilisateurs;
        _clock = clock;
    }

    public async Task<Resultat<AvisDto>> PublierAsync(
        int livreId,
        string utilisateurId,
        AvisCreer dto,
        CancellationToken ct = default)
    {
        if (await _uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false) is null)
        {
            return Resultat<AvisDto>.Echec(ErreurMetier.LivreIntrouvable);
        }

        if (!await _uow.Emprunts
                .AEmprunteAsync(utilisateurId, livreId, ct)
                .ConfigureAwait(false))
        {
            return Resultat<AvisDto>.Echec(ErreursMetier.AvisNonEligible);
        }

        if (await _uow.Avis.ExisteAsync(utilisateurId, livreId, ct).ConfigureAwait(false))
        {
            return Resultat<AvisDto>.Echec(ErreursMetier.AvisDejaExiste);
        }

        var creation = Avis.Creer(livreId, utilisateurId, dto.Note, dto.Commentaire, _clock.UtcNow);
        if (!creation.EstSucces)
        {
            return Resultat<AvisDto>.Echec(creation.Erreur!);
        }

        var avis = creation.Valeur!;
        await _uow.Avis.AjouterAsync(avis, ct).ConfigureAwait(false);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        MetriquesMetier.AvisPublie();
        return Resultat<AvisDto>.Succes(await MapperAsync(avis, ct).ConfigureAwait(false));
    }

    public async Task<List<AvisDto>> ParLivreAsync(int livreId, CancellationToken ct = default)
    {
        var avis = await _uow.Avis.ParLivreApprouvesAsync(livreId, ct).ConfigureAwait(false);
        return await MapperTousAsync(avis, ct).ConfigureAwait(false);
    }

    public async Task<(List<AvisDto> Items, int Total)> RechercherAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken ct = default)
    {
        if (page < 1 || taille is < 1 or > 100)
        {
            return ([], 0);
        }

        if (statut is not null
            && !Enum.TryParse<StatutAvis>(statut, ignoreCase: true, out _))
        {
            return ([], 0);
        }

        var (items, total) = await _uow.Avis
            .RechercherAsync(statut, page, taille, ct)
            .ConfigureAwait(false);
        var dtoListe = await MapperTousAsync(items, ct).ConfigureAwait(false);
        return (dtoListe, total);
    }

    public async Task<Resultat<bool>> ApprouverAsync(
        int id,
        string moderateurId,
        CancellationToken ct = default)
    {
        var avis = await _uow.Avis.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (avis is null)
        {
            return Resultat<bool>.Echec(ErreursMetier.AvisIntrouvable);
        }

        var moderation = avis.Approuver(moderateurId, _clock.UtcNow);
        if (!moderation.EstSucces)
        {
            return Resultat<bool>.Echec(moderation.Erreur!);
        }

        await NotifierAuteurAsync(avis, approuve: true, ct).ConfigureAwait(false);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        MetriquesMetier.AvisModere("approuve");
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> RefuserAsync(
        int id,
        string moderateurId,
        CancellationToken ct = default)
    {
        var avis = await _uow.Avis.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (avis is null)
        {
            return Resultat<bool>.Echec(ErreursMetier.AvisIntrouvable);
        }

        var moderation = avis.Refuser(moderateurId, _clock.UtcNow);
        if (!moderation.EstSucces)
        {
            return Resultat<bool>.Echec(moderation.Erreur!);
        }

        await NotifierAuteurAsync(avis, approuve: false, ct).ConfigureAwait(false);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        MetriquesMetier.AvisModere("refuse");
        return Resultat<bool>.Succes(true);
    }

    private async Task NotifierAuteurAsync(Avis avis, bool approuve, CancellationToken ct)
    {
        var livre = await _uow.Livres.TrouverParIdAsync(avis.LivreId, ct).ConfigureAwait(false);
        var titre = livre?.Titre ?? "votre livre";

        await _uow.Notifications.AjouterAsync(
            Notification.Creer(
                avis.UtilisateurId,
                TypeNotification.AvisModere,
                approuve ? "Avis publié" : "Avis refusé",
                approuve
                    ? $"Votre avis sur « {titre} » a été approuvé et publié."
                    : $"Votre avis sur « {titre} » n'a pas été retenu après modération.",
                $"/livres/{avis.LivreId}",
                _clock.UtcNow),
            ct).ConfigureAwait(false);
    }

    private async Task<List<AvisDto>> MapperTousAsync(IEnumerable<Avis> avis, CancellationToken ct)
    {
        var liste = avis.ToList();
        if (liste.Count == 0)
        {
            return [];
        }

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);

        var resultat = new List<AvisDto>(liste.Count);
        foreach (var item in liste.OrderByDescending(avis => avis.DateCreation))
        {
            resultat.Add(await MapperAsync(
                item,
                livreParId.GetValueOrDefault(item.LivreId)?.Titre,
                ct).ConfigureAwait(false));
        }

        return resultat;
    }

    private async Task<AvisDto> MapperAsync(Avis avis, CancellationToken ct) =>
        await MapperAsync(avis, titreLivre: null, ct).ConfigureAwait(false);

    private async Task<AvisDto> MapperAsync(Avis avis, string? titreLivre, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs
            .TrouverParIdAsync(avis.UtilisateurId, ct)
            .ConfigureAwait(false);
        return new AvisDto(
            avis.Id,
            avis.LivreId,
            titreLivre ?? string.Empty,
            avis.UtilisateurId,
            utilisateur?.NomComplet ?? string.Empty,
            avis.Note,
            avis.Commentaire,
            avis.Statut.ToString(),
            avis.DateCreation,
            avis.DateModeration);
    }
}
