# ADR 0001 — Monolithe modulaire + Clean Architecture allégée
- **Statut** : Accepté
## Contexte
Domaine petit mais règles de gestion strictes ; énoncé exige 3 projets minimum ; public expert.
## Options
1. Trois projets seulement (Api/Shared/Web) — simple, mais domaine couplé à EF.
2. Microservices — surdimensionné.
3. Monolithe modulaire avec couches Domain/Application/Infrastructure — testabilité et frontières claires.
## Décision
Option 3, en **ajoutant** des projets au minimum imposé (l'énoncé dit « au minimum »).
## Conséquences
+ Domaine testable sans base · + règles de dépendances vérifiables · − plus de projets à maintenir.
## Vérification
Tests d'architecture (NetArchTest / ArchUnitNET) dans `MediaLib.ArchTests`.
