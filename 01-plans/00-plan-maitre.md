# Plan maître

## Objectif
Livrer MediaLib (API + Blazor + auth par rôles) respectant 100 % des règles de gestion et des exigences de l'énoncé, avec une architecture défendable devant des experts.

## Phases
| # | Phase | Livrable clé | Sortie (gate) |
|---|---|---|---|
| 0 | Fondations | Solution, CPM, analyzers, vérification locale, conteneur DB | `verify.sh` vert sur solution vide |
| 1 | API données | Domaine, EF Core, seed, endpoints catalogue/emprunts | Tests domaine + intégration verts, OpenAPI complet |
| 2 | Auth | Identity, JWT, refresh rotatif, politiques, rate limiting | Matrice d'autorisation testée (rôle × endpoint) |
| 3 | Blazor | BFF + Auto, pages, `AuthenticationStateProvider`, guards | Parcours E2E nominal passant |
| 4 | Durcissement | Observabilité, perf, sécurité, doc, soutenance | Checklist livrables 100 % cochée |

## Chemin critique
Domaine → persistance → services emprunts → auth → BFF → pages protégées.
Les DTO (`MediaLib.Shared`) sont figés **avant** de démarrer Blazor.

## Risques majeurs
| Risque | Probabilité | Impact | Parade |
|---|---|---|---|
| Concurrence sur `NombreDisponibles` (double emprunt) | Haute | Haut | Jeton de concurrence + transaction + test parallèle |
| Fuite de jeton côté navigateur | Moyenne | Haut | BFF cookie HttpOnly (ADR 0005) |
| Dérive entre OpenAPI et DTO | Moyenne | Moyen | Test de snapshot OpenAPI |
| Seed non déterministe | Moyenne | Faible | Seed via `HasData` + valeurs fixes |
| Dépassement de périmètre | Haute | Moyen | Bonus (e-mail, OAuth) seulement après gate 4 |

## Cadence
Itérations courtes (une story par boucle). Revue du plan à chaque fin de phase ; écarts consignés dans `08-resultats/journal.md`.

## Détail
`01-phase0-fondations.md` · `02-phase1-api.md` · `03-phase2-auth.md` · `04-phase3-blazor.md` · `05-phase4-durcissement.md`
