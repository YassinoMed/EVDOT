---
titre: Sécurité de MediaLib
audience: personnel
type: technique
mots-cles: sécurité, JWT, rotation, CSRF, cookies, verrouillage, HIBP, secrets
source-ui: /
---

# Sécurité de MediaLib

## Authentification

- **JWT d'accès** courts (15 minutes), signature HS256, émetteur/audience
  vérifiés, dérive d'horloge réduite (30 s).
- **Jetons de rafraîchissement** stockés **hachés** (SHA-256), organisés en
  familles : rotation à chaque usage ; **la réutilisation d'un jeton consommé
  révoque toute la famille** (détection de vol).
- **Verrouillage** : 5 échecs → 15 minutes ; messages génériques (pas d'oracle).
- **HIBP** : mot de passe vérifié contre les fuites publiques (à l'inscription et
  au changement).
- **2FA TOTP** facultative par compte.

## Session navigateur (BFF)

Cookie `__Host-medialib-session` (HttpOnly, Secure, SameSite Strict) + jeton
anti-CSRF à en-tête sur chaque mutation. Aucun jeton d'accès n'atteint le
JavaScript du navigateur.

## Durcissement HTTP

En-têtes de sécurité sur l'API (`nosniff`, anti-clickjacking, CSP stricte),
`Cache-Control: no-store` sur l'auth, HSTS hors développement, **limiteur de
débit** sur l'authentification (10/min/IP) et sur l'assistant (20/min/utilisateur).

## Fichiers et injections

- Téléversement de couverture : 2 Mo max, types autorisés + **signature réelle**
  du fichier, nommage serveur (aucune traversée de chemin).
- Requêtes paramétrées (EF Core) ; la recherche plein-texte est paramétrée et
  neutralisée.

## Secrets et audit

Aucun secret dans le dépôt (User Secrets / variables d'environnement). Toutes
les mutations sont journalisées **sans** corps ni secrets. Le scan des
dépendances vulnérables est une étape obligatoire de vérification.
