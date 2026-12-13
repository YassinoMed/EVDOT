# Integration Audit — Phase 0 (read-only)

**Date:** 2026-12-12 · Question: what external systems does MediaLib actually talk to today?

## 1. External integrations present

| Integration | Where | Direction | Secrets | Notes |
|---|---|---|---|---|
| **HIBP Pwned Passwords** (`https://api.pwnedpasswords.com/`) | `VerificateurMotDePasseCompromis` via named `HttpClient "Hibp"` (3 s timeout, `Microsoft.Extensions.Http.Resilience`) | outbound | none (k-anonymity: only SHA-1 prefix sent) | used at register + password change |
| **SQL Server** (prod-like) | `docker-compose.yml` (mssql 2022 Express, :1433), Testcontainers.MsSql in integration tests | DB | `MSSQL_SA_PASSWORD` from `.env` (not committed) | `EnableRetryOnFailure` |
| **SQLite** (local dev default) | `Data Source=medialib.db` | DB | none | `EnsureCreated` + FTS5 |
| **Local file storage** | `DossierCouvertureStorage` (`covers/`), `SauvegardeStore` (`sauvegardes/`) | FS | none | cover images + DB backups |
| **OTLP collector** (optional) | `Observabilite:Otlp:Endpoint` | outbound traces/metrics | endpoint URL only | inactive by default |

## 2. Integrations NOT present (gaps vs. the 25-domain target)

- **Email provider** — none (notifications are in-app only). Needed for reservation-available/overdue emails, receipts.
- **SMS** — none.
- **Payment provider** — none. `PayerAmende` only records a payment (`Amende.Payer`); no gateway, no webhooks. Phase 7 must add a provider abstraction (sandbox only).
- **RFID / barcode hardware SDK** — none. `Exemplaire.CodeBarres` exists as data; no reader integration. Phase 14.
- **AI / LLM provider, embeddings, vector store** — none. No `MediaLib.AI` module exists yet. Phases 9–10.
- **External bibliographic catalogues** (BnF, WorldCat, ISBNdb…) — none; CSV import is the only bulk-import path. Phase 3/11.
- **Object/cloud storage (S3/Azure Blob)** — none; files are local disk only.
- **Message queue / durable outbox** — none; background work is synchronous in-request (e.g., fine creation, notification on return). Phase 6 needs reliable background processing + outbox.
- **YARP reverse proxy package** — referenced by `MediaLib.Api.csproj` but **unused** (the proxy is hand-written in `MediaLib.Web/Bff/BffProxy.cs`). Dead dependency; remove with ADR or justify.

## 3. Webhook/callback surface

- None today. When payments arrive (Phase 7), webhook signature verification + idempotency keys are mandatory (per LOOP MASTER Part 12).

## 4. Configuration keys in use

`ConnectionStrings:MediaLibDb|Default`, `Database:Provider`, `Jwt:Key|Issuer|Audience|AccessTokenLifetimeMinutes`, `Stockage:CouverturePath`, `Stockage:SauvegardePath`, `Observabilite:Otlp:Endpoint`, `Seed:Comptes:Enabled|MotDePasse`, `Bff:ApiBaseUrl` (Web), `AllowedHosts`.
