namespace MediaLib.Web.Client.Api;

public interface IReservationsApi
{
    Task<ReservationDto> CreerAsync(int livreId, CancellationToken cancellationToken = default);

    Task<List<ReservationDto>> MesReservationsAsync(CancellationToken cancellationToken = default);

    Task AnnulerAsync(int reservationId, CancellationToken cancellationToken = default);

    Task<List<ReservationAdminDto>> ListerAsync(bool activesSeulement = false, CancellationToken cancellationToken = default);
}

public sealed class ReservationsApi(IBffTransport transport) : BffApiClient(transport), IReservationsApi
{
    public async Task<ReservationDto> CreerAsync(
        int livreId,
        CancellationToken cancellationToken = default)
    {
        var demande = new ReservationCreer { LivreId = livreId };
        return await SendJsonAsync<ReservationDto, ReservationCreer>(
            HttpMethod.Post,
            "/api/reservations",
            demande,
            cancellationToken);
    }

    public Task<List<ReservationDto>> MesReservationsAsync(
        CancellationToken cancellationToken = default) =>
        GetAsync<List<ReservationDto>>("/api/reservations/moi", cancellationToken);

    public Task AnnulerAsync(int reservationId, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"/api/reservations/{reservationId}", cancellationToken);

    public Task<List<ReservationAdminDto>> ListerAsync(
        bool activesSeulement = false,
        CancellationToken cancellationToken = default) =>
        GetAsync<List<ReservationAdminDto>>(
            activesSeulement ? "/api/reservations?actives=true" : "/api/reservations",
            cancellationToken);
}

public interface INotificationsApi
{
    Task<List<NotificationDto>> MesNotificationsAsync(
        bool nonLuesSeulement = false,
        int limite = 50,
        CancellationToken cancellationToken = default);

    Task<NotificationCompteDto> CompterAsync(CancellationToken cancellationToken = default);

    Task MarquerLueAsync(int id, CancellationToken cancellationToken = default);

    Task MarquerToutesLuesAsync(CancellationToken cancellationToken = default);
}

public sealed class NotificationsApi(IBffTransport transport) : BffApiClient(transport), INotificationsApi
{
    public Task<List<NotificationDto>> MesNotificationsAsync(
        bool nonLuesSeulement = false,
        int limite = 50,
        CancellationToken cancellationToken = default)
    {
        var suffixe = nonLuesSeulement ? $"&nonLues=true&limite={limite}" : $"&limite={limite}";
        return GetAsync<List<NotificationDto>>($"/api/notifications?nonLues=false{suffixe}", cancellationToken);
    }

    public Task<NotificationCompteDto> CompterAsync(CancellationToken cancellationToken = default) =>
        GetAsync<NotificationCompteDto>("/api/notifications/compte", cancellationToken);

    public Task MarquerLueAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"/api/notifications/{id}/lire", cancellationToken);

    public Task MarquerToutesLuesAsync(CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "/api/notifications/lire-tout", cancellationToken);
}

public interface IAmendesApi
{
    Task<List<AmendeDto>> MesAmendesAsync(CancellationToken cancellationToken = default);

    Task<List<AmendeDto>> ListerAsync(CancellationToken cancellationToken = default);

    Task PayerAsync(int id, CancellationToken cancellationToken = default);

    Task AnnulerAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class AmendesApi(IBffTransport transport) : BffApiClient(transport), IAmendesApi
{
    public Task<List<AmendeDto>> MesAmendesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<AmendeDto>>("/api/amendes/moi", cancellationToken);

    public Task<List<AmendeDto>> ListerAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<AmendeDto>>("/api/amendes", cancellationToken);

    public Task PayerAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"/api/amendes/{id}/payer", cancellationToken);

    public Task AnnulerAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"/api/amendes/{id}/annuler", cancellationToken);
}

public interface IFavorisApi
{
    Task<List<FavoriDto>> MesFavorisAsync(CancellationToken cancellationToken = default);

    Task AjouterAsync(int livreId, CancellationToken cancellationToken = default);

    Task SupprimerAsync(int livreId, CancellationToken cancellationToken = default);
}

public sealed class FavorisApi(IBffTransport transport) : BffApiClient(transport), IFavorisApi
{
    public Task<List<FavoriDto>> MesFavorisAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<FavoriDto>>("/api/favoris", cancellationToken);

    public Task AjouterAsync(int livreId, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, $"/api/favoris/{livreId}", cancellationToken);

    public Task SupprimerAsync(int livreId, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"/api/favoris/{livreId}", cancellationToken);
}

public interface IAvisApi
{
    Task<List<AvisDto>> ParLivreAsync(int livreId, CancellationToken cancellationToken = default);

    Task PublierAsync(int livreId, int note, string? commentaire, CancellationToken cancellationToken = default);

    Task<PagedResult<AvisDto>> RechercherAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken cancellationToken = default);

    Task ApprouverAsync(int id, CancellationToken cancellationToken = default);

    Task RefuserAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class AvisApi(IBffTransport transport) : BffApiClient(transport), IAvisApi
{
    public Task<List<AvisDto>> ParLivreAsync(int livreId, CancellationToken cancellationToken = default) =>
        GetAsync<List<AvisDto>>($"/api/livres/{livreId}/avis", cancellationToken);

    public async Task PublierAsync(
        int livreId,
        int note,
        string? commentaire,
        CancellationToken cancellationToken = default)
    {
        var demande = new AvisCreer { Note = note, Commentaire = commentaire };
        await SendJsonAsync(
            HttpMethod.Post,
            $"/api/livres/{livreId}/avis",
            demande,
            cancellationToken);
    }

    public async Task<PagedResult<AvisDto>> RechercherAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken cancellationToken = default)
    {
        var statutPartie = string.IsNullOrWhiteSpace(statut) ? string.Empty : $"&statut={statut}";
        return await GetAsync<PagedResult<AvisDto>>(
            $"/api/avis?page={page}&taille={taille}{statutPartie}",
            cancellationToken);
    }

    public Task ApprouverAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"/api/avis/{id}/approuver", cancellationToken);

    public Task RefuserAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"/api/avis/{id}/refuser", cancellationToken);
}

public interface IExemplairesApi
{
    Task<List<ExemplaireDto>> ParLivreAsync(int livreId, CancellationToken cancellationToken = default);

    Task CreerAsync(int livreId, string codeBarres, string? emplacement, CancellationToken cancellationToken = default);

    Task ModifierAsync(int livreId, int id, string? etat, string? emplacement, CancellationToken cancellationToken = default);

    Task SupprimerAsync(int livreId, int id, CancellationToken cancellationToken = default);
}

public sealed class ExemplairesApi(IBffTransport transport) : BffApiClient(transport), IExemplairesApi
{
    public Task<List<ExemplaireDto>> ParLivreAsync(
        int livreId,
        CancellationToken cancellationToken = default) =>
        GetAsync<List<ExemplaireDto>>($"/api/livres/{livreId}/exemplaires", cancellationToken);

    public async Task CreerAsync(
        int livreId,
        string codeBarres,
        string? emplacement,
        CancellationToken cancellationToken = default)
    {
        var demande = new ExemplaireCreer { CodeBarres = codeBarres, Emplacement = emplacement };
        await SendJsonAsync(
            HttpMethod.Post,
            $"/api/livres/{livreId}/exemplaires",
            demande,
            cancellationToken);
    }

    public async Task ModifierAsync(
        int livreId,
        int id,
        string? etat,
        string? emplacement,
        CancellationToken cancellationToken = default)
    {
        var demande = new ExemplaireModifier { Etat = etat, Emplacement = emplacement };
        await SendJsonAsync(
            HttpMethod.Put,
            $"/api/livres/{livreId}/exemplaires/{id}",
            demande,
            cancellationToken);
    }

    public Task SupprimerAsync(int livreId, int id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"/api/livres/{livreId}/exemplaires/{id}", cancellationToken);
}

public interface IStatistiquesApi
{
    Task<StatistiquesMembreDto> MesStatistiquesAsync(CancellationToken cancellationToken = default);

    Task<TableauBordDto> TableauBordAsync(CancellationToken cancellationToken = default);
}

public sealed class StatistiquesApi(IBffTransport transport) : BffApiClient(transport), IStatistiquesApi
{
    public Task<StatistiquesMembreDto> MesStatistiquesAsync(
        CancellationToken cancellationToken = default) =>
        GetAsync<StatistiquesMembreDto>("/api/statistiques/moi", cancellationToken);

    public Task<TableauBordDto> TableauBordAsync(CancellationToken cancellationToken = default) =>
        GetAsync<TableauBordDto>("/api/statistiques/tableau-de-bord", cancellationToken);
}

public interface ICompteApi
{
    Task<ProfilDto> ObtenirMoiAsync(CancellationToken cancellationToken = default);

    Task<ProfilDto> ModifierProfilAsync(ProfilMajRequest demande, CancellationToken cancellationToken = default);

    Task<DeuxFacteursEtatDto> EtatDeuxFacteursAsync(CancellationToken cancellationToken = default);

    Task<DeuxFacteursSetupDto> InitierDeuxFacteursAsync(CancellationToken cancellationToken = default);

    Task ActiverDeuxFacteursAsync(string code, CancellationToken cancellationToken = default);

    Task DesactiverDeuxFacteursAsync(string motDePasse, string code, CancellationToken cancellationToken = default);

    Task ChangerMotDePasseAsync(string motDePasseActuel, string nouveauMotDePasse, CancellationToken cancellationToken = default);
}

public sealed class CompteApi(IBffTransport transport) : BffApiClient(transport), ICompteApi
{
    // /api/auth/moi (et non /bff/user) : chemin /api valide dans les deux modes de rendu
    // (proxy BFF côté navigateur, appel direct à l'API avec le jeton de session côté serveur).
    public Task<ProfilDto> ObtenirMoiAsync(
        CancellationToken cancellationToken = default) =>
        GetAsync<ProfilDto>("/api/auth/moi", cancellationToken);

    public Task<ProfilDto> ModifierProfilAsync(
        ProfilMajRequest demande,
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<ProfilDto, ProfilMajRequest>(
            HttpMethod.Put,
            "/api/compte/profil",
            demande,
            cancellationToken);

    public Task<DeuxFacteursEtatDto> EtatDeuxFacteursAsync(
        CancellationToken cancellationToken = default) =>
        GetAsync<DeuxFacteursEtatDto>("/api/compte/securite/2fa", cancellationToken);

    public Task<DeuxFacteursSetupDto> InitierDeuxFacteursAsync(
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<DeuxFacteursSetupDto, object>(
            HttpMethod.Post,
            "/api/compte/securite/2fa/initier",
            new { },
            cancellationToken);

    public async Task ActiverDeuxFacteursAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var demande = new DeuxFacteursActiverRequest { Code = code };
        await SendJsonAsync(
            HttpMethod.Post,
            "/api/compte/securite/2fa/activer",
            demande,
            cancellationToken);
    }

    public async Task DesactiverDeuxFacteursAsync(
        string motDePasse,
        string code,
        CancellationToken cancellationToken = default)
    {
        var demande = new DeuxFacteursDesactiverRequest { MotDePasse = motDePasse, Code = code };
        await SendJsonAsync(
            HttpMethod.Post,
            "/api/compte/securite/2fa/desactiver",
            demande,
            cancellationToken);
    }

    public async Task ChangerMotDePasseAsync(
        string motDePasseActuel,
        string nouveauMotDePasse,
        CancellationToken cancellationToken = default)
    {
        var demande = new MotDePasseChangerRequest
        {
            MotDePasseActuel = motDePasseActuel,
            NouveauMotDePasse = nouveauMotDePasse,
        };
        await SendJsonAsync(
            HttpMethod.Post,
            "/api/compte/securite/mot-de-passe",
            demande,
            cancellationToken);
    }
}

public interface IJournalAuditApi
{
    Task<PagedResult<JournalAuditDto>> RechercherAsync(
        string? action,
        string? utilisateurId,
        int page,
        int taille,
        CancellationToken cancellationToken = default);
}

public sealed class JournalAuditApi(IBffTransport transport) : BffApiClient(transport), IJournalAuditApi
{
    public async Task<PagedResult<JournalAuditDto>> RechercherAsync(
        string? action,
        string? utilisateurId,
        int page,
        int taille,
        CancellationToken cancellationToken = default)
    {
        var actionPartie = string.IsNullOrWhiteSpace(action) ? string.Empty : $"&action={Uri.EscapeDataString(action)}";
        var utilisateurPartie = string.IsNullOrWhiteSpace(utilisateurId)
            ? string.Empty
            : $"&utilisateurId={Uri.EscapeDataString(utilisateurId)}";
        return await GetAsync<PagedResult<JournalAuditDto>>(
            $"/api/journal-audit?page={page}&taille={taille}{actionPartie}{utilisateurPartie}",
            cancellationToken);
    }
}

public interface IMaintenanceApi
{
    Task<SauvegardeDto> CreerSauvegardeAsync(CancellationToken cancellationToken = default);

    Task<List<SauvegardeDto>> ListerSauvegardesAsync(CancellationToken cancellationToken = default);
}

public sealed class MaintenanceApi(IBffTransport transport) : BffApiClient(transport), IMaintenanceApi
{
    public Task<SauvegardeDto> CreerSauvegardeAsync(CancellationToken cancellationToken = default) =>
        SendJsonAsync<SauvegardeDto, object>(
            HttpMethod.Post,
            "/api/admin/maintenance/sauvegarde",
            new { },
            cancellationToken);

    public Task<List<SauvegardeDto>> ListerSauvegardesAsync(
        CancellationToken cancellationToken = default) =>
        GetAsync<List<SauvegardeDto>>("/api/admin/maintenance/sauvegardes", cancellationToken);
}
