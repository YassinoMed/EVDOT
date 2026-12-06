# ADR 0010 — Désactivation de compte
- **Statut** : Accepté
## Question
Comment distinguer le verrouillage anti-brute-force de la désactivation administrative ?
## Décision
`IdentityUser.LockoutEnd` reste réservé au verrouillage temporaire après cinq échecs pendant quinze minutes. Le drapeau métier `Actif` matérialise la désactivation administrative. Une désactivation positionne `Actif = false` et révoque immédiatement toutes les familles de refresh tokens. Une réactivation positionne `Actif = true` sans réactiver un lockout temporaire expiré.
## Conséquences
Les comptes désactivés ne peuvent plus se connecter ni utiliser un refresh token. Les messages d'authentification restent génériques (`401 identifiants-invalides`) et ne révèlent ni le verrouillage ni la désactivation.
## Vérification
Tests d'authentification et d'administration nommés couvrant désactivation, révocation et réactivation.
