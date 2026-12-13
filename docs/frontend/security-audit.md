# Audit de sécurité frontend — Phase 0

Périmètre : `MediaLib.Web` (hôte + BFF), `MediaLib.Web.Client` (WASM), JS statique.

## 1. Authentification & session (BFF)

| Contrôle | Constat | Verdict |
|---|---|---|
| Stockage jetons navigateur | aucun `localStorage`/`sessionStorage` de jeton (grep négatif sur `.razor`/`.cs` hors `wwwroot`) ; access+refresh restent serveur (cache distribué) | ✅ |
| Cookie de session `__Host-medialib-session` | `HttpOnly=true`, `Secure=true`, `SameSite=Strict`, `Path=/` (`BffCookie.cs:35-39`) | ✅ |
| Cookie anti-CSRF `__Host-medialib-csrf` | `HttpOnly=true`, `SecurePolicy.Always`, `SameSite=Strict` (`Web/Program.cs:33-36`) | ✅ |
| Validité mutations proxifiées | `BffProxy.ForwardAsync` : antiforgery validé pour POST/PUT/PATCH/DELETE sinon 400 | ✅ |
| Contournement des endpoints auth | le proxy renvoie 404 sur `/api/auth/connexion|refresh|deconnexion` → passage obligatoire par `/bff/login` | ✅ |
| Rafraîchissement | serveur (`BffSessionService.RefreshAsync`), retry 401 → refresh forcé → re-émission ; rotation + détection de réutilisation côté API (tests) | ✅ |
| Expiration | session purgée quand `RefreshTokenExpiration` dépassée ; `/bff/user` → 401 « Session expirée » → `RedirectToLogin` | ✅ |
| Déconnexion | révocation de **tous** les refresh tokens (API) + purge session + suppression cookie | ✅ |
| 2FA | `code-2fa-requis`/`code-2fa-invalide` (401) gérés UI ; le code TOTP transite par `/bff/login` en HTTPS, jamais stocké | ✅ |

## 2. Autorisation

| Couche | Preuve |
|---|---|
| API | `FallbackPolicy` JWT + `[Authorize(Politiques.…)]` par endpoint ; erreurs `ProblemDetails` normalisées (`OnChallenge`/`OnForbidden`) |
| BFF | aucune confiance dans la requête : l'access token vient de la session serveur, jamais du client |
| UI | `AuthorizeRouteView` + `[Authorize(Policy)]` par page ; `NavMenu` masque par rôle **et** le serveur ré-autorise (403 vérifié en smoke : membre → `/admin/audit`) |
| Self-service admin | `Administration.razor` empêche l'auto-désactivation (comparaison `utilisateur.Id == courant`) — confort UI ; la règle serveur reste à confirmer côté API (voir risques) |

## 3. XSS & rendu de contenu utilisateur

- **Aucun** usage de `MarkupString` (grep négatif) → tout contenu (avis, notifications) rendu en texte.
- Avis : longueur max 1000 + note 1-5 validés serveur et côté DTO.
- Pas d'URL de couverture arbitraire rendue en `javascript:` : couvertures soit URL livre (`/api/livres/{id}/couverture`), soit `CouvertureUrl` fourni par le personnel — ⚠️ risque résiduel faible : `CouvertureUrl` est un champ libre (validation longueur uniquement) → recommandation : restreindre aux schémas `https`/chemins internes (phase sécurité).

## 4. Uploads

- Couverture : limites client (2 Mo) **et** serveur (taille + content-type + signature binaire JPEG/PNG/WebP, `CouvertureService`) ; service n'autorise que le personnel.
- Import CSV : 2 Mo client, 1000 lignes serveur, validation ligne à ligne avec rapport ; réservé personnel.

## 5. Données sensibles & erreurs

- Erreurs : ProblemDetails avec `code` métier, sans stack trace en production (`GlobalExceptionHandler` + HSTS hors dev).
- OpenAPI/Scalar : exposés **uniquement** en Development.
- Journal d'audit : méthode/chemin/statut/IP/auteur — aucun corps ni secret ; consultation Admin.
- `Jwt:Key` : secrets via User Secrets / env (`appsettings.json` n'en contient pas) ; `Seed:Comptes:Enabled=false` par défaut.

## 6. JS statique

- `bff.js` : `fetch` same-origin + en-tête token anti-CSRF ; aucune eval, aucun tiers.
- `theme.js` : lecture/écriture `localStorage` de la préférence de thème uniquement (pas de données sensibles).
- `motion.js` (travail utilisateur concurrent) : enhancement progressif, **bibliothèques vendored localement** (`wwwroot/lib/` — aucun CDN externe constaté), garde `prefers-reduced-motion`. Origine/licence à consigner (R14) ; fichiers minifiés à vérifier au chargement initial (SRI non applicable en local — risque faible, sources à figer).

## 7. Risques ouverts (reportés au registre)

| # | Risque | Gravité | Action planifiée |
|---|---|---|---|
| S1 | `CouvertureUrl` libre (schéma non contraint) | Faible | Valider schéma http(s)/relatif à la création/modification (Application) |
| S2 | Auto-protection admin uniquement UI | Moyen | Vérifier/ajouter règle serveur (impossible de se désactiver soi-même) |
| S3 | Paiement d'amende = déclaration sans PSP | Moyen | Décision produit : « paiement sur place » ou intégration PSP (bloqué hors scope) |
| S4 | E2E non exécutés en continu (gated) | Faible | Job CI optionnel avec environnement |
