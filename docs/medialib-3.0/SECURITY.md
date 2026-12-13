# SECURITY — MediaLib 3.0

**Date :** 2026-12-13 · État actuel vérifié : `AUDIT_REPORT.md §7`. Ce document cadre la Phase 4 (durcissement strict) — rien n'est modifié avant les tests de sécurité correspondants.

## 0. Authentification sociale (Phase 4.5 — ADR 0020)

- **Fournisseurs** : Google OIDC (scopes `openid profile email`, PKCE S256, id_token validé : signature/issuer/audience/durée/nonce) et GitHub OAuth 2.0 (jeton d'accès jamais persisté, e-mail **primary + verified** obligatoire via API).
- **Identités** : table Identity standard `AspNetUserLogins` (unicité Provider+ProviderKey) — aucune migration.
- **Anti-prise de contrôle** : aucune fusion sur égalité d'e-mail (409 `compte-existant-lier-requis`) ; liaison possible uniquement depuis une session authentifiée (utilisateur capturé côté serveur dans l'état OAuth) ; identité déjà rattachée → 409 ; état OAuth **usage unique** côté serveur (rejeu → 400) ; dé-liaison refusée si dernière méthode utilisable.
- **Politiques inchangées** : comptes désactivés/verrouillés refusés avec erreur générique ; jetons émis par le même moteur (JWT + rotation) ; tous les événements audités (connexion/inscription/liaison/dé-liaison externes) sans secret.
- **Secrets** : `Authentification:Externe:Google:ClientId|ClientSecret`, `...:GitHub:...` et `RetourBaseUrl` via User Secrets / variables d'environnement ; rappels : `{RetourBaseUrl}/auth/external-callback` (configurer les URIs exactes par environnement chez chaque fournisseur).

## 1. Socle existant à préserver (non négociable)

JWT HS256 15 min + rotation de refresh tokens hachés avec détection de réutilisation (révocation de famille) · verrouillage 5/15 min · HIBP · TOTP 2FA · BFF cookie `__Host-` + anti-CSRF · politiques `PeutEmprunter`/`PeutGererCatalogue`/`EstAdmin` serveur · rate limiting auth 10/min/IP, assistant 20/min, admin 5/min · ProblemDetails sans fuite · upload par magic bytes · secrets hors dépôt · audit sans corps ni secrets.

## 2. Plan de durcissement Phase 4

| ID | Item | Approche | Test de preuve |
|---|---|---|---|
| S-01 | Rate limiting généralisé | policies par famille d'endpoints (lecture publique incluse) | test : dépassement → 429 |
| S-02 | CSP cohérente sur le hôte Web | CSP en report-only d'abord, puis enforcement ; ne pas casser WASM/scripts vendored | E2E console-errors |
| S-03 | Tests IDOR systématiques | matrice croisée membres×ressources sur tous les endpoints nominatifs | intégration (patron `ConversationsSontPriveesParUtilisateur`) |
| S-04 | Élévation de privilèges | refus par défaut vérifié sur endpoints admin/personnel pour chaque rôle | intégration par rôle |
| S-05 | Sessions : révocation ciblée + expiration | s'appuyer sur familles de tokens existantes | unitaires + intégration |
| S-06 | WebAuthn/MFA policy | ADR séparé ; TOTP reste le socle | — |
| S-07 | Headers HSTS/Referrer-Policy sur le hôte Web | aligner sur l'API | curl |
| S-08 | Rétention & protection du journal d'audit | politique documentée ; append-only préservé | — |
| S-09 | RAG : périmètre de récupération documentaire | préparer l'autorisation par document pour le futur corpus (fichiers au niveau lecture) | tests d'isolation étendus |
| S-10 | Retrait des dépendances inutilisées (Serilog/YARP) | ADR + build | build 0/0 |

## 3. Règles permanentes

Jamais de secret dans le code/logs/rapports · jamais de désactivation de SRI/CSP « pour faire passer » · toute élévation de privilèges nécessite un humain autorisé · les tâches IA ne contournent jamais l'approbation · refus par défaut sur tout endpoint non explicitement public.
