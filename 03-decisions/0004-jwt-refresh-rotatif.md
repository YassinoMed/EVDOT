# ADR 0004 — JWT court + refresh token rotatif
- **Statut** : Accepté
## Contexte
Énoncé : access JWT ~15 min + refresh token + révocation à la déconnexion.
## Décision
Access JWT 15 min ; refresh opaque 256 bits, **haché** en base, rotatif, famille + détection de réutilisation ; révocation à la déconnexion et à la désactivation.
## Alternatives rejetées
Refresh en JWT (non révocable simplement) · refresh en clair en base (fuite DB = compromission).
## Vérification
Tests : rotation, réutilisation ⇒ famille révoquée, expiration, déconnexion.
