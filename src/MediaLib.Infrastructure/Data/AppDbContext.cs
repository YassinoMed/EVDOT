namespace MediaLib.Infrastructure.Data;

using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

public sealed class AppUser : IdentityUser
{
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public DateTimeOffset DateInscription { get; set; }
    public bool Actif { get; set; } = true;
    public string? TotpSecret { get; set; }
}

public sealed class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Livre> Livres => Set<Livre>();
    public DbSet<Auteur> Auteurs => Set<Auteur>();
    public DbSet<Categorie> Categories => Set<Categorie>();
    public DbSet<Emprunt> Emprunts => Set<Emprunt>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Amende> Amendes => Set<Amende>();
    public DbSet<Favori> Favoris => Set<Favori>();
    public DbSet<Avis> Avis => Set<Avis>();
    public DbSet<Exemplaire> Exemplaires => Set<Exemplaire>();
    public DbSet<JournalAudit> JournalAudit => Set<JournalAudit>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(entity =>
        {
            entity.Property(user => user.Nom).HasMaxLength(100);
            entity.Property(user => user.Prenom).HasMaxLength(100);
            entity.Property(user => user.DateInscription).IsRequired();
            entity.Property(user => user.Actif).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(256);
            entity.Property(user => user.SecurityStamp).HasMaxLength(256);
            entity.Property(user => user.ConcurrencyStamp).HasMaxLength(256);
            entity.Property(user => user.PhoneNumber).HasMaxLength(64);
            entity.Property(user => user.NormalizedUserName).HasMaxLength(256);
            entity.Property(user => user.NormalizedEmail).HasMaxLength(256);
            entity.Property(user => user.TotpSecret).HasMaxLength(256);
            entity.HasIndex(user => user.Email).IsUnique();
        });

        builder.Entity<IdentityRole>(entity =>
        {
            entity.Property(role => role.ConcurrencyStamp).HasMaxLength(256);
        });

        builder.Entity<IdentityUserClaim<string>>(entity =>
        {
            entity.Property(claim => claim.ClaimType).HasMaxLength(256);
            entity.Property(claim => claim.ClaimValue).HasMaxLength(256);
        });

        builder.Entity<IdentityUserToken<string>>(entity =>
        {
            entity.Property(token => token.LoginProvider).HasMaxLength(256);
            entity.Property(token => token.Name).HasMaxLength(256);
            entity.Property(token => token.Value).HasMaxLength(256);
        });

        builder.Entity<IdentityUserLogin<string>>(entity =>
        {
            entity.Property(login => login.LoginProvider).HasMaxLength(256);
            entity.Property(login => login.ProviderKey).HasMaxLength(256);
            entity.Property(login => login.ProviderDisplayName).HasMaxLength(256);
        });

        builder.Entity<IdentityRoleClaim<string>>(entity =>
        {
            entity.Property(claim => claim.ClaimType).HasMaxLength(256);
            entity.Property(claim => claim.ClaimValue).HasMaxLength(256);
        });

        builder.Entity<Livre>(entity =>
        {
            entity.ToTable("Livres", table =>
                table.HasCheckConstraint(
                    "CK_Livres_Stock",
                    "\"NombreDisponibles\" >= 0 AND \"NombreDisponibles\" <= \"NombreExemplaires\""));
            entity.HasKey(livre => livre.Id);
            entity.Property(livre => livre.Id).ValueGeneratedOnAdd();
            entity.Property(livre => livre.Titre).IsRequired().HasMaxLength(200);
            entity.Property(livre => livre.Resume).HasMaxLength(1000);
            entity.Property(livre => livre.CouvertureUrl).HasMaxLength(500);
            entity.Property(livre => livre.Isbn)
                .HasConversion(new ValueConverter<Isbn, string>(
                    isbn => isbn.Valeur,
                    valeur => Isbn.FromValue(valeur)))
                .HasColumnName("Isbn")
                .IsRequired()
                .HasMaxLength(13);
            entity.Property(livre => livre.AnneePublication);
            entity.Property(livre => livre.NombreExemplaires).IsRequired();
            entity.Property(livre => livre.NombreDisponibles).IsRequired();
            entity.Property(livre => livre.AuteurId).IsRequired();
            entity.Property(livre => livre.CategorieId).IsRequired();

            if (Database.IsSqlServer())
            {
                entity.Property(livre => livre.RowVersion).IsRowVersion().IsConcurrencyToken();
            }
            else
            {
                entity.Ignore(livre => livre.RowVersion);
            }

            entity.HasIndex(livre => livre.Isbn)
                .IsUnique()
                .HasDatabaseName("UX_Livres_Isbn");
            entity.HasIndex(livre => livre.AuteurId).HasDatabaseName("IX_Livres_AuteurId");
            entity.HasIndex(livre => livre.CategorieId).HasDatabaseName("IX_Livres_CategorieId");

            entity.HasOne<Auteur>()
                .WithMany()
                .HasForeignKey(livre => livre.AuteurId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Categorie>()
                .WithMany()
                .HasForeignKey(livre => livre.CategorieId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Auteur>(entity =>
        {
            entity.ToTable("Auteurs");
            entity.HasKey(auteur => auteur.Id);
            entity.Property(auteur => auteur.Id).ValueGeneratedOnAdd();
            entity.Property(auteur => auteur.Nom).IsRequired().HasMaxLength(100);
            entity.Property(auteur => auteur.Prenom).IsRequired().HasMaxLength(100);
            entity.Property(auteur => auteur.Biographie).HasMaxLength(2000);
        });

        builder.Entity<Categorie>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(categorie => categorie.Id);
            entity.Property(categorie => categorie.Id).ValueGeneratedOnAdd();
            entity.Property(categorie => categorie.Libelle).IsRequired().HasMaxLength(100);
            entity.HasIndex(categorie => categorie.Libelle)
                .IsUnique()
                .HasDatabaseName("UX_Categories_Libelle");
        });

        builder.Entity<Emprunt>(entity =>
        {
            entity.ToTable("Emprunts");
            entity.HasKey(emprunt => emprunt.Id);
            entity.Property(emprunt => emprunt.Id).ValueGeneratedOnAdd();
            entity.Property(emprunt => emprunt.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(emprunt => emprunt.DateEmprunt).IsRequired();
            entity.Property(emprunt => emprunt.DateRetourPrevue).IsRequired();
            entity.Property(emprunt => emprunt.DateRetourEffective);

            entity.HasIndex(emprunt => new { emprunt.LivreId, emprunt.DateRetourEffective })
                .HasDatabaseName("IX_Emprunts_LivreId_Retour");
            entity.HasIndex(emprunt => emprunt.UtilisateurId)
                .HasDatabaseName("IX_Emprunts_UtilisateurId");

            entity.HasOne<Livre>()
                .WithMany()
                .HasForeignKey(emprunt => emprunt.LivreId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(emprunt => emprunt.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");
            entity.HasKey(jeton => jeton.Id);
            entity.Property(jeton => jeton.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(jeton => jeton.TokenHash).IsRequired().HasMaxLength(64);
            entity.Property(jeton => jeton.Expire).IsRequired();
            entity.Property(jeton => jeton.Revoque);
            entity.Property(jeton => jeton.Famille).IsRequired();

            entity.HasIndex(jeton => jeton.TokenHash)
                .IsUnique()
                .HasDatabaseName("UX_RefreshTokens_TokenHash");
            entity.HasIndex(jeton => new { jeton.UtilisateurId, jeton.Famille })
                .HasDatabaseName("IX_RefreshTokens_UtilisateurId_Famille");

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(jeton => jeton.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Reservation>(entity =>
        {
            entity.ToTable("Reservations");
            entity.HasKey(reservation => reservation.Id);
            entity.Property(reservation => reservation.Id).ValueGeneratedOnAdd();
            entity.Property(reservation => reservation.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(reservation => reservation.LivreId).IsRequired();
            entity.Property(reservation => reservation.DateCreation).IsRequired();
            entity.Property(reservation => reservation.Statut).IsRequired();

            entity.HasIndex(reservation => new { reservation.LivreId, reservation.Statut })
                .HasDatabaseName("IX_Reservations_LivreId_Statut");
            entity.HasIndex(reservation => new { reservation.UtilisateurId, reservation.Statut })
                .HasDatabaseName("IX_Reservations_UtilisateurId_Statut");

            entity.HasOne<Livre>()
                .WithMany()
                .HasForeignKey(reservation => reservation.LivreId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(reservation => reservation.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(notification => notification.Id);
            entity.Property(notification => notification.Id).ValueGeneratedOnAdd();
            entity.Property(notification => notification.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(notification => notification.Type).IsRequired().HasMaxLength(50);
            entity.Property(notification => notification.Titre).IsRequired().HasMaxLength(200);
            entity.Property(notification => notification.Message).IsRequired().HasMaxLength(500);
            entity.Property(notification => notification.Lien).HasMaxLength(200);
            entity.Property(notification => notification.DateCreation).IsRequired();
            entity.Property(notification => notification.DateLecture);

            entity.HasIndex(notification => new { notification.UtilisateurId, notification.DateLecture })
                .HasDatabaseName("IX_Notifications_UtilisateurId_Lecture");

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(notification => notification.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Amende>(entity =>
        {
            entity.ToTable("Amendes");
            entity.HasKey(amende => amende.Id);
            entity.Property(amende => amende.Id).ValueGeneratedOnAdd();
            entity.Property(amende => amende.EmpruntId).IsRequired();
            entity.Property(amende => amende.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(amende => amende.MontantCentimes).IsRequired();
            entity.Property(amende => amende.Motif).IsRequired().HasMaxLength(300);
            entity.Property(amende => amende.DateCreation).IsRequired();
            entity.Property(amende => amende.Statut).IsRequired().HasMaxLength(50);
            entity.Property(amende => amende.DatePaiement);

            entity.HasIndex(amende => new { amende.UtilisateurId, amende.Statut })
                .HasDatabaseName("IX_Amendes_UtilisateurId_Statut");

            entity.HasOne<Emprunt>()
                .WithMany()
                .HasForeignKey(amende => amende.EmpruntId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(amende => amende.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Favori>(entity =>
        {
            entity.ToTable("Favoris");
            entity.HasKey(favori => favori.Id);
            entity.Property(favori => favori.Id).ValueGeneratedOnAdd();
            entity.Property(favori => favori.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(favori => favori.LivreId).IsRequired();
            entity.Property(favori => favori.DateAjout).IsRequired();

            entity.HasIndex(favori => new { favori.UtilisateurId, favori.LivreId })
                .IsUnique()
                .HasDatabaseName("UX_Favoris_UtilisateurId_LivreId");

            entity.HasOne<Livre>()
                .WithMany()
                .HasForeignKey(favori => favori.LivreId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(favori => favori.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Avis>(entity =>
        {
            entity.ToTable("Avis");
            entity.HasKey(avis => avis.Id);
            entity.Property(avis => avis.Id).ValueGeneratedOnAdd();
            entity.Property(avis => avis.LivreId).IsRequired();
            entity.Property(avis => avis.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(avis => avis.Note).IsRequired();
            // 1000 = Avis.CommentaireLongueurMax (constante domaine, référencée en littéral ici).
            entity.Property(avis => avis.Commentaire).HasMaxLength(1000);
            entity.Property(avis => avis.DateCreation).IsRequired();
            entity.Property(avis => avis.Statut).IsRequired().HasMaxLength(50);
            entity.Property(avis => avis.DateModeration);
            entity.Property(avis => avis.ModerePar).HasMaxLength(450);

            entity.HasIndex(avis => new { avis.UtilisateurId, avis.LivreId })
                .IsUnique()
                .HasDatabaseName("UX_Avis_UtilisateurId_LivreId");
            entity.HasIndex(avis => new { avis.LivreId, avis.Statut })
                .HasDatabaseName("IX_Avis_LivreId_Statut");

            entity.HasOne<Livre>()
                .WithMany()
                .HasForeignKey(avis => avis.LivreId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(avis => avis.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Exemplaire>(entity =>
        {
            entity.ToTable("Exemplaires");
            entity.HasKey(exemplaire => exemplaire.Id);
            entity.Property(exemplaire => exemplaire.Id).ValueGeneratedOnAdd();
            entity.Property(exemplaire => exemplaire.LivreId).IsRequired();
            entity.Property(exemplaire => exemplaire.CodeBarres).IsRequired().HasMaxLength(64);
            entity.Property(exemplaire => exemplaire.Etat).IsRequired().HasMaxLength(50);
            entity.Property(exemplaire => exemplaire.Emplacement).HasMaxLength(200);
            entity.Property(exemplaire => exemplaire.DateAcquisition).IsRequired();

            entity.HasIndex(exemplaire => exemplaire.CodeBarres)
                .IsUnique()
                .HasDatabaseName("UX_Exemplaires_CodeBarres");
            entity.HasIndex(exemplaire => new { exemplaire.LivreId, exemplaire.Etat })
                .HasDatabaseName("IX_Exemplaires_LivreId_Etat");

            entity.HasOne<Livre>()
                .WithMany()
                .HasForeignKey(exemplaire => exemplaire.LivreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<JournalAudit>(entity =>
        {
            entity.ToTable("JournalAudit");
            entity.HasKey(entree => entree.Id);
            entity.Property(entree => entree.Id).ValueGeneratedOnAdd();
            entity.Property(entree => entree.UtilisateurId).HasMaxLength(450);
            entity.Property(entree => entree.Action).IsRequired().HasMaxLength(200);
            entity.Property(entree => entree.Entite).IsRequired().HasMaxLength(100);
            entity.Property(entree => entree.EntiteId).HasMaxLength(100);
            entity.Property(entree => entree.Details).HasMaxLength(1000);
            entity.Property(entree => entree.Date).IsRequired();
            entity.Property(entree => entree.AdresseIp).HasMaxLength(64);

            entity.HasIndex(entree => entree.Date).HasDatabaseName("IX_JournalAudit_Date");
            entity.HasIndex(entree => entree.UtilisateurId).HasDatabaseName("IX_JournalAudit_UtilisateurId");
        });
    }
}
