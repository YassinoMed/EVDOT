# Vue d'ensemble

## Style retenu
**Monolithe modulaire, Clean Architecture allégée, tranches verticales (vertical slices) pour les endpoints.** Pas de MediatR : handlers/services explicites (ADR 0002, 0003).

## C4 — Conteneurs
```mermaid
flowchart LR
  U[Navigateur] -->|HTTPS + cookie HttpOnly| WEB[MediaLib.Web<br/>Blazor Web App + BFF]
  WEB -->|Bearer JWT, serveur à serveur| API[MediaLib.Api<br/>Minimal APIs]
  API --> DB[(SQL Server / SQLite)]
  WEB -. WASM .-> CLIENT[MediaLib.Web.Client]
  CLIENT -->|/api/* via BFF| WEB
  API --> OTEL[(OpenTelemetry collector)]
```

## Couches et dépendances (sens autorisé →)
```mermaid
flowchart TD
  Api --> Application
  Api --> Shared
  Infrastructure --> Application
  Application --> Domain
  Web --> Shared
  WebClient[Web.Client] --> Shared
  Infrastructure --> Domain
```
Interdits (vérifiés par tests d'architecture) :
- `Domain` ne dépend de rien (sauf BCL). Pas d'EF, pas d'Identity.
- `Shared` ne dépend de rien (DTO purs + attributs de validation).
- `Web`/`Web.Client` ne référencent ni `Api`, ni `Infrastructure`, ni `Domain`.
- `Api` ne référence pas `Infrastructure` directement hors composition root.

## Choix d'organisation du code API
```
Api/Features/Livres/{ListerLivres,ObtenirLivre,CreerLivre,...}.cs   # 1 fichier = endpoint + handler + mapping
Api/Features/Emprunts/...
Api/Features/Auth/...
Api/Infrastructure/{ErrorHandling,OpenApi,RateLimiting,Auth}
```
Le domaine porte les invariants ; l'application orchestre (transactions, ports) ; l'infrastructure implémente EF Core, Identity, horloge, hachage.

## Principes transverses
- `TimeProvider` injecté (pas de `DateTime.UtcNow` direct) → tests déterministes.
- Résultats d'opération : type `Result<T>` + erreurs typées → traduits en `ProblemDetails` à la frontière HTTP.
- `CancellationToken` propagé partout.
- Projections vers DTO au niveau requête (pas d'entités exposées).
