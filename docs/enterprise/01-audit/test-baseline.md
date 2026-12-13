# Test Baseline — Phase 0

**Date:** 2026-12-12 · Commands run with `~/.dotnet/dotnet` (SDK 10.0.404), `DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1`.

## 1. Commands and results

| Command | Exit | Result |
|---|---|---|
| `dotnet --version` | 0 | 10.0.404 |
| `dotnet build -warnaserror` | 0 | **0 warnings, 0 errors** |
| `dotnet test --no-build` | 0 | **42 passed · 0 failed · 3 skipped** |
| `dotnet format --verify-no-changes --no-restore` | 0 | clean |
| `dotnet list package --vulnerable --include-transitive` | 0 | **4 advisories** (below) |

Note: the system `dotnet` (/usr/local/share/dotnet: SDK 6/7) **cannot** build this repo — `global.json` requires 10.0.404. Use `~/.dotnet/dotnet` (has 8.0.425, 10.0.401, 10.0.404). This corrects the earlier note in untracked `docs/frontend/audit.md`.

## 2. Per-project results

| Project | Passed | Failed | Skipped |
|---|---|---|---|
| MediaLib.Domain.Tests | 13 | 0 | 0 |
| MediaLib.Application.Tests | 15 | 0 | 0 |
| MediaLib.ArchTests | 11 | 0 | 0 |
| MediaLib.Web.Tests (bUnit) | 2 | 0 | 0 |
| MediaLib.Api.IntegrationTests | 1 | 0 | 0 |
| MediaLib.E2E (Playwright) | 0 | 0 | 3 (gated on `E2E_BASE_URL`) |
| **Total** | **42** | **0** | **3** |

35 `[Fact]`/`[Theory]` attributes in source; theories expand to 42 executed cases.

## 3. Coverage highlights (named business rules with tests — repo rule 5)

- R1 loan limit (5 concurrent) + serializable transaction test; inactive/locked account → generic error.
- R2 borrow decrements stock / no-stock refusal; R3 due date = +21 days; R4 ISBN normalization; R6 stock bounds; R7 double-return refused; R8 overdue detection.
- Refresh-token **reuse detection revokes family**; deactivated account revokes family; new member gets role Membre.
- Stock increase preserves loans / decrease below active loans → conflict.
- Search sort whitelist; return of another member's loan → not found.
- Architecture: 11 NetArchTest rules (layer deps, Shared purity, Features⊄DbContext).
- Integration: `LApiSqliteDemarreAvecSchemaSeedCatalogueEtReadinessVerte` (SQLite boot + seed + `/health/ready`).
- bUnit: `ConfirmationModal` open/close. E2E (gated): accueil/catalogue, login→member space, theme persistence.

## 4. Vulnerable packages — REMEDIATED (ADR 0015, verified 2026-12-13)

At Phase 0 start (packages 10.0.15/10.0.2) the scan reported 4 advisories: `Microsoft.Extensions.Validation` (High, GHSA-rqwp-67g9-2w53), `Microsoft.Bcl.Cryptography` (High, GHSA-jhxf-6qff-p2jg), `Microsoft.AspNetCore.Identity.EntityFrameworkCore`/`Extensions.Identity.Core` (Moderate, GHSA-47j5-f64q-w7xc), plus one High advisory (GHSA-fq9x-gv3c-8fxr) in ArchTests transitives.

**Verified resolution:** packages bumped to 10.0.16 (ADR 0015, `Directory.Packages.props`); re-scan on 2026-12-13 → **zero vulnerable packages across all 13 projects**.

`07-dev/verify.sh` and CI gate on this output (grep for the English "has the following vulnerable packages"; note the local output is localized to French, so the grep can miss it — a CI robustness bug still worth fixing in Phase 16, without weakening the gate).

## 5. Mid-audit drift and end-of-Phase-0 re-run

The working tree changed **while Phase 0 was running** (another process added `Assistant*` entities, `AssistantDto`, 10 `*CrudTests.cs`, motion/GSAP assets, ADR 0013, and edited several source files — see `git-baseline.md` §5). This audit did not touch them. The baseline was therefore re-run at the end of Phase 0 against the current tree:

| Command (end of Phase 0) | Exit | Result |
|---|---|---|
| `dotnet build -warnaserror` | 0 | **0 warnings, 0 errors** |
| `dotnet test --no-build` | 0 | **152 passed · 0 failed · 3 skipped** (Application.Tests grew 15 → 123 thanks to the new CRUD tests; all other projects unchanged) |

Both baselines (start: 42/0/3; end: 152/0/3) are green — no regression introduced by this audit. `src/MediaLib.Api/medialib.db` (tracked dev DB) is modified as a side effect of the repo's own test bootstrap; not reset, per the protection rules.

## 6. What is NOT covered yet (feeds the Phase 22 test strategy)

- ~~No concurrency race tests on last-copy borrow / reservation races~~ → **covered since 2026-12-13**: `CirculationConcurrenceTests` (3 integration tests on real SQLite: last-copy borrow race → exactly one 201 + one 409 métier; simultaneous reservations → FIFO ranks {1,2} with Id tie-break; simultaneous duplicate favorite → never 500, single row). Two real bugs were found and fixed by these tests (unique-violation → 500 in `EfUnitOfWork`; duplicated queue ranks in `CalculerRang` — see journal 2026-12-13).
- No webhook/payment tests (no payments yet), no file-download authz tests beyond covers, no AI/RAG evals, no load tests, no accessibility (axe) tests.
- E2E suite is 3 happy paths only, and skipped without a running server.
