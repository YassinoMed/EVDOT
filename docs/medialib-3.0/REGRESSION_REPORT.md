# REGRESSION_REPORT — MediaLib 3.0

**Date :** 2026-12-13 · Référence de régression = baseline Phase 0.

## 1. Baseline de référence (13 déc. 2026)

| Contrôle | Résultat |
|---|---|
| `dotnet build -warnaserror` | **0 erreur / 0 avertissement** |
| Tests unitaires Domain | 18 verts |
| Tests Application | 149 verts |
| Tests Web (bUnit) | 65 verts |
| Tests intégration API | 24 verts |
| ArchTests | 11 verts |
| E2E Playwright | 6 ignorés (gated `E2E_BASE_URL`) — dont 1 test d'erreurs console WASM |
| `dotnet format --verify-no-changes` | propre |
| Scan `--vulnerable --include-transitive` | **vide** (ADR 0015 : packages 10.0.16) |
| **Total** | **267 verts · 0 échec · 6 ignorés** |

## 2. Fonctionnalités existantes à réexécuter avant livraison (Phase 7/9)

Catalogue (recherche, filtres, pagination), circulation (emprunt/retour/prolongation), réservations FIFO, amendes, favoris/avis modérés, notifications, auth (connexion, refresh avec réutilisation détectée, 2FA, verrouillage), admin (rôles, activation, sauvegardes), audit, assistant RAG (question, citations, isolation, 503, quotas, admin métriques/réindexation), BFF (csrf/login/logout/user, proxy).

## 3. Défauts corrigés récemment (à couvrir par régression permanente)

1. Doublon de favori sous concurrence (500 → 409) — `EfUnitOfWork` traduit les violations d'unicité.
2. Rangs de file de réservation dupliqués (départage par Id) — `ReservationService.CalculerRang`.
3. Import du module JS page-relatif en rendu Auto (connexion) — `BffBrowserClient` via `ToAbsoluteUri`.

Chacun dispose d'un test nommé vert ; aucun ne doit régresser.

## 4. Règle

Tout échec nouveau lors des phases 2–9 est **enquêté et documenté ici** (jamais masqué) : cause, correctif ou justification BLOCKED. La baseline ne peut que croître : cible finale ≥ 267 verts + tests des 4 modules 3.0.
