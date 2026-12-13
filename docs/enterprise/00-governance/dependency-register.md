# Dependency Register — MediaLib Enterprise

- **Status:** initial planning register
- **Purpose:** make implementation order, external unknowns and file-conflict constraints explicit

## 1. Environment dependencies

| Dependency | Current evidence | Required action before dependent gate |
|---|---|---|
| .NET SDK 10.0.404 | Installed under `$HOME/.dotnet`; default PATH is wrong | Prefix verification commands as documented; do not relax `global.json` to hide environment issues |
| NuGet feeds | Restore/package listing succeeds | Advisory remediation and deterministic security gate |
| SQL Server / Docker | Provider and Compose file exist; no container run in audit | Start only in approved test environment; SQL Server integration/concurrency tests |
| SQLite | One temp integration test passes | Keep as supplemental development provider; do not use as production-concurrency proof |
| Playwright Chromium | Tests exist, all skipped without `E2E_BASE_URL` | Install browser in controlled environment and run role/a11y/responsive journeys |
| Trusted HTTPS development endpoint | BFF cookies/antiforgery require Secure behavior | Maintain HTTPS for browser tests; no insecure production workaround |
| Protected secret configuration | JWT key external to tracked appsettings | Keep secrets in User Secrets/environment; sandbox provider secrets later |
| Hardware/payment/AI providers | Not available/selected | Keep pending; use fakes only for contract tests and do not claim external completion |

## 2. Internal implementation dependencies

| Work item | Hard dependencies | Cannot safely proceed without |
|---|---|---|
| Design system | G0/G2, concurrent frontend review | Ownership of modified CSS/Razor/JS and accessibility baseline |
| Advanced catalogue | Work/Edition/ISBN decision, data compatibility | Existing record mapping and migration review |
| Physical inventory | Catalogue identity, copy/stock reconciliation | Current copy/loan/orphan state and authoritative state machine |
| Circulation | Physical allocation, transaction semantics, global queue model | SQL Server race characterization and availability authority |
| Automation | Owned business events + outbox transactions | Producers/consumers, idempotency and worker lease design |
| Payments | Finance model, idempotency, sandbox/webhook security | Server-side amounts and signed confirmation |
| Digital Library | Streaming limits, private storage, document ACL/versioning | Secure ingestion/download boundary and background jobs |
| AI/RAG | Authorized documents/catalogue, ACL revision events, evaluation data | Permission-preserving retrieval and provider/data policy |
| Analytics | Versioned events/checkpoints/KPI/privacy definitions | Freshness and late/duplicate event handling |
| Acquisition | Catalogue/Resources commands, demand analytics, approval permissions | Human budget/order approval and receiving idempotency |
| Events/community | Notifications, capacity/privacy model | Participant privacy and registration concurrency |
| Gamification | Engagement progress/privacy model | Opt-in visibility and anti-abuse/idempotency |
| RFID | Physical Resources/Inventory commands, hardware decisions | Device/scanner contract and actual evidence for hardware PASS |
| Kiosk | Circulation backend, constrained session/device identity | Anti-leakage/timeout/idempotency and touch/a11y tests |
| Release hardening | All intended feature evidence | Restore/load/security/E2E and clean dependency gate |

## 3. External dependency decision log

| Provider type | Selected? | Initial safe approach | Evidence needed for completion |
|---|---|---|---|
| Payment | No | Domain ports + fake/simulation clearly labelled | Sandbox transaction, signed webhook, refund/reconciliation |
| Email/SMS/push | No | In-app channel + fake delivery | Sandbox/provider delivery and preference/retry evidence |
| Document storage/parser/scanner | No | Private storage port; quarantine unsupported content | Parser/security tests and actual scanner status disclosed |
| AI chat/embedding/vector | No | Deterministic fakes and local evaluation fixtures | Provider/model/data-residency/cost approval and AI evaluation |
| External bibliographic source | No | Current CSV; mapping design only | Sample records, mapping accuracy, failure/replay tests |
| Payment/supplier backend | No | Manual/sandbox workflows | Authenticated provider contract and idempotency |
| RFID/barcode hardware | Barcode field only | Manufacturer-neutral adapter + simulator | Supported device/tag/SDK connectivity and scan evidence |
| Distributed cache/key store | No | Single-instance development only | Protected shared cache, key persistence and multi-instance tests |
| Cloud deployment | Excluded | None | Outside initial scope |

## 4. File and ownership conflict register

The following areas require single-owner editing until concurrent work is resolved:

- `src/MediaLib.Web.Client/wwwroot/css/app.css`, `MainLayout.razor`, `NavMenu.razor`, `Pages/Accueil.razor`, `wwwroot/js/motion.js`, vendored motion libraries.
- `src/MediaLib.Web/Components/App.razor` and `launch-frontend.sh`.
- `src/MediaLib.Api/medialib.db*` and any migration/bootstrap code that could alter it.
- Existing `docs/frontend/*` and pre-existing `docs/enterprise/01-audit/repository-audit.md` / `module-inventory.md` drafts.

No parallel agent may edit these overlapping surfaces. Before every edit, the integration owner must re-read status/diff because the working tree has changed during the audit.

## 5. Package/dependency governance

New packages or provider SDKs require an ADR or explicit PR justification per root rules. Review necessity, maintained license, vulnerability posture, transitive impact, deployment size and testability. Prefer existing BCL/provider abstractions only when they do not create unsafe custom infrastructure (for example, do not hand-roll cryptography, PDF/EPUB parsers, payment signing or AI vector mathematics merely to avoid a package).

Unused references currently noted for later justification/cleanup include YARP and HybridCache; no removal is performed during Phase 0.
