# Phase 3 — Blazor
- [ ] `MediaLib.Web` (hôte serveur) + `MediaLib.Web.Client` (WASM), rendu **Auto** (ADR 0005/0006)
- [ ] BFF : endpoints `/bff/login|logout|user`, cookie HttpOnly+Secure+SameSite, proxy `/api/*` qui attache le jeton côté serveur
- [ ] `AuthenticationStateProvider` custom (claims depuis `/bff/user`, `PersistentComponentState` pour transmettre l'état serveur → WASM)
- [ ] `CascadingAuthenticationState`, `AuthorizeView`, `[Authorize(Roles=...)]`, `RedirectToLogin` avec `returnUrl`
- [ ] Clients API typés (`ILivresApi`, …) sur DTO `Shared` uniquement
- [ ] Pages : Accueil, Catalogue, Détail, Connexion/Inscription (`EditForm` + `DataAnnotationsValidator`), Mes emprunts, Gestion catalogue, Suivi emprunts, Administration
- [ ] Expiration : refresh transparent côté BFF ; sinon déconnexion propre + message
- [ ] Erreurs UI : `ProblemDetails` → messages de formulaire (`ValidationMessageStore`)
- [ ] Rédiger `08-resultats/justification-stockage-jeton.md` (XSS, CSRF)

## Gate de sortie
Tests bUnit sur composants clés + parcours Playwright : visiteur → inscription → emprunt → retour par bibliothécaire.
