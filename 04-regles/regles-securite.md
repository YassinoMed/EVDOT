# Règles de sécurité (check systématique)
1. Toute route est **fermée par défaut** (`FallbackPolicy` = utilisateur authentifié) ; l'anonyme est explicite (`AllowAnonymous`).
2. Aucune confiance aux entrées : validation serveur, longueurs bornées, pas de `Include` pilotable par le client.
3. Pas d'identifiant utilisateur dans le corps de requête : toujours dérivé du jeton (`sub`).
4. Messages d'erreur d'authentification génériques.
5. Jetons et mots de passe jamais journalisés.
6. Rate limiting sur `/api/auth/*` ; lockout actif.
7. Cookies : `HttpOnly`, `Secure`, `SameSite`.
8. Dépendances : `dotnet list package --vulnerable` propre.
9. Tests négatifs obligatoires : sans jeton → 401, mauvais rôle → 403, ressource d'autrui → 404.
