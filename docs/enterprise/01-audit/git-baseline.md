# Git Baseline — Phase 0 (read-only)

**Date:** 2026-12-12 · **Auditor:** Phase 0, LOOP MASTER · **Mode:** read-only, no commit, no push

## 1. Branch and HEAD

- Current branch: `main` (HEAD `09a9eba` — "chore(e1): consolidation config build/CI ...")
- Other local branch: `feature/medialib-completion` (exists, not checked out)
- Remote: **none configured** (`git remote -v` empty) → no push possible by accident
- Tags: none. Stash: none.

## 2. Working-tree state at audit start (recorded verbatim)

```
 M .DS_Store          (modified, tracked — macOS metadata, not touched)
?? docs/              (untracked — contains docs/frontend/*.md from a previous audit run)
```

- No staged changes. No unmerged paths. No deleted files.
- Untracked files under `docs/`: `frontend/api-integration-matrix.md`, `frontend/architecture.md`, `frontend/audit.md`, `frontend/frontend-inventory.md`, `frontend/implementation-plan.md`, `frontend/phase-tracker.md`, `frontend/risk-register.md`, `frontend/security-audit.md`.
- `TestResults/results.trx` is untracked build output (ignored or untracked — preserved as-is).

## 3. Recent history (last 10 commits)

```
09a9eba chore(e1): consolidation config build/CI (NoWarn CA1000, CPM, CI GitHub, contrat API et modèle domaine à jour)
745808e docs(e5): ADR 0012 (fonctionnalités étendues), script e2e, journal et progression mis à jour
c286f71 fix(e3): ordre SQLite sans DateTimeOffset, recherche ISBN traduisible, tri file d'attente par Id
836ee64 test(e4): tests E2E Playwright (gated E2E_BASE_URL) et tests bUnit des composants
dd55a96 feat(e3): interface Blazor des nouvelles fonctionnalités — réservations, favoris, amendes, notifications, statistiques, tableau de bord, inventaire, modération d'avis, audit, maintenance, 2FA, thème sombre, upload de couverture, import/export CSV
c3a10b3 feat(e2): fonctionnalités étendues côté backend — réservations, prolongations, notifications, amendes, favoris, avis modérés, inventaire, stats, recommandations, CSV/PDF, audit, 2FA TOTP, HIBP, sauvegardes, OpenTelemetry, pagination serveur, FTS5, couvertures
f309f90 fix(e0): namespace Dto pour les fichiers pré-existants du frontend
6865510 chore(e0): supprimer les DTO en double (racine vs dossier Dto/)
8d47759 feat(e0): phase 0 complète — solution, projets, build, tests d'architecture
4bec02d feat(e0): structure de solution MediaLib avec 13 projets et CPM
```

## 4. Protection rules applied during this phase

- No `git reset`, `git clean`, `git restore`, no checkout of any file.
- No commit, no push (also impossible: no remote).
- `.DS_Store` modification and untracked `docs/` left exactly as found.
- Files that must not be modified without explicit approval: everything under `src/`, `tests/`, tracked root configs. This phase wrote **only** new files under `docs/enterprise/`.

## 5. Mid-audit drift (recorded honestly — the tree changed while Phase 0 was running)

Between the initial `git status` (§2) and the end of Phase 0, **another process modified the working tree** (not this audit — this audit only created new files under `docs/enterprise/`):

Modified tracked files that appeared during the audit:
`03-decisions/README.md`, `launch-frontend.sh`, `src/MediaLib.Domain/Errors/ErreursMetier.cs` (+48 lines),
`src/MediaLib.Web.Client/MainLayout.razor`, `NavMenu.razor`, `Pages/Accueil.razor`, `wwwroot/css/app.css` (+1201),
`src/MediaLib.Web/Bff/BffProxy.cs`, `src/MediaLib.Web/Components/App.razor`, and `src/MediaLib.Api/medialib.db`.

New untracked files that appeared during the audit (apparent start of AI/motion work by another process):
`03-decisions/0013-cinematic-motion-stack.md`, `08-resultats/rapport-tests-unitaires-crud.md`,
`src/MediaLib.Domain/Entities/Assistant*.cs` (6 files), `src/MediaLib.Shared/Dto/AssistantDto.cs`,
`src/MediaLib.Web.Client/wwwroot/js/motion.js`, `wwwroot/lib/gsap/*`, `wwwroot/lib/lenis/*`,
`tests/MediaLib.Application.Tests/*CrudTests.cs` (10 files) + `Fakes/DonneesEssai.cs`.

- None of these were created, modified, stashed, or reverted by this audit. They are preserved as-is.
- File contents cited in the other audit reports were read at audit time; files listed above changed after some reads — re-verify before editing them in later phases.
- `src/MediaLib.Api/medialib.db` (a tracked dev SQLite file) shows as modified because the **required baseline `dotnet test` run** boots the API against SQLite in the Api content root (the repo's own integration-test bootstrap). No destructive database operation was performed; the file was not reset or restored, per the protection rules.

## 6. End-of-Phase-0 state

- HEAD still `09a9eba` on `main`; no commit, no push, no remote.
- Re-run baseline at end of Phase 0 (with the concurrent changes present): `dotnet build -warnaserror` → **0/0**; `dotnet test --no-build` → **152 passed / 0 failed / 3 skipped** (see `test-baseline.md` §5).
- This audit's additions: only new files under `docs/enterprise/` (20 files).
