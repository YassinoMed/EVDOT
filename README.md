# MediaLib — Dossier de pilotage (.NET 10 · Web API + Blazor)

Dossier de référence pour développer MediaLib avec une approche **spec-driven + agent-assisted**, pensée pour des profils experts.
Tout ce qui décide, contraint ou prouve le travail est écrit, versionné et vérifiable.

| Dossier | Rôle | Question à laquelle il répond |
|---|---|---|
| `AGENTS.md` | Règles racine lues par tout agent IA / dev | « Comment travaille-t-on ici ? » |
| `01-plans/` | Plan maître + plans par phase | « Quoi, dans quel ordre ? » |
| `02-architecture/` | C4, domaine, contrat API, sécurité, front | « Comment est-ce construit ? » |
| `03-decisions/` | ADR (Architecture Decision Records) | « Pourquoi ce choix ? » |
| `04-regles/` | Standards, Git, tests, DoD, sécurité | « Qu'est-ce qui est interdit / obligatoire ? » |
| `05-prompts/` | Bibliothèque de prompts versionnés | « Comment je délègue à l'IA ? » |
| `06-loops/` | Boucles itératives (feature, TDD, review, sécurité) | « Comment j'itère jusqu'à "done" ? » |
| `07-dev/` | Backlog, arbre cible, fichiers de config, commandes | « Par où je commence concrètement ? » |
| `08-resultats/` | Journal, métriques, rapports, rétro, livrables | « Qu'est-ce qui est prouvé ? » |

## Démarrage rapide
1. Copier ce dossier dans le dépôt sous `docs/` (garder `AGENTS.md` à la racine du dépôt).
2. Lire `01-plans/00-plan-maitre.md` puis `03-decisions/` (ADR 0001 à 0010).
3. Créer la solution avec `07-dev/commandes.md` et copier `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`.
4. Lancer la boucle `06-loops/loop-feature.md` sur la première story du `07-dev/backlog.md`.
5. À chaque story terminée : mettre à jour `08-resultats/progression.md` et, si un choix est structurant, ajouter un ADR.

## Principe directeur
> **Une story = un plan court → des tests rouges → du code minimal → une vérification automatique → une trace écrite.**

## Note de version
Les versions de paquets et options .NET 10 citées sont à **vérifier au moment de l'installation** (`dotnet package search`, notes de version officielles) : elles évoluent plus vite que ce dossier.
# EVDOT
