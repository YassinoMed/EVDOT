---
titre: Architecture du projet MediaLib
audience: personnel
type: technique
mots-cles: architecture, clean architecture, Blazor, .NET 10, monolithe modulaire
source-ui: /
---

# Architecture du projet MediaLib

## En une phrase

Une **médiathèque numérique** en .NET 10 : API Minimal, base SQL (SQLite en dev,
SQL Server en production), interface **Blazor** hybride, assistant IA en RAG.

## Découpage en couches (Clean Architecture)

| Projet | Rôle | Peut dépendre de |
|---|---|---|
| `MediaLib.Domain` | Entités, règles métier, erreurs typées (`Resultat<T>`) | rien |
| `MediaLib.Shared` | DTO et contrats partagés (seul contrat du client) | rien |
| `MediaLib.Application` | Services applicatifs, ports (repositories, horloge, IA…) | Domain, Shared |
| `MediaLib.Infrastructure` | EF Core, Identity, JWT, fournisseurs IA, stockage | Application, Domain |
| `MediaLib.Api` | Endpoints HTTP (tranches verticales), auth, quotas | Application, Infrastructure |
| `MediaLib.Web` | Hôte Blazor + **BFF** (cookie sécurisé, anti-CSRF, proxy) | Shared, Client |
| `MediaLib.Web.Client` | Interface Blazor WebAssembly | **Shared uniquement** |

## Garde-fous automatisés

Des **tests d'architecture** (NetArchTest) bloquent au build toute dépendance
interdite (le client vers l'API ou les entités, l'application vers EF Core…).
Le build est strict : **tout avertissement est une erreur**.

## Choix documentés

Chaque décision structurante a son **ADR** (`03-decisions/0001` à `0015`) :
monolithe modulaire, tranches verticales sans MediatR, JWT + rotation de jetons,
BFF à cookie HttpOnly, Blazor Auto, bootstrap EF par fournisseur, assistant RAG
hybride, mise à jour de sécurité des packages.
