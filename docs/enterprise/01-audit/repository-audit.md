# Repository Audit — Phase 0 (read-only)

**Date:** 2026-12-12 · **Scope:** entire repository at workspace root · **No source code modified**

## 1. Root layout

```
AGENTS.md  README.md  MediaLib.slnx  global.json  dotnet-tools.json
Directory.Build.props  Directory.Packages.props  .editorconfig  .gitignore  .env.example
docker-compose.yml  launch-frontend.sh
01-plans/ 02-architecture/ 03-decisions/ 04-regles/ 05-prompts/ 06-loops/ 07-dev/ 08-resultats/
docs/ (untracked: frontend/*.md; enterprise/ added by this audit)
src/  tests/  .github/workflows/ci.yml  TestResults/results.trx
```

Existing design docs are in French (`01-plans` … `08-resultats`, `docs/frontend/`). Per the LOOP MASTER directive ("English technical documentation, French user-facing interfaces"), the new `docs/enterprise/` tree is written in **English**; user-facing UI strings in code remain French.

## 2. Toolchain and environment

| Item | Declared | Observed in this environment | Status |
|---|---|---|---|
| .NET SDK | `global.json` pins `10.0.404`, `rollForward: latestFeature` | `/usr/local/share/dotnet` has only 6.0.425 / 7.0.317; `~/.dotnet` has 8.0.425, 10.0.401, **10.0.404** | ✅ usable via `~/.dotnet/dotnet` |
| Target framework | `net10.0` (`Directory.Build.props`), `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended` | — | ✅ |
| dotnet-ef | 10.0.15 (`dotnet-tools.json`) | not restored in this phase (read-only) | ⚪ |
| Docker | `docker-compose.yml` = SQL Server 2022 Express (`mcr.microsoft.com/mssql/server:2022-latest`, port 1433, `${MSSQL_SA_PASSWORD}` from `.env`) | compose file present; DB not started (no DB operations allowed) | ⚪ |
| CI | `.github/workflows/ci.yml`: restore → build `-warnaserror -c Release` → `dotnet format --verify-no-changes` → test (trx) → `dotnet list package --vulnerable` gate; env secrets `Jwt__Key`, `ConnectionStrings__MediaLibDb` | workflow reviewed read-only | ✅ |

**Environment caveat (recorded, not hidden):** the default `dotnet` on PATH cannot build this repo (SDK 10 missing there). All baseline commands below were run with `~/.dotnet/dotnet`. A previous audit (`docs/frontend/audit.md`, untracked) recorded the SDK as blocking; that is **no longer true** — SDK 10.0.404 exists under `~/.dotnet`.

## 3. Solution structure (`MediaLib.slnx`)

7 source projects + 6 test projects:

- `src/`: MediaLib.Api, MediaLib.Application, MediaLib.Domain, MediaLib.Infrastructure, MediaLib.Shared, MediaLib.Web, MediaLib.Web.Client
- `tests/`: MediaLib.Api.IntegrationTests, MediaLib.Application.Tests, MediaLib.ArchTests, MediaLib.Domain.Tests, MediaLib.E2E, MediaLib.Web.Tests

## 4. Baseline commands and results (evidence)

Run with `~/.dotnet/dotnet`, `DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1`:

| Command | Result |
|---|---|
| `dotnet --version` | `10.0.404` ✅ |
| `dotnet build -warnaserror` | **0 warnings, 0 errors**, exit 0 (~4.7 s, incremental) ✅ |
| `dotnet test --no-build` | **42 passed, 0 failed, 3 skipped**, exit 0 ✅ (details in `test-baseline.md`) |
| `dotnet format --verify-no-changes --no-restore` | exit 0, no changes required ✅ |
| `dotnet list package --vulnerable --include-transitive` | **4 advisories present** (see `test-baseline.md` §4) ⚠️ pre-existing |

`07-dev/verify.sh` = restore + Release build + format verify + tests (trx → `./TestResults`) + vulnerable-package gate.

## 5. Configuration surfaces

- `src/MediaLib.Api/appsettings.json`: `ConnectionStrings:MediaLibDb = "Data Source=medialib.db"`, `Database:Provider = "Sqlite"`, `Jwt:Issuer/Audience = "MediaLib"`, `AccessTokenLifetimeMinutes = 15`, `Seed:Comptes:Enabled = false`, `AllowedHosts = "*"`. **No `Jwt:Key` in file** — required from User Secrets (`UserSecretsId medialib-api-3d3e51a2-...`) or env (`Jwt__Key` in CI). ✅ no secrets in repo.
- `src/MediaLib.Web/` has **no appsettings.json** (inherits defaults / env).
- `.env.example`: only `MSSQL_SA_PASSWORD` placeholder. ✅

## 6. Notable pre-existing findings (recorded, not fixed in Phase 0)

1. Vulnerable NuGet packages (High/Moderate) — see `test-baseline.md` §4.
2. `Yarp.ReverseProxy 2.3.0` and `Serilog.AspNetCore 10.0.0` are referenced by `MediaLib.Api.csproj` but **no code uses them** (`grep` for `Yarp`/`Serilog` in `src/` = empty; `Program.cs` uses `AddJsonConsole`). Candidates for removal — needs ADR per repo rule 8.
3. `POST /api/livres/{id}/couverture` uses `.DisableAntiforgery()` — acceptable only because the API authenticates via Bearer JWT (not cookies); must be re-justified if cookie auth is ever added to the API.
4. BFF session store (`BffSessionService`) is in-memory — sessions are lost on restart and it is single-node only (fine for the current monolith; must be revisited before any scale-out).
5. E2E Playwright tests are gated on `E2E_BASE_URL` and skip otherwise (3 skipped in baseline).
