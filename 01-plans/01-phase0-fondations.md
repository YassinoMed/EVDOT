# Phase 0 — Fondations
**Objectif** : socle reproductible, strict et automatisé avant la première ligne métier.

## Tâches
- [ ] `dotnet new sln -n MediaLib` (le format `.slnx` est le défaut récent ; l'énoncé cite `MediaLib.sln`, vérifier ce qui est accepté)
- [ ] Projets : `MediaLib.Api`, `MediaLib.Shared`, `MediaLib.Web` (+ `MediaLib.Web.Client`), `MediaLib.Domain`, `MediaLib.Application`, `MediaLib.Infrastructure`, projets de tests (voir `07-dev/structure-cible.md`)
- [ ] `Directory.Build.props` (nullable, warnaserror, analyzers) et `Directory.Packages.props` (Central Package Management)
- [ ] `.editorconfig`, `global.json` (SDK épinglé), `.gitignore`
- [ ] Chaîne de connexion dans `appsettings.Development.json` ; secrets via `dotnet user-secrets`
- [ ] CORS : inutile si BFF same-origin (ADR 0005) ; sinon policy nommée sur l'origine Blazor
- [ ] Docker Compose (SQL Server ou Postgres) pour dev et tests d'intégration ; SQLite possible en dev
- [ ] `verify.sh` / `verify.ps1`
- [ ] Tests d'architecture (règles de dépendances) dès le jour 1

## Gate de sortie
`dotnet build -warnaserror && dotnet test` verts, tests d'architecture inclus.
