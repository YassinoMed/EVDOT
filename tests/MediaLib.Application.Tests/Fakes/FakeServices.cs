namespace MediaLib.Application.Tests.Fakes;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;

internal sealed class FakeClock(DateTimeOffset maintenant) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = maintenant;
}

internal sealed class FakeTransactionManager : ITransactionManager
{
    public int BeginCount { get; private set; }

    public int BeginSerializableCount { get; private set; }

    public int CommitCount { get; private set; }

    public int RollbackCount { get; private set; }

    public Task<ITransactionScope> BeginTransactionAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        BeginCount++;
        return Task.FromResult<ITransactionScope>(new FakeTransactionScope(this));
    }

    public Task<ITransactionScope> BeginSerializableTransactionAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        BeginSerializableCount++;
        return Task.FromResult<ITransactionScope>(new FakeTransactionScope(this));
    }

    internal void RecordCommit() => CommitCount++;

    internal void RecordRollback() => RollbackCount++;

    private sealed class FakeTransactionScope(FakeTransactionManager owner) : ITransactionScope
    {
        private bool _terminee;

        public async Task CommitAsync(CancellationToken ct = default)
        {
            if (_terminee)
            {
                return;
            }

            owner.RecordCommit();
            _terminee = true;
            await Task.CompletedTask.ConfigureAwait(false);
        }

        public async Task RollbackAsync(CancellationToken ct = default)
        {
            if (_terminee)
            {
                return;
            }

            owner.RecordRollback();
            _terminee = true;
            await Task.CompletedTask.ConfigureAwait(false);
        }

        public ValueTask DisposeAsync()
        {
            _terminee = true;
            return ValueTask.CompletedTask;
        }
    }
}

internal sealed class FakeUtilisateurRepository : IUtilisateurRepository
{
    private readonly Dictionary<string, Utilisateur> _utilisateursParId = [];
    private readonly Dictionary<string, string> _rolesParUtilisateur = [];
    private readonly Dictionary<string, string> _motsDePasse = [];
    private readonly Dictionary<(string Fournisseur, string CleFournisseur), string> _logins = [];
    private readonly Dictionary<string, string> _secretsTotp = [];
    private readonly HashSet<string> _deuxFacteursActifs = [];

    public bool MotDePasseValide { get; set; } = true;

    public void ActiverDeuxFacteurs(string utilisateurId, string secret)
    {
        _secretsTotp[utilisateurId] = secret;
        _deuxFacteursActifs.Add(utilisateurId);
    }

    public void Ajouter(Utilisateur utilisateur, string motDePasse = "MotDePasse1")
    {
        _utilisateursParId[utilisateur.Id] = utilisateur;
        _motsDePasse[utilisateur.Id] = motDePasse;
    }

    public void DefinirRoles(string utilisateurId, params string[] roles) =>
        _rolesParUtilisateur[utilisateurId] = string.Join('|', roles);

    public Task<Utilisateur?> TrouverParEmailAsync(string email, CancellationToken ct = default) =>
        Task.FromResult(_utilisateursParId.Values
            .SingleOrDefault(utilisateur => string.Equals(
                utilisateur.Email,
                email,
                StringComparison.OrdinalIgnoreCase)));

    public Task<Utilisateur?> TrouverParIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(_utilisateursParId.GetValueOrDefault(id));

    public Task<IReadOnlyList<Utilisateur>> ListerAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Utilisateur>>(_utilisateursParId.Values.ToList());

    public Task<IReadOnlyList<string>> RolesAsync(string utilisateurId, CancellationToken ct = default)
    {
        var roles = _rolesParUtilisateur.GetValueOrDefault(utilisateurId, string.Empty)
            .Split('|', StringSplitOptions.RemoveEmptyEntries);
        return Task.FromResult<IReadOnlyList<string>>(roles);
    }

    public Task<bool> VerifierMotDePasseAsync(
        Utilisateur utilisateur,
        string motDePasse,
        CancellationToken ct = default)
    {
        var attendu = _motsDePasse.GetValueOrDefault(utilisateur.Id);
        return Task.FromResult(MotDePasseValide
            && string.Equals(attendu, motDePasse, StringComparison.Ordinal));
    }

    public Task CreerAsync(Utilisateur utilisateur, string motDePasse, CancellationToken ct = default)
    {
        Ajouter(utilisateur, motDePasse);
        return Task.CompletedTask;
    }

    public Task RemplacerRolesAsync(
        string utilisateurId,
        IReadOnlyCollection<string> roles,
        CancellationToken ct = default)
    {
        DefinirRoles(utilisateurId, [.. roles]);
        return Task.CompletedTask;
    }

    public Task DefinirActivationAsync(string utilisateurId, bool actif, CancellationToken ct = default)
    {
        if (_utilisateursParId.TryGetValue(utilisateurId, out var utilisateur))
        {
            if (actif)
            {
                utilisateur.Activer();
            }
            else
            {
                utilisateur.Desactiver();
            }
        }

        return Task.CompletedTask;
    }

    public Task MettreAJourProfilAsync(Utilisateur utilisateur, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        if (!_utilisateursParId.ContainsKey(utilisateur.Id))
        {
            throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        }

        // L'entité du domaine est mutée en place par le service avant l'appel.
        return Task.CompletedTask;
    }

    public Task ChangerMotDePasseAsync(
        string utilisateurId,
        string nouveauMotDePasse,
        CancellationToken ct = default)
    {
        if (!_motsDePasse.ContainsKey(utilisateurId))
        {
            throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        }

        _motsDePasse[utilisateurId] = nouveauMotDePasse;
        return Task.CompletedTask;
    }

    public Task<int> CompterAsync(CancellationToken ct = default) =>
        Task.FromResult(_utilisateursParId.Count);

    public Task<bool> DeuxFacteursActifAsync(
        string utilisateurId,
        CancellationToken ct = default) =>
        Task.FromResult(_deuxFacteursActifs.Contains(utilisateurId));

    public Task<string?> ObtenirSecretTotpAsync(
        string utilisateurId,
        CancellationToken ct = default) =>
        Task.FromResult<string?>(_secretsTotp.GetValueOrDefault(utilisateurId));

    public Task DefinirSecretTotpAsync(
        string utilisateurId,
        string secret,
        CancellationToken ct = default)
    {
        _secretsTotp[utilisateurId] = secret;
        return Task.CompletedTask;
    }

    public Task ActiverDeuxFacteursAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        _deuxFacteursActifs.Add(utilisateurId);
        return Task.CompletedTask;
    }

    public Task DesactiverDeuxFacteursAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        _deuxFacteursActifs.Remove(utilisateurId);
        _secretsTotp.Remove(utilisateurId);
        return Task.CompletedTask;
    }

    public Task CreerSansMotDePasseAsync(Utilisateur utilisateur, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        _utilisateursParId[utilisateur.Id] = utilisateur;
        return Task.CompletedTask;
    }

    public Task AjouterLoginAsync(
        string utilisateurId,
        string fournisseur,
        string cleFournisseur,
        CancellationToken ct = default)
    {
        if (!_utilisateursParId.ContainsKey(utilisateurId))
        {
            throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        }

        _logins[(fournisseur, cleFournisseur)] = utilisateurId;
        return Task.CompletedTask;
    }

    public Task RetirerLoginAsync(
        string fournisseur,
        string cleFournisseur,
        CancellationToken ct = default)
    {
        _logins.Remove((fournisseur, cleFournisseur));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<(string Fournisseur, string CleFournisseur, string? NomAffiche)>> LoginsAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        if (!_utilisateursParId.ContainsKey(utilisateurId))
        {
            throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        }

        IReadOnlyList<(string Fournisseur, string CleFournisseur, string? NomAffiche)> logins = _logins
            .Where(item => item.Value == utilisateurId)
            .Select(item => (item.Key.Fournisseur, item.Key.CleFournisseur, (string?)item.Key.Fournisseur))
            .ToList();
        return Task.FromResult(logins);
    }

    public Task<(string? UtilisateurId, string? NomAffiche)> TrouverParLoginAsync(
        string fournisseur,
        string cleFournisseur,
        CancellationToken ct = default)
    {
        var resultat = _logins.TryGetValue((fournisseur, cleFournisseur), out var utilisateurId)
            ? (UtilisateurId: (string?)utilisateurId, NomAffiche: (string?)null)
            : (UtilisateurId: (string?)null, NomAffiche: (string?)null);
        return Task.FromResult(resultat);
    }

    public Task<bool> AUnMotDePasseAsync(string utilisateurId, CancellationToken ct = default)
    {
        if (!_utilisateursParId.ContainsKey(utilisateurId))
        {
            throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        }

        return Task.FromResult(_motsDePasse.ContainsKey(utilisateurId));
    }

    public Task SupprimerAsync(string utilisateurId, CancellationToken ct = default)
    {
        _utilisateursParId.Remove(utilisateurId);
        _rolesParUtilisateur.Remove(utilisateurId);
        _motsDePasse.Remove(utilisateurId);
        return Task.CompletedTask;
    }
}

internal sealed class FakeVerificateurMotDePasseCompromis : IVerificateurMotDePasseCompromis
{
    public bool MotDePasseCompromis { get; set; }

    public int Verifications { get; private set; }

    public Task<bool> EstCompromisAsync(string motDePasse, CancellationToken ct = default)
    {
        Verifications++;
        return Task.FromResult(MotDePasseCompromis);
    }
}

internal sealed class FakeTotpService : ITotpService
{
    public string DernierSecret { get; private set; } = "JBSWY3DPEHPK3PXP";

    public int Verifications { get; private set; }

    public string CodeValide { get; set; } = "123456";

    public string GenererSecret()
    {
        DernierSecret = $"SECRET{Guid.NewGuid():N}"[..16];
        return DernierSecret;
    }

    public string GenererUri(string secret, string email, string emetteur) =>
        $"otpauth://totp/{Uri.EscapeDataString($"{emetteur}:{email}")}?secret={secret}";

    public bool Verifier(string secret, string code, DateTimeOffset maintenant)
    {
        Verifications++;
        return string.Equals(code, CodeValide, StringComparison.Ordinal);
    }
}

internal sealed class FakeTokenService : ITokenService
{
    public int GenerationCount { get; private set; }

    public (string Token, DateTimeOffset ExpiresAt) GenererAccessToken(
        Utilisateur utilisateur,
        IReadOnlyList<string> roles)
    {
        GenerationCount++;
        return ($"access-{GenerationCount}", DateTimeOffset.UtcNow.AddMinutes(15));
    }
}

internal sealed class FakeRefreshTokenStore(FakeClock clock) : IRefreshTokenStore
{
    private readonly List<RefreshToken> _jetons = [];

    public IReadOnlyList<RefreshToken> Jetons => _jetons;

    public Task EnregistrerAsync(RefreshToken jeton, CancellationToken ct = default)
    {
        _jetons.Add(jeton);
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> TrouverParEmpreinteAsync(
        string empreinte,
        CancellationToken ct = default) =>
        Task.FromResult(_jetons.SingleOrDefault(jeton => jeton.TokenHash == empreinte));

    public Task ConsommerAsync(
        RefreshToken jetonConsomme,
        RefreshToken nouveauJeton,
        CancellationToken ct = default)
    {
        jetonConsomme.Revoquer(clock.UtcNow);
        _jetons.Add(nouveauJeton);
        return Task.CompletedTask;
    }

    public Task RevoquerFamilleAsync(Guid famille, CancellationToken ct = default)
    {
        foreach (var jeton in _jetons.Where(jeton => jeton.Famille == famille))
        {
            jeton.Revoquer(clock.UtcNow);
        }

        return Task.CompletedTask;
    }

    public Task RevoquerTousUtilisateurAsync(string utilisateurId, CancellationToken ct = default)
    {
        foreach (var jeton in _jetons.Where(jeton => jeton.UtilisateurId == utilisateurId))
        {
            jeton.Revoquer(clock.UtcNow);
        }

        return Task.CompletedTask;
    }
}
