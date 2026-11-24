# Backlog (ordre d'exécution)
Format : `ID · Story · Règles/Exigences · Preuve`. Cocher dans `08-resultats/progression.md`.

## Epic E0 — Fondations
- E0-1 Solution + projets + références + CPM · verify vert
- E0-2 Analyzers, `.editorconfig`, `global.json` · build strict
- E0-3 Docker Compose DB + secrets · connexion testée
- E0-4 Tests d'architecture · règles de `04-regles/tests-architecture.md`

## Epic E1 — Domaine & données
- E1-1 Entités + invariants (R2, R3, R6, R7) · tests unitaires
- E1-2 `AppDbContext`, configs, index unique ISBN (R4), FK Restrict (R5) · tests intégration
- E1-3 Migration initiale + seed (10/5/30/3 comptes) · test de comptage
- E1-4 Erreurs métier + `Result<T>` + `IExceptionHandler` ProblemDetails · test format

## Epic E2 — Catalogue
- E2-1 `GET /api/livres` (pagination, recherche titre/auteur, filtre catégorie, tri)
- E2-2 `GET /api/livres/{id}`
- E2-3 CRUD livres (201+Location, 204, 409 ISBN)
- E2-4 CRUD auteurs & catégories (R5 → 409)
- E2-5 OpenAPI + Scalar, snapshot

## Epic E3 — Emprunts
- E3-1 `POST /api/emprunts` (R1, R2, R3) + concurrence
- E3-2 `GET /api/emprunts/moi`
- E3-3 `POST /api/emprunts/{id}/retour` (R7)
- E3-4 `GET /api/emprunts?enRetard=true` (R8)

## Epic E4 — Auth
- E4-1 Identity + rôles + politique mot de passe + lockout
- E4-2 Inscription / connexion / moi
- E4-3 Refresh rotatif + déconnexion (ADR 0004)
- E4-4 JwtBearer strict + politiques + application sur endpoints
- E4-5 Contrôle de propriété des emprunts
- E4-6 Rate limiting `/api/auth/*`
- E4-7 Admin utilisateurs (liste, rôle, désactivation)
- E4-8 Matrice d'autorisation complète

## Epic E5 — Blazor
- E5-1 Hôte + BFF (login/logout/user + proxy) 
- E5-2 `AuthenticationStateProvider` + `CascadingAuthenticationState` + redirection returnUrl
- E5-3 Layout + `NavMenu` par rôle
- E5-4 Accueil, Catalogue, Détail
- E5-5 Connexion / Inscription (`EditForm`)
- E5-6 Mes emprunts (alerte retard)
- E5-7 Gestion catalogue (CRUD + confirmation)
- E5-8 Suivi emprunts (filtre retard, retour)
- E5-9 Administration
- E5-10 Expiration/refresh gérés proprement

## Epic E6 — Durcissement
- E6-1 Serilog + OpenTelemetry + health checks
- E6-2 Perf EF (projections, index, cache)
- E6-3 En-têtes sécurité + CSP
- E6-4 E2E Playwright
- E6-5 Livrables : justification stockage jeton, doc, rétro

## Bonus (après gate 4)
- B1 Confirmation e-mail · B2 OAuth GitHub/Google · B3 Archivage logique des livres (ADR 0009 B) · B4 Mutation testing du domaine
