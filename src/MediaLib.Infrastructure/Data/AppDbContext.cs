namespace MediaLib.Infrastructure.Data;

using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using MediaLib.Domain.Workflows;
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
    public DbSet<AssistantConversation> AssistantConversations => Set<AssistantConversation>();
    public DbSet<AssistantMessage> AssistantMessages => Set<AssistantMessage>();
    public DbSet<AssistantCitation> AssistantCitations => Set<AssistantCitation>();
    public DbSet<AssistantIndexChunk> AssistantIndexChunks => Set<AssistantIndexChunk>();
    public DbSet<AssistantReport> AssistantReports => Set<AssistantReport>();
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowRun> WorkflowRuns => Set<WorkflowRun>();
    public DbSet<WorkflowApproval> WorkflowApprovals => Set<WorkflowApproval>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<AssistantIndexState> AssistantIndexStates => Set<AssistantIndexState>();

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

        builder.Entity<AssistantConversation>(entity =>
        {
            entity.ToTable("AssistantConversations");
            entity.HasKey(conversation => conversation.Id);
            entity.Property(conversation => conversation.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(conversation => conversation.Titre).IsRequired().HasMaxLength(120);

            entity.HasIndex(conversation => new { conversation.UtilisateurId, conversation.MisAJourLe })
                .HasDatabaseName("IX_AssistantConversations_UtilisateurId_Maj");

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(conversation => conversation.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssistantMessage>(entity =>
        {
            entity.ToTable("AssistantMessages");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Contenu).IsRequired().HasMaxLength(8000);
            entity.Property(message => message.Fournisseur).HasMaxLength(50);
            entity.Property(message => message.Modele).HasMaxLength(100);

            entity.HasIndex(message => new { message.ConversationId, message.CreeLe })
                .HasDatabaseName("IX_AssistantMessages_Conversation_Date");
            entity.HasIndex(message => new { message.Role, message.CreeLe })
                .HasDatabaseName("IX_AssistantMessages_Role_Date");

            entity.HasOne<AssistantConversation>()
                .WithMany()
                .HasForeignKey(message => message.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssistantCitation>(entity =>
        {
            entity.ToTable("AssistantCitations");
            entity.HasKey(citation => citation.Id);
            entity.Property(citation => citation.TypeSource).IsRequired().HasMaxLength(50);
            entity.Property(citation => citation.SourceId).IsRequired().HasMaxLength(100);
            entity.Property(citation => citation.Titre).IsRequired().HasMaxLength(200);
            entity.Property(citation => citation.Url).HasMaxLength(500);
            entity.Property(citation => citation.Extrait).HasMaxLength(400);

            entity.HasIndex(citation => citation.MessageId).HasDatabaseName("IX_AssistantCitations_MessageId");

            entity.HasOne<AssistantMessage>()
                .WithMany()
                .HasForeignKey(citation => citation.MessageId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssistantIndexChunk>(entity =>
        {
            entity.ToTable("AssistantIndexChunks");
            entity.HasKey(chunk => chunk.Id);
            entity.Property(chunk => chunk.TypeSource).IsRequired().HasMaxLength(50);
            entity.Property(chunk => chunk.SourceId).IsRequired().HasMaxLength(100);
            entity.Property(chunk => chunk.Titre).IsRequired().HasMaxLength(200);
            entity.Property(chunk => chunk.Url).HasMaxLength(500);
            entity.Property(chunk => chunk.ContenuHash).IsRequired().HasMaxLength(64);
            entity.Property(chunk => chunk.Vecteur).IsRequired();

            entity.HasIndex(chunk => new { chunk.TypeSource, chunk.SourceId })
                .IsUnique()
                .HasDatabaseName("UX_AssistantIndexChunks_Source");
            entity.HasIndex(chunk => chunk.Actif).HasDatabaseName("IX_AssistantIndexChunks_Actif");
        });

        builder.Entity<AssistantReport>(entity =>
        {
            entity.ToTable("AssistantReports");
            entity.HasKey(signalement => signalement.Id);
            entity.Property(signalement => signalement.UtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(signalement => signalement.Motif).IsRequired().HasMaxLength(500);
            entity.Property(signalement => signalement.TraitePar).HasMaxLength(450);
            entity.Property(signalement => signalement.Decision).HasMaxLength(500);

            entity.HasIndex(signalement => new { signalement.Statut, signalement.CreeLe })
                .HasDatabaseName("IX_AssistantReports_Statut_Date");
            entity.HasIndex(signalement => signalement.MessageId).HasDatabaseName("IX_AssistantReports_MessageId");

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(signalement => signalement.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssistantIndexState>(entity =>
        {
            entity.ToTable("AssistantIndexStates");
            entity.HasKey(etat => etat.Id);
            entity.Property(etat => etat.Statut).IsRequired().HasMaxLength(50);
            entity.Property(etat => etat.DerniereErreur).HasMaxLength(500);
        });

        builder.Entity<WorkflowDefinition>(entity =>
        {
            entity.ToTable("WorkflowDefinitions");
            entity.HasKey(definition => definition.Id);
            entity.Property(definition => definition.Cle).IsRequired().HasMaxLength(WorkflowDefinition.CleLongueurMax);
            entity.Property(definition => definition.Nom).IsRequired().HasMaxLength(WorkflowDefinition.NomLongueurMax);
            entity.Property(definition => definition.Description).HasMaxLength(500);
            entity.Property(definition => definition.Declencheur).IsRequired().HasMaxLength(100);
            entity.Property(definition => definition.GrapheJson).IsRequired();
            entity.Property(definition => definition.CreeParUtilisateurId).IsRequired().HasMaxLength(450);
            entity.Property(definition => definition.DateCreation).IsRequired();
            entity.Property(definition => definition.DateMiseAJour).IsRequired();

            entity.HasIndex(definition => definition.Cle).HasDatabaseName("IX_WorkflowDefinitions_Cle");
            entity.HasIndex(definition => new { definition.Cle, definition.Version })
                .IsUnique()
                .HasDatabaseName("UX_WorkflowDefinitions_Cle_Version");
            entity.HasIndex(definition => new { definition.Statut, definition.Declencheur })
                .HasDatabaseName("IX_WorkflowDefinitions_Statut_Declencheur");
        });

        builder.Entity<WorkflowRun>(entity =>
        {
            entity.ToTable("WorkflowRuns");
            entity.HasKey(run => run.Id);
            entity.Property(run => run.Declencheur).IsRequired().HasMaxLength(100);
            entity.Property(run => run.PayloadJson).IsRequired();
            entity.Property(run => run.CorrelationId).IsRequired().HasMaxLength(200);
            entity.Property(run => run.EtapeCourante).IsRequired().HasMaxLength(100);
            entity.Property(run => run.Erreur).HasMaxLength(WorkflowRun.ErreurLongueurMax);
            entity.Property(run => run.DateCreation).IsRequired();
            entity.Property(run => run.DateMiseAJour).IsRequired();

            entity.HasIndex(run => run.CorrelationId).IsUnique().HasDatabaseName("UX_WorkflowRuns_CorrelationId");
            entity.HasIndex(run => new { run.Statut, run.ProchaineExecution })
                .HasDatabaseName("IX_WorkflowRuns_Statut_ProchaineExecution");
            entity.HasIndex(run => run.WorkflowDefinitionId).HasDatabaseName("IX_WorkflowRuns_DefinitionId");

            entity.HasOne<WorkflowDefinition>()
                .WithMany()
                .HasForeignKey(run => run.WorkflowDefinitionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkflowApproval>(entity =>
        {
            entity.ToTable("WorkflowApprovals");
            entity.HasKey(approbation => approbation.Id);
            entity.Property(approbation => approbation.EtapeId).IsRequired().HasMaxLength(100);
            entity.Property(approbation => approbation.RoleApprobateur).IsRequired().HasMaxLength(50);
            entity.Property(approbation => approbation.Commentaire).HasMaxLength(WorkflowApproval.CommentaireLongueurMax);
            entity.Property(approbation => approbation.DecisionPar).HasMaxLength(450);
            entity.Property(approbation => approbation.DateCreation).IsRequired();
            entity.Property(approbation => approbation.DateExpiration).IsRequired();

            entity.HasIndex(approbation => new { approbation.Statut, approbation.DateExpiration })
                .HasDatabaseName("IX_WorkflowApprovals_Statut_Expiration");

            entity.HasOne<WorkflowRun>()
                .WithMany()
                .HasForeignKey(approbation => approbation.WorkflowRunId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Type).IsRequired().HasMaxLength(100);
            entity.Property(message => message.AggregateId).IsRequired().HasMaxLength(100);
            entity.Property(message => message.PayloadJson).IsRequired();
            entity.Property(message => message.CorrelationId).IsRequired().HasMaxLength(200);
            entity.Property(message => message.DerniereErreur).HasMaxLength(300);
            entity.Property(message => message.OccurredOn).IsRequired();

            entity.HasIndex(message => new { message.Statut, message.OccurredOn })
                .HasDatabaseName("IX_OutboxMessages_Statut_OccurredOn");
            entity.HasIndex(message => new { message.Type, message.AggregateId, message.Statut })
                .HasDatabaseName("IX_OutboxMessages_Type_Aggregate_Statut");
        });
    }
}
