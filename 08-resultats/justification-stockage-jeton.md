# Justification du stockage du jeton (livrable 3.2)
> À finaliser à partir de ADR 0005 et `02-architecture/04-securite.md`.

## Option retenue
BFF : jetons conservés côté serveur `MediaLib.Web` ; navigateur = cookie `HttpOnly; Secure; SameSite`.

## Risques
| Risque | Exposition avec l'option retenue | Mesures |
|---|---|---|
| XSS | Le jeton n'est pas lisible par JS ; un XSS peut néanmoins déclencher des requêtes authentifiées | CSP stricte, encodage Razor par défaut, pas de `MarkupString` non fiable |
| CSRF | Cookie envoyé automatiquement | SameSite, anti-forgery sur mutations, en-tête obligatoire sur `/bff/*` |
| Vol de cookie (réseau) | Interception | HTTPS strict + HSTS |
| Session volée | Réutilisation | TTL, rotation du refresh, révocation à la déconnexion |

## Alternatives comparées
`localStorage` (XSS ⇒ vol de jeton), mémoire seule (perdu au rechargement, complexité), cookie direct vers l'API cross-origin (CORS + CSRF plus délicats).

## Preuves
Liens vers tests : cookie flags, absence de jeton dans les réponses, refus CSRF.
