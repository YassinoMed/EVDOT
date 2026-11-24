# Audit initial — MediaLib
Date : 2026-11-24

## 1. État du projet

| Élément | État | Détail |
|---|---|---|
| Dossier de conception | ✅ Complet | `docs/` (AGENTS.md, plans, architecture, ADR, règles, prompts, boucles, dev, résultats) |
| Code source | ❌ Absent | Aucun fichier `.cs`, aucun projet, aucune solution |
| Dépôt Git | ❌ Absent | `git status` → "ni ceci ni aucun de ses répertoires parents n'est un dépôt git" |
| Solution .NET | ❌ Absente | Aucun `.sln`, aucun `.csproj` |
| global.json | ❌ Absent | Pas de verrouillage de SDK |

## 2. État Git

- **Aucun dépôt git n'existe.** À initialiser à la racine.
- Branche par défaut à créer : `main`.
- Pas d'historique, pas de branche de feature, pas de tag.

## 3. Environnement

| Outil | Version installée | Requis par le spec | Statut |
|---|---|---|---|
| .NET SDK | 7.0.317 | .NET 10 (`net10.0` dans `Directory.Build.props`) | ❌ **BLOQUANT** |
| Docker | 29.5.2 | Docker Compose pour SQL Server (Testcontainers) | ✅ Disponible |
| Node / npm | — | Playwright (E2E) | À vérifier |
| git | — | Obligatoire | À vérifier |

### Blocage identifié : SDK .NET

Le fichier `07-dev/Directory.Build.props` déclare `<TargetFramework>net10.0</TargetFramework>`. Le SDK installé est 7.0.317. Il est impossible de compiler, restaurer ou tester avec ce SDK.

**Action requise :** Installer .NET 10 SDK (ou ajuster le `TargetFramework` si .NET 10 n'est pas disponible, avec ADR justificative — mais le spec dit .NET 10, donc installation préférée).

`dotnet list package --vulnerable` ne pourra pas s'exécuter tant que le build n'est pas possible.

## 4. Backlog et stories

Toutes les stories sont identifiées dans `07-dev/backlog.md` :

| Epic | Stories | Statut |
|---|---|---|
| E0 — Fondations | E0-1, E0-2, E0-3, E0-4 | ⬜ À faire |
| E1 — Domaine & données | E1-1 à E1-4 | ⬜ À faire |
| E2 — Catalogue | E2-1 à E2-5 | ⬜ À faire |
| E3 — Emprunts | E3-1 à E3-4 | ⬜ À faire |
| E4 — Auth | E4-1 à E4-8 | ⬜ À faire |
| E5 — Blazor | E5-1 à E5-10 | ⬜ À faire |
| E6 — Durcissement | E6-1 à E6-5 | ⬜ À faire |
| Bonus | B1 à B4 | ⬜ Après Gate 4 |

**Total : 30 stories obligatoires + 4 bonus.**

## 5. Dépendances entre stories (logique)

```
E0-1 (solution) → E0-2 (analyzers) → E0-3 (Docker/secrets) → E0-4 (tests archi)
E0-1 → E1-1 (entités) → E1-2 (DbContext) → E1-3 (migration+seed) → E1-4 (Result<T>)
E1-2 → E2-1 … E2-5 (endpoints catalogue)
E1-2 → E3-1 … E3-4 (endpoints emprunts)
E1-2 → E4-1 … E4-8 (auth)
E2-5 (DTO figés) → E5-1 … E5-10 (Blazor)
Tout → E6-1 … E6-5 (durcissement)
```

## 6. Risques identifiés

| Risque | Gravité | Détail |
|---|---|---|
| SDK .NET 10 non installé | Critique | Impossible de build/test sans .NET 10 |
| Aucun code écrit | Élevé | Tout le projet est à construire |
| Concurrence sur `NombreDisponibles` | Élevé | R2 + transaction + jeton de concurrence |
| ADR 0009/0010 en statut "Proposé" | Moyen | À trancher avant implémentation concernée |
| Scalar / Serilog / OpenTelemetry versions non résolues | Moyen | `*-REMPLACER` dans Directory.Packages.props |
| Testcontainers SQL Server | Moyen | Docker requis en local et CI |
| Blazor Auto dual-rendu | Moyen | Composants doivent fonctionner Server + WASM |

## 7. Incohérences documentaires

Aucune incohérence majeure détectée entre les documents lus. Les ADR 0009 et 0010 sont "Proposés" (non acceptés) — ils doivent être évalués avant d'implémenter la suppression de livre et la désactivation de compte.

## 8. Prérequis manquants

1. .NET 10 SDK installé et opérationnel
2. Dépôt Git initialisé (`git init`, branche `main`)
3. Versions de packages tiers résolues (Scalar, Serilog, OpenTelemetry, Yarp, Testcontainers, xunit, Shouldly, bunit, Playwright, NetArchTest, Respawn)
4. `global.json` pour verrouiller le SDK
5. `.editorconfig`

## 9. Décisions à clarifier

1. **SDK .NET 10 :** installer ou ajuster le target framework ? (Recommandé : installer .NET 10)
2. **ADR 0009 :** refuser suppression (409) ou archivage logique ? → Choisir A (refuser) à minima, documenter.
3. **ADR 0010 :** Lockout Identity natif ou drapeau `Actif` ? → Choisir A (Lockout) à minima.
4. **ISBN :** validation du chiffre de contrôle ou format seulement ? → Format seulement (bonus si chiffre de contrôle).
5. **Base de tests :** SQLite en dev local, SQL Server via Testcontainers pour les tests d'intégration (ADR 0007).

## 10. Plan d'exécution (sommaire)

Voir `08-resultats/plan-execution.md`.

Ordre : E0 → E1 → E2 → E3 → E4 → E5 → E6, avec gates après chaque phase.

---
*Cet audit sera mis à jour à chaque phase validée.*