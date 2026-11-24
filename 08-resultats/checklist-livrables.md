# Conformité à l'énoncé
## Architecture & mise en place
- [ ] Solution avec Api, Shared, Web (au minimum) ; références configurées
- [ ] Blazor n'utilise que les DTO de Shared (test d'architecture)
- [ ] Connexion DB dans `appsettings.Development.json` ; CORS si nécessaire
## API
- [ ] DbContext Identity + seed (10 auteurs, 5 catégories, 30 livres, 3 comptes)
- [ ] Tous les endpoints du tableau 1.2, codes 200/201+Location/204/400/401/403/404/409
- [ ] Validation des DTO ; services `ILivreService`, `IEmpruntService`
- [ ] OpenAPI (`AddOpenApi`/`MapOpenApi`) + Scalar/Swagger ; nom, résumé, réponses par endpoint
- [ ] Règles de gestion : 5 emprunts max · dispo · 21 jours · ISBN unique/valide · suppression auteur/catégorie liés refusée
## Auth
- [ ] Identity + rôles Membre/Bibliothecaire/Admin
- [ ] inscription, connexion (JWT + refresh), refresh, déconnexion (révocation), moi
- [ ] Mot de passe 8+/majuscule/chiffre ; lockout après 5 échecs
- [ ] JwtBearer (émetteur, audience, signature, expiration)
- [ ] Politiques PeutGererCatalogue, PeutEmprunter, EstAdmin
- [ ] Propriété des ressources (emprunts) ; rate limiting auth
- [ ] (Bonus) e-mail / OAuth
## Blazor
- [ ] Mode Auto ou WASM ; NavMenu par rôle ; HttpClient vers l'API
- [ ] AuthenticationStateProvider custom ; stockage du jeton justifié (XSS/CSRF)
- [ ] AuthorizeView, [Authorize(Roles)], CascadingAuthenticationState
- [ ] Redirection login + retour à la page demandée ; gestion expiration jeton
- [ ] Pages : Accueil, Catalogue, Détail, Connexion/Inscription, Mes emprunts, Gestion catalogue, Suivi emprunts, Administration
## Qualité
- [ ] Tests (domaine, intégration, autorisation, composants, E2E)
- [ ] Solution multi-projets organisée ; ADR à jour ; `verify.sh` vert
