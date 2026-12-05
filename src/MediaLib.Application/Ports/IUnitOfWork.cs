namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

/// <summary>Unité de travail abstraite autour des agrégats du domaine.</summary>
public interface IUnitOfWork : IDisposable
{
    ILivreRepository Livres { get; }
    IAuteurRepository Auteurs { get; }
    ICategorieRepository Categories { get; }
    IEmpruntRepository Emprunts { get; }
    IRefreshTokenRepository RefreshTokens { get; }
    IReservationRepository Reservations { get; }
    INotificationRepository Notifications { get; }
    IAmendeRepository Amendes { get; }
    IFavoriRepository Favoris { get; }
    IAvisRepository Avis { get; }
    IExemplaireRepository Exemplaires { get; }
    IJournalAuditRepository JournalAudit { get; }

    Task<int> EnregistrerAsync(CancellationToken ct = default);
    void Clear();
}
