---
titre: Contrat API de MediaLib
audience: personnel
type: technique
mots-cles: API, endpoints, ProblemDetails, REST, authentification, codes
source-ui: /
---

# Contrat API de MediaLib

## Style

API HTTP **Minimal** organisée en tranches verticales (`/api/...`), documentation
OpenAPI/Scalar en développement. Toutes les erreurs suivent le format
**ProblemDetails (RFC 9457)** avec un code métier (`code`) et un `traceId`.

## Familles d'endpoints

| Famille | Exemples | Accès |
|---|---|---|
| Livres | `GET /api/livres`, `POST /api/livres`, couverture | public en lecture, personnel en écriture |
| Auteurs / Catégories | CRUD | idem |
| Emprunts | `POST /api/emprunts`, `/{id}/retour`, `/{id}/prolonger` | membres |
| Réservations | `POST /api/reservations`, annulation | membres |
| Amendes | `GET /api/amendes`, `/{id}/payer`, `/{id}/annuler` | membre / personnel |
| Avis | publication, modération | membre / personnel |
| Exemplaires | CRUD par livre | personnel |
| Auth | `/api/auth/inscription`, `/connexion`, `/refresh` | public (rate limité) |
| Compte | 2FA, mot de passe | authentifié |
| Admin | utilisateurs, rôles, sauvegardes | Admin |
| Assistant | `/api/assistant/messages` | authentifié, 20/min |

## Codes utilisés

200 · 201 (+ Location) · 204 · 400 · 401 · 403 · 404 · 409 · 429 · 503
(assistant indisponible) · 500 générique. La politique par défaut exige une
authentification : tout endpoint non explicitement public est protégé.

## Frontière du navigateur

Le navigateur ne parle **jamais** à l'API avec un jeton : il passe par le **BFF**
(cookie `__Host-` HttpOnly + anti-CSRF), qui injecte le jeton côté serveur. C'est
le socle de sécurité de l'architecture.
