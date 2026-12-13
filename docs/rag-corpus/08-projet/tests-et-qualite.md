---
titre: Tests et qualité du projet
audience: personnel
type: technique
mots-cles: tests, qualité, TDD, architecture, couverture, E2E
source-ui: /
---

# Tests et qualité du projet

## Les familles de tests

| Projet de tests | Ce qu'il vérifie |
|---|---|
| `MediaLib.Domain.Tests` | Règles métier R1 à R8+ (limites d'emprunt, dates, ISBN, stock…) |
| `MediaLib.Application.Tests` | Services (auth, rotation de jetons, amendes, réservations…) avec faux |
| `MediaLib.Api.IntegrationTests` | L'API réelle sur SQLite (démarrage, endpoints, **courses de concurrence**) |
| `MediaLib.ArchTests` | Les dépendances interdites entre couches |
| `MediaLib.Web.Tests` | Composants Blazor (bUnit) |
| `MediaLib.E2E` | Parcours navigateur complets (Playwright, sur serveur démarré) |

## La commande de vérification

`07-dev/verify.sh` enchaîne : restauration, **build strict** (tout avertissement =
erreur), format vérifié, tests, et **scan des dépendances vulnérables** (le scan
doit être vide). Le CI GitHub rejoue la même chaîne à chaque proposition.

## Règles de qualité du projet

1. Chaque règle de gestion a **au moins un test qui la nomme**.
2. Un correctif passe d'abord par un test qui échoue, puis par le correctif.
3. Jamais désactiver un test ou un avertissement « pour faire passer ».
4. Les courses de concurrence (dernier exemplaire, file FIFO, doublons) sont
   testées en conditions réelles — deux bugs réels y ont été détectés et corrigés.

## Où regarder

- `07-dev/backlog.md` : stories et état.
- `08-resultats/progression.md` et `journal.md` : historique et décisions.
- `docs/enterprise/` : audit, architecture cible et feuille de route.
