# Worktree baseline — STAB-01 (2026-12-13)

Approuvé par l'exploitant (« Go all », 2026-12-13). **Aucune suppression ni revert** :
chaque entrée ci-dessous est préservée et rattachée à son origine.

## Fichiers modifiés (tracked) — 25

| Fichier | Origine / justification |
|---|---|
| `.DS_Store` | artefact macOS (non fonctionnel) |
| `02-architecture/03-contrat-api.md` | contrat assistant + code 503 (ADR 0014) |
| `03-decisions/README.md` | index ADR 0013–0015 |
| `08-resultats/journal.md` | entrées motion/RAG/incidents SQLite |
| `launch-frontend.sh` | travail concurrent antérieur (lancement frontend) |
| `Directory.Build.props` | retrait `NU1902/NU1903` (STAB-04, ADR 0015) |
| `Directory.Packages.props` | alignment 10.0.16 (STAB-03, ADR 0015) |
| `src/MediaLib.Api/Infrastructure/GlobalExceptionHandler.cs` | mapping 503 assistant (ADR 0014) |
| `src/MediaLib.Api/Program.cs` | endpoints assistant, rate limiters `assistant`/`assistant-admin` |
| `src/MediaLib.Api/appsettings.json` | section `Assistant` (clés vides, secrets hors dépôt) |
| `src/MediaLib.Api/medialib.db` (+ `-wal`, `-shm` non suivis) | évolution runtime : seed, tables assistant additives (STAB-06, sauvegarde vérifiée) |
| `src/MediaLib.Domain/Errors/ErreursMetier.cs` | erreurs assistant (400/404/409/429/503) |
| `src/MediaLib.Domain/Entities/Assistant*.cs` (nouveaux) | entités RAG (ADR 0014) |
| `src/MediaLib.Infrastructure/Data/AppDbContext.cs` | configurations entités assistant |
| `src/MediaLib.Infrastructure/Data/Migrations/AppDbContextModelSnapshot.cs` | migration additive `AddAssistantRag` (production SQL Server) |
| `src/MediaLib.Infrastructure/Data/Migrations/20261212210459_AddAssistantRag.cs` (+ Designer, nouveau) | idem |
| `src/MediaLib.Infrastructure/Data/Repositories/EfEmpruntRepository.cs` | **travail concurrent antérieur** (préexistant à l'audit, non régressif — tests verts) |
| `src/MediaLib.Infrastructure/InfrastructureServiceCollectionExtensions.cs` | DI assistant + initializer schéma |
| `src/MediaLib.Web.Client/Api/BffBrowserClient.cs`, `Api/EmpruntsApi.cs` | **travail concurrent antérieur** (préexistant, tests verts) |
| `src/MediaLib.Web.Client/MainLayout.razor`, `NavMenu.razor`, `Pages/*.razor`, `Program.cs`, `wwwroot/css/app.css` | stack motion (ADR 0013) + entrées assistant |
| `src/MediaLib.Web/Bff/BffProxy.cs` | correction en-tête `Accept` (défaillance préexistante corrigée, preuve live 200) |
| `src/MediaLib.Web/Components/App.razor` | bootstrap motion (ADR 0013) |

## Fichiers non suivis (nouveaux) — 57

| Bloc | Contenu |
|---|---|
| `03-decisions/0013…, 0014…, 0015…` | ADR motion, RAG, sécurité |
| `docs/enterprise/**` | gouvernance, audits, architecture, roadmap, preuves STAB |
| `08-resultats/rapport*` | rapports de tests préexistants |
| `src/MediaLib.{Application,Infrastructure,Api}/**/Assistant*` | slice RAG complète (ports, services, adaptateurs, endpoints) |
| `src/MediaLib.Web.Client/{Pages/Assistant.razor, Pages/Admin/AssistantAdmin.razor, Api/IAssistantApi.cs}` | UI assistant |
| `tests/**/Assistant*`, `tests/**/Caracterisation*` | tests RAG + caractérisation STAB-05 |
| `src/MediaLib.Web.Client/wwwroot/{js/motion.js, lib/}` | stack motion vendored (ADR 0013) |
| `07-dev/backup-sqlite.sh` | STAB-06 |

## Contrôles de non-régression

- `./07-dev/verify.sh` → **✔ VERIFY OK** (build strict Release 0 warning, format, 191 tests, scan vulnérabilités propre).
- Les modifications concurrentes (`EfEmpruntRepository`, `BffBrowserClient`, `EmpruntsApi`) sont couvertes par la suite existante (emprunts/retours/amendes : 0 échec).
