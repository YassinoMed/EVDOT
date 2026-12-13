namespace MediaLib.Infrastructure.Assistant;

using MediaLib.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Ajout non destructif des tables assistant aux bases créées avant leur introduction
/// (développement SQLite via EnsureCreated, ADR 0011). Idempotent : ne fait rien si
/// les tables existent déjà (base neuve via EnsureCreated ou migration SQL Server).
/// Aucune table ni colonne existante n'est modifiée ou supprimée.
/// </summary>
public static class AssistantSchemaInitializer
{
    public static async Task EnsureAsync(AppDbContext db, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (await TablesExistentAsync(db, ct).ConfigureAwait(false))
        {
            return;
        }

        foreach (var instruction in SqlCreation(db.Database.IsSqlite()))
        {
            await db.Database.ExecuteSqlRawAsync(instruction, ct).ConfigureAwait(false);
        }
    }

    private static async Task<bool> TablesExistentAsync(AppDbContext db, CancellationToken ct)
    {
        try
        {
            _ = await db.AssistantConversations.CountAsync(ct).ConfigureAwait(false);
            _ = await db.AssistantIndexStates.CountAsync(ct).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or Microsoft.Data.Sqlite.SqliteException
            or Microsoft.Data.SqlClient.SqlException)
        {
            return false;
        }
    }

    private static string[] SqlCreation(bool sqlite)
    {
        if (sqlite)
        {
            return
            [
                """
                CREATE TABLE IF NOT EXISTS "AssistantConversations" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_AssistantConversations" PRIMARY KEY,
                    "UtilisateurId" TEXT NOT NULL,
                    "Titre" TEXT NOT NULL,
                    "CreeLe" TEXT NOT NULL,
                    "MisAJourLe" TEXT NOT NULL,
                    "EstArchivee" INTEGER NOT NULL,
                    CONSTRAINT "FK_AssistantConversations_AspNetUsers_UtilisateurId" FOREIGN KEY ("UtilisateurId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE);
                """,
                """CREATE INDEX IF NOT EXISTS "IX_AssistantConversations_UtilisateurId_Maj" ON "AssistantConversations" ("UtilisateurId", "MisAJourLe");""",
                """
                CREATE TABLE IF NOT EXISTS "AssistantMessages" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_AssistantMessages" PRIMARY KEY,
                    "ConversationId" TEXT NOT NULL,
                    "Role" INTEGER NOT NULL,
                    "Contenu" TEXT NOT NULL,
                    "CreeLe" TEXT NOT NULL,
                    "Fournisseur" TEXT NULL,
                    "Modele" TEXT NULL,
                    "JetonsEntree" INTEGER NULL,
                    "JetonsSortie" INTEGER NULL,
                    "LatenceMs" INTEGER NULL,
                    CONSTRAINT "FK_AssistantMessages_AssistantConversations_ConversationId" FOREIGN KEY ("ConversationId") REFERENCES "AssistantConversations" ("Id") ON DELETE CASCADE);
                """,
                """CREATE INDEX IF NOT EXISTS "IX_AssistantMessages_Conversation_Date" ON "AssistantMessages" ("ConversationId", "CreeLe");""",
                """CREATE INDEX IF NOT EXISTS "IX_AssistantMessages_Role_Date" ON "AssistantMessages" ("Role", "CreeLe");""",
                """
                CREATE TABLE IF NOT EXISTS "AssistantCitations" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_AssistantCitations" PRIMARY KEY,
                    "MessageId" TEXT NOT NULL,
                    "ChunkId" TEXT NULL,
                    "TypeSource" TEXT NOT NULL,
                    "SourceId" TEXT NOT NULL,
                    "Titre" TEXT NOT NULL,
                    "Url" TEXT NULL,
                    "Extrait" TEXT NOT NULL,
                    "Score" REAL NOT NULL,
                    CONSTRAINT "FK_AssistantCitations_AssistantMessages_MessageId" FOREIGN KEY ("MessageId") REFERENCES "AssistantMessages" ("Id") ON DELETE CASCADE);
                """,
                """CREATE INDEX IF NOT EXISTS "IX_AssistantCitations_MessageId" ON "AssistantCitations" ("MessageId");""",
                """
                CREATE TABLE IF NOT EXISTS "AssistantIndexChunks" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_AssistantIndexChunks" PRIMARY KEY,
                    "TypeSource" TEXT NOT NULL,
                    "SourceId" TEXT NOT NULL,
                    "Titre" TEXT NOT NULL,
                    "Contenu" TEXT NOT NULL,
                    "Url" TEXT NULL,
                    "ContenuHash" TEXT NOT NULL,
                    "Vecteur" BLOB NOT NULL,
                    "MisAJourLe" TEXT NOT NULL,
                    "Actif" INTEGER NOT NULL);
                """,
                """CREATE UNIQUE INDEX IF NOT EXISTS "UX_AssistantIndexChunks_Source" ON "AssistantIndexChunks" ("TypeSource", "SourceId");""",
                """CREATE INDEX IF NOT EXISTS "IX_AssistantIndexChunks_Actif" ON "AssistantIndexChunks" ("Actif");""",
                """
                CREATE TABLE IF NOT EXISTS "AssistantReports" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_AssistantReports" PRIMARY KEY,
                    "ConversationId" TEXT NOT NULL,
                    "MessageId" TEXT NOT NULL,
                    "UtilisateurId" TEXT NOT NULL,
                    "Motif" TEXT NOT NULL,
                    "Statut" INTEGER NOT NULL,
                    "CreeLe" TEXT NOT NULL,
                    "TraiteLe" TEXT NULL,
                    "TraitePar" TEXT NULL,
                    "Decision" TEXT NULL,
                    CONSTRAINT "FK_AssistantReports_AspNetUsers_UtilisateurId" FOREIGN KEY ("UtilisateurId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE);
                """,
                """CREATE INDEX IF NOT EXISTS "IX_AssistantReports_Statut_Date" ON "AssistantReports" ("Statut", "CreeLe");""",
                """CREATE INDEX IF NOT EXISTS "IX_AssistantReports_MessageId" ON "AssistantReports" ("MessageId");""",
                """
                CREATE TABLE IF NOT EXISTS "AssistantIndexStates" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_AssistantIndexStates" PRIMARY KEY,
                    "DerniereIndexation" TEXT NULL,
                    "NombreChunks" INTEGER NOT NULL,
                    "Statut" TEXT NOT NULL,
                    "DerniereErreur" TEXT NULL);
                """,
            ];
        }

        return
        [
            """
            IF OBJECT_ID(N'[dbo].[AssistantConversations]', N'U') IS NULL
            BEGIN
                CREATE TABLE [AssistantConversations] (
                    [Id] uniqueidentifier NOT NULL,
                    [UtilisateurId] nvarchar(450) NOT NULL,
                    [Titre] nvarchar(120) NOT NULL,
                    [CreeLe] datetimeoffset NOT NULL,
                    [MisAJourLe] datetimeoffset NOT NULL,
                    [EstArchivee] bit NOT NULL,
                    CONSTRAINT [PK_AssistantConversations] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_AssistantConversations_AspNetUsers_UtilisateurId] FOREIGN KEY ([UtilisateurId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE);
            END;
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssistantConversations_UtilisateurId_Maj' AND object_id = OBJECT_ID(N'[dbo].[AssistantConversations]'))
                CREATE INDEX [IX_AssistantConversations_UtilisateurId_Maj] ON [AssistantConversations] ([UtilisateurId], [MisAJourLe]);
            """,
            """
            IF OBJECT_ID(N'[dbo].[AssistantMessages]', N'U') IS NULL
            BEGIN
                CREATE TABLE [AssistantMessages] (
                    [Id] uniqueidentifier NOT NULL,
                    [ConversationId] uniqueidentifier NOT NULL,
                    [Role] int NOT NULL,
                    [Contenu] nvarchar(8000) NOT NULL,
                    [CreeLe] datetimeoffset NOT NULL,
                    [Fournisseur] nvarchar(50) NULL,
                    [Modele] nvarchar(100) NULL,
                    [JetonsEntree] int NULL,
                    [JetonsSortie] int NULL,
                    [LatenceMs] int NULL,
                    CONSTRAINT [PK_AssistantMessages] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_AssistantMessages_AssistantConversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [AssistantConversations] ([Id]) ON DELETE CASCADE);
            END;
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssistantMessages_Conversation_Date' AND object_id = OBJECT_ID(N'[dbo].[AssistantMessages]'))
                CREATE INDEX [IX_AssistantMessages_Conversation_Date] ON [AssistantMessages] ([ConversationId], [CreeLe]);
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssistantMessages_Role_Date' AND object_id = OBJECT_ID(N'[dbo].[AssistantMessages]'))
                CREATE INDEX [IX_AssistantMessages_Role_Date] ON [AssistantMessages] ([Role], [CreeLe]);
            """,
            """
            IF OBJECT_ID(N'[dbo].[AssistantCitations]', N'U') IS NULL
            BEGIN
                CREATE TABLE [AssistantCitations] (
                    [Id] uniqueidentifier NOT NULL,
                    [MessageId] uniqueidentifier NOT NULL,
                    [ChunkId] uniqueidentifier NULL,
                    [TypeSource] nvarchar(50) NOT NULL,
                    [SourceId] nvarchar(100) NOT NULL,
                    [Titre] nvarchar(200) NOT NULL,
                    [Url] nvarchar(500) NULL,
                    [Extrait] nvarchar(400) NOT NULL,
                    [Score] float NOT NULL,
                    CONSTRAINT [PK_AssistantCitations] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_AssistantCitations_AssistantMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [AssistantMessages] ([Id]) ON DELETE CASCADE);
            END;
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssistantCitations_MessageId' AND object_id = OBJECT_ID(N'[dbo].[AssistantCitations]'))
                CREATE INDEX [IX_AssistantCitations_MessageId] ON [AssistantCitations] ([MessageId]);
            """,
            """
            IF OBJECT_ID(N'[dbo].[AssistantIndexChunks]', N'U') IS NULL
            BEGIN
                CREATE TABLE [AssistantIndexChunks] (
                    [Id] uniqueidentifier NOT NULL,
                    [TypeSource] nvarchar(50) NOT NULL,
                    [SourceId] nvarchar(100) NOT NULL,
                    [Titre] nvarchar(200) NOT NULL,
                    [Contenu] nvarchar(max) NOT NULL,
                    [Url] nvarchar(500) NULL,
                    [ContenuHash] nvarchar(64) NOT NULL,
                    [Vecteur] varbinary(max) NOT NULL,
                    [MisAJourLe] datetimeoffset NOT NULL,
                    [Actif] bit NOT NULL,
                    CONSTRAINT [PK_AssistantIndexChunks] PRIMARY KEY ([Id]));
            END;
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_AssistantIndexChunks_Source' AND object_id = OBJECT_ID(N'[dbo].[AssistantIndexChunks]'))
                CREATE UNIQUE INDEX [UX_AssistantIndexChunks_Source] ON [AssistantIndexChunks] ([TypeSource], [SourceId]);
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssistantIndexChunks_Actif' AND object_id = OBJECT_ID(N'[dbo].[AssistantIndexChunks]'))
                CREATE INDEX [IX_AssistantIndexChunks_Actif] ON [AssistantIndexChunks] ([Actif]);
            """,
            """
            IF OBJECT_ID(N'[dbo].[AssistantReports]', N'U') IS NULL
            BEGIN
                CREATE TABLE [AssistantReports] (
                    [Id] uniqueidentifier NOT NULL,
                    [ConversationId] uniqueidentifier NOT NULL,
                    [MessageId] uniqueidentifier NOT NULL,
                    [UtilisateurId] nvarchar(450) NOT NULL,
                    [Motif] nvarchar(500) NOT NULL,
                    [Statut] int NOT NULL,
                    [CreeLe] datetimeoffset NOT NULL,
                    [TraiteLe] datetimeoffset NULL,
                    [TraitePar] nvarchar(450) NULL,
                    [Decision] nvarchar(500) NULL,
                    CONSTRAINT [PK_AssistantReports] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_AssistantReports_AspNetUsers_UtilisateurId] FOREIGN KEY ([UtilisateurId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE);
            END;
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssistantReports_Statut_Date' AND object_id = OBJECT_ID(N'[dbo].[AssistantReports]'))
                CREATE INDEX [IX_AssistantReports_Statut_Date] ON [AssistantReports] ([Statut], [CreeLe]);
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssistantReports_MessageId' AND object_id = OBJECT_ID(N'[dbo].[AssistantReports]'))
                CREATE INDEX [IX_AssistantReports_MessageId] ON [AssistantReports] ([MessageId]);
            """,
            """
            IF OBJECT_ID(N'[dbo].[AssistantIndexStates]', N'U') IS NULL
            BEGIN
                CREATE TABLE [AssistantIndexStates] (
                    [Id] int NOT NULL,
                    [DerniereIndexation] datetimeoffset NULL,
                    [NombreChunks] int NOT NULL,
                    [Statut] nvarchar(50) NOT NULL,
                    [DerniereErreur] nvarchar(500) NULL,
                    CONSTRAINT [PK_AssistantIndexStates] PRIMARY KEY ([Id]));
            END;
            """,
        ];
    }
}
