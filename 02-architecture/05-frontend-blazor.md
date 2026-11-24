# Frontend Blazor

## Modèle de rendu
Blazor Web App, mode **Auto** : première charge en Server, bascule WASM ensuite. Composants interactifs dans `MediaLib.Web.Client`. Pages de gestion lourdes : `InteractiveWebAssembly` ou `InteractiveAuto` selon besoin ; pages publiques catalogue : SSR + streaming rendering possible pour le SEO (ADR 0006).

## Flux d'auth (BFF)
```mermaid
sequenceDiagram
  participant B as Navigateur
  participant W as MediaLib.Web (BFF)
  participant A as MediaLib.Api
  B->>W: POST /bff/login (identifiants)
  W->>A: POST /api/auth/connexion
  A-->>W: access + refresh
  W-->>B: Set-Cookie (HttpOnly) — jetons stockés côté serveur
  B->>W: GET /api/livres (cookie)
  W->>A: GET /api/livres (Bearer, refresh auto si expiré)
  A-->>W: 200
  W-->>B: 200
```

## Auth état client
- `PersistentAuthenticationStateProvider` (WASM) lit un `UserInfo` sérialisé via `PersistentComponentState` ; serveur : `ServerAuthenticationStateProvider` revalidant périodiquement.
- `CascadingAuthenticationState` à la racine ; `AuthorizeView Roles="..."` pour le menu ; `[Authorize(Roles = "Bibliothecaire,Admin")]` sur les pages ; `RedirectToLogin` ajoute `?returnUrl=`.

## Organisation
```
Web.Client/
  Auth/            # provider, RedirectToLogin
  Api/             # clients typés (HttpClient + DTO Shared)
  Pages/           # Catalogue, Detail, MesEmprunts, ...
  Pages/Gestion/   # Livres, Auteurs, Categories, Emprunts
  Pages/Admin/
  Components/      # Pagination, Confirmation, ErreurProblem, ...
```

## Règles UI
- Formulaires : `EditForm` + `DataAnnotationsValidator` + `ValidationSummary`; erreurs serveur 400/409 mappées sur `ValidationMessageStore`.
- États explicites : chargement / vide / erreur / succès pour chaque liste.
- Suppression : composant `Confirmation` modal obligatoire.
- Accessibilité : labels associés, focus géré, contrastes ; tests axe dans Playwright.
- Pas de logique métier dupliquée : l'UI affiche, le serveur décide.
