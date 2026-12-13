# Database Inventory — Phase 0

**Date:** 2026-12-12 · Source: `src/MediaLib.Infrastructure/Data/**`, `src/MediaLib.Domain/Entities/**`
**No database was created, migrated, seeded, or modified during this audit.**

## 1. Context and providers

- `AppDbContext : IdentityDbContext<AppUser>` (`AppDbContext.cs`). `AppUser : IdentityUser` adds `Nom`, `Prenom`, `DateInscription`, `Actif`, `TotpSecret`; unique index on `Email`.
- Provider selection (`InfrastructureServiceCollectionExtensions.cs`): `Database:Provider == "SqlServer"` or connection string contains `Server=` → **SQL Server** (`EnableRetryOnFailure`); otherwise **SQLite** (dev default `Data Source=medialib.db`).
- Bootstrap (ADR 0011): SQLite → `EnsureCreatedAsync` + FTS5 triggers; SQL Server → `MigrateAsync`. **One** migration exists: `20261205212817_InitialCreate` (+ designer + `AppDbContextModelSnapshot`).
- `docker-compose.yml` provides SQL Server 2022 Express on :1433 for prod-like runs; integration tests use Testcontainers.MsSql + Respawn, plus a `SqliteApiFactory` for fast local API tests.

## 2. DbSets and entities (11 domain tables + Identity tables)

| Table (DbSet) | Key facts |
|---|---|
| `Livres` | `Isbn` value-object converted to string, **unique index `UX_Livres_Isbn`**, check constraint `CK_Livres_Stock` (`0 ≤ NombreDisponibles ≤ NombreExemplaires`), `RowVersion` concurrency token **SQL Server only** (ignored on SQLite), FKs to Auteurs/Categories `Restrict` |
| `Auteurs` | Nom/Prenom required, Biographie ≤2000 |
| `Categories` | unique `UX_Categories_Libelle` |
| `Emprunts` | indexes `IX_Emprunts_LivreId_Retour`, `IX_Emprunts_UtilisateurId`; FKs Restrict; `ExemplaireId` nullable (physical copy assignment) |
| `RefreshTokens` | unique `UX_RefreshTokens_TokenHash` (SHA-256 hex, 64), `Famille` (Guid) for rotation/reuse detection, index `(UtilisateurId, Famille)`, `Revoque`, `Expire` |
| `Reservations` | indexes `(LivreId, Statut)`, `(UtilisateurId, Statut)`; statut enum; `DateNotification/DateExpiration/DateCloture` |
| `Notifications` | index `(UtilisateurId, DateLecture)`; FK Cascade |
| `Amendes` | `MontantCentimes` (int, money in cents), `Statut`, index `(UtilisateurId, Statut)`, FKs Restrict |
| `Favoris` | unique `UX_Favoris_UtilisateurId_LivreId`; user FK Cascade |
| `Avis` | unique `UX_Avis_UtilisateurId_LivreId` (one review per user per book), index `(LivreId, Statut)`, moderation fields |
| `Exemplaires` | unique `UX_Exemplaires_CodeBarres`, index `(LivreId, Etat)`, `Etat` enum (state machine in entity), `Emplacement` |
| `JournalAudit` | `Action`, `Entite`, `EntiteId`, `Details` ≤1000, `AdresseIp`, indexes on `Date`, `UtilisateurId` |
| Identity tables | standard `IdentityDbContext` set with length-capped columns |

## 3. Domain rules encoded (verified in `Domain/Entities` + tests)

- `Emprunt`: `DureeJours = 21`, `ProlongationsMax = 2`; `Retourner` idempotence-guard (R7); `EnRetard` (R8); `Prolonger` blocked when overdue / max reached / reservation waiting.
- `Livre`: `Emprunter`/`RetournerExemplaire`/`RetirerExemplaire` keep `NombreDisponibles` within `[0, NombreExemplaires]` (R2, R6); ISBN normalized (R4).
- `Reservation`: `ReservationsActivesMax = 3`, `DureeRetraitJours = 3`; statuses EnAttente → Disponible → Honoree/Annulee/Expiree.
- `Amende`: `TarifJournalierCentimes = 50`, `PlafondCentimes = 1500` (cap).
- `Avis`: note 1–5, comment ≤1000, one per user/book, moderation required before public listing.
- `Isbn` value object: 10/13 digits, checksum validation, normalization (hyphens stripped).

## 4. Concurrency and transactions

- `ITransactionManager`/`EfTransactionManager`: borrow uses **serializable transaction with 1 retry** on `ConcurrencyException`; return/renew use regular transactions; all write paths catch `ConcurrencyException` → 409 `conflit-concurrence`.
- `Livre.RowVersion` (SQL Server) + `CK_Livres_Stock` constraint as last-line defense. SQLite dev mode relies on the serializable transaction + check constraint.
- Reservation FIFO: `PremierEnAttenteAsync` = `OrderBy(Id)` (commit c286f71 fixed ordering).

## 5. Full-text search

- SQLite-only FTS5 virtual table `LivresFts` (content=`Livres`) maintained by AFTER INSERT/DELETE/UPDATE triggers, rebuilt at startup; query terms are quote-sanitized, max 8 terms, passed as a **parameter** via `SqlQuery<int>($"... MATCH {requete} ... LIMIT 500")` — injection-safe; falls back to empty on missing table.

## 6. Seeding

`DataSeeder.SeedAsync`: creates roles Membre/Bibliothecaire/Admin; demo accounts (`membre@/biblio@/admin@medialib.local`) only when `Seed:Comptes:Enabled=true` (default **false**) and `Seed:Comptes:MotDePasse` configured — password never in repo. ✅

## 7. Data-protection assessment (for Phase 1+)

- Single DbContext owns all tables — fine for modular monolith now, but module boundaries are not yet DB-enforced (no schemas per module). Phase 1 decision needed.
- No soft-delete anywhere; deletes are `Restrict`-guarded (ElementLie/LivreLie) except Favoris/Notifications cascade on user.
- Backups: `SauvegardeStore` writes file copies under `Stockage:SauvegardePath` (default `sauvegardes/`) — admin endpoint only. No PITR; acceptable for dev, must be documented for prod.
- No PII encryption at rest; `JournalAudit.Details` capped at 1000 chars; audit middleware never logs bodies.
