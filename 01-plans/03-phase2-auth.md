# Phase 2 — Authentification & autorisation
- [ ] Identity : mot de passe (8 car., majuscule, chiffre), lockout après 5 échecs
- [ ] Rôles `Membre`, `Bibliothecaire`, `Admin` seedés
- [ ] `/api/auth/{inscription,connexion,refresh,deconnexion,moi}`
- [ ] Access token JWT 15 min ; refresh token **opaque, haché en base, rotatif**, détection de réutilisation (ADR 0004)
- [ ] `AddJwtBearer` : issuer, audience, signature, lifetime, `ClockSkew` réduit
- [ ] Politiques : `PeutGererCatalogue`, `PeutEmprunter`, `EstAdmin` ; `RequireAuthorization` par groupe
- [ ] Propriété des ressources : un membre n'accède qu'à ses emprunts (404 préféré à 403)
- [ ] `AddRateLimiter` sur `/api/auth/*` (par IP + par identifiant)
- [ ] Admin : liste utilisateurs, attribution de rôles, désactivation (révoque les refresh tokens)
- [ ] Bonus (après gate) : confirmation e-mail, OAuth GitHub/Google

## Gate de sortie
Matrice d'autorisation rôle × endpoint (test paramétré) 100 % verte ; tests de rotation/réutilisation du refresh token.
