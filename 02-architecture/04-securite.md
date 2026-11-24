# Sécurité

## Jetons
| Élément | Choix |
|---|---|
| Access token | JWT signé (HS256 clé ≥ 256 bits en secret, ou RS256/ES256 si clé asymétrique souhaitée), 15 min, claims minimaux : `sub`, `email`, `role`, `jti` |
| Refresh token | 256 bits aléatoires, **stocké haché (SHA-256)**, 7 jours, **rotation à chaque usage**, famille de jetons ; réutilisation d'un jeton déjà consommé ⇒ révocation de toute la famille |
| Validation | issuer, audience, signature, lifetime, `ClockSkew` ≤ 30 s, algorithme verrouillé |

## Stockage côté client (voir ADR 0005)
**BFF** : les jetons ne quittent jamais le serveur Blazor ; le navigateur n'a qu'un cookie `HttpOnly; Secure; SameSite=Lax/Strict`.
- XSS : le script ne peut pas lire le cookie → exfiltration de jeton évitée ; reste le risque d'actions menées « au nom » de la session (CSP stricte requise).
- CSRF : cookie ⇒ exposé ; parades = `SameSite`, jeton anti-forgery sur requêtes mutantes, en-tête personnalisé exigé sur `/bff/*`.
Alternative écartée : `localStorage`/mémoire (vulnérable à l'exfiltration par XSS) — détail dans `08-resultats/justification-stockage-jeton.md`.

## Rate limiting
- Politique `auth` : fenêtre glissante, ex. 10 req/min/IP, + limiteur par identifiant de connexion.
- Réponse 429 + `Retry-After`.
- Derrière un proxy : configurer `ForwardedHeaders` correctement, sinon la limite par IP est faussée.

## Identity
- Mot de passe : 8+ car., majuscule, chiffre. Lockout : 5 échecs, 15 min.
- Ne pas révéler si l'e-mail existe (messages d'erreur génériques à la connexion).
- Désactivation d'un compte ⇒ révocation des refresh tokens + refus de connexion.

## Autorisation
- Politiques nommées, appliquées par groupe de routes (`RequireAuthorization("PeutGererCatalogue")`).
- Contrôle de propriété dans le service (jamais seulement côté UI) ; 404 pour les ressources d'autrui.

## Menaces (STRIDE condensé)
| Menace | Exemple | Parade |
|---|---|---|
| Spoofing | Vol de jeton | BFF, TTL court, rotation |
| Tampering | Modification de DTO | Validation serveur, jamais de confiance au client |
| Repudiation | Retour contesté | Logs d'audit (qui/quoi/quand) |
| Info disclosure | Emprunts d'autrui | Contrôle de propriété, 404 |
| DoS | Brute-force connexion | Rate limiting + lockout |
| Elevation | Auto-attribution de rôle | Endpoint admin protégé, tests de matrice |

## Hygiène
- Secrets : User Secrets en dev, variables d'environnement/coffre en prod.
- `dotnet list package --vulnerable --include-transitive` dans `verify`.
- En-têtes : HSTS, CSP, `X-Content-Type-Options`, `Referrer-Policy`.
