# API Inventory — Phase 0

**Date:** 2026-12-12 · Source: `src/MediaLib.Api/Features/**` + `src/MediaLib.Web/Bff/BffEndpoints.cs`
**Conventions:** Minimal APIs, grouped routes, `FallbackPolicy = RequireAuthenticatedUser` (everything requires auth unless `.AllowAnonymous()`); all errors are `ProblemDetails` (RFC 9457) with `code` + `traceId` extensions (`Infrastructure/ErrorHandling.cs`, `GlobalExceptionHandler.cs`); roles via policies: `PeutEmprunter` (Membre/Bibliothecaire/Admin), `PeutGererCatalogue` (Bibliothecaire/Admin), `EstAdmin` (Admin).

## 1. REST endpoints (`MediaLib.Api`)

| Method & route | Auth | Purpose |
|---|---|---|
| GET `/api/livres` | anon | Paged search + filters (`LivreFiltre`), FTS5 title match, sort whitelist, pagination |
| GET `/api/livres/{id}` | anon | Book detail |
| GET `/api/livres/recommandations` | PeutEmprunter | Recommendations for member |
| GET `/api/livres/export.csv` | PeutGererCatalogue | CSV export |
| POST `/api/livres/import` | PeutGererCatalogue | CSV import (`ImportResultatDto`) |
| POST `/api/livres` · PUT `/api/livres/{id}` · DELETE `/api/livres/{id}` | PeutGererCatalogue | CRUD books |
| GET `/api/livres/{id}/couverture` | anon | Cover image stream |
| POST `/api/livres/{id}/couverture` · DELETE same | PeutGererCatalogue | Upload (2 MB, JPEG/PNG/WebP, magic-byte check; `.DisableAntiforgery()`) / delete |
| GET `/api/auteurs` , `/{id}` | anon | List / detail |
| POST/PUT/DELETE `/api/auteurs...` | PeutGererCatalogue | CRUD authors |
| GET `/api/categories` , `/{id}` | anon | List / detail |
| POST/PUT/DELETE `/api/categories...` | PeutGererCatalogue | CRUD categories |
| POST `/api/emprunts` | PeutEmprunter | Borrow (serializable tx, retry ×2 on concurrency) |
| POST `/api/emprunts/{id}/prolonger` | PeutEmprunter | Renew (blocked if overdue / 2 renewals / pending reservation) |
| GET `/api/emprunts/moi` | PeutEmprunter | My loans |
| POST `/api/emprunts/{id}/retour` | PeutEmprunter | Return (creates fine if late, notifies next reservation) |
| GET `/api/emprunts` | PeutGererCatalogue | Admin paged list, `?enRetard` filter |
| POST `/api/reservations` | PeutEmprunter | Reserve (max 3 active, no dup, no self-borrowed) |
| GET `/api/reservations/moi` · DELETE `/api/reservations/{id}` | PeutEmprunter | My reservations / cancel |
| GET `/api/reservations` | PeutGererCatalogue | Admin list |
| GET `/api/notifications` , `/compte` | PeutEmprunter | List / unread count |
| POST `/api/notifications/{id}/lire`, `/lire-tout` | PeutEmprunter | Mark read |
| GET `/api/amendes/moi` | PeutEmprunter | My fines |
| GET `/api/amendes` | PeutGererCatalogue | All fines |
| POST `/api/amendes/{id}/payer` | PeutEmprunter | Pay fine (record only — no real payment gateway) |
| POST `/api/amendes/{id}/annuler` | PeutGererCatalogue | Cancel fine |
| GET `/api/favoris` · PUT/DELETE `/api/favoris/{livreId}` | PeutEmprunter | Favorites |
| GET `/api/livres/{livreId}/avis` | anon | Approved reviews |
| POST `/api/livres/{livreId}/avis` | PeutEmprunter | Publish review (must have borrowed; 1–5; ≤1000 chars) |
| GET `/api/avis` · POST `/api/avis/{id}/approuver` · `/refuser` | PeutGererCatalogue | Moderation queue |
| GET/POST `/api/livres/{livreId}/exemplaires` · PUT/DELETE `.../{id}` | PeutGererCatalogue | Physical copies CRUD (unique barcode, state machine) |
| GET `/api/statistiques/moi` | PeutEmprunter | Personal stats |
| GET `/api/statistiques/tableau-de-bord` | PeutGererCatalogue | Librarian dashboard |
| GET `/api/rapports/emprunts.pdf` , `/amendes.pdf` | PeutGererCatalogue | PDF reports |
| POST `/api/auth/inscription` | anon + rate limit `auth` (10/min/IP, 429) | Register (unique email, HIBP check, role Membre) |
| POST `/api/auth/connexion` | anon + rate limit | Login (lockout-aware, generic error, optional TOTP) |
| POST `/api/auth/refresh` | anon + rate limit | Refresh rotation; **reuse detection revokes whole token family** |
| POST `/api/auth/deconnexion` | authenticated | Revoke all user tokens |
| GET `/api/auth/moi` | authenticated | Current profile |
| GET `/api/compte/securite/2fa` · POST `/2fa/initier` · `/2fa/activer` · `/2fa/desactiver` · POST `/mot-de-passe` | authenticated | TOTP 2FA + password change (current pwd + HIBP) |
| GET `/api/admin` · PUT `/api/admin/{id}/role` · POST `/{id}/desactiver` · `/{id}/reactiver` | EstAdmin | User/role management |
| POST `/api/admin/sauvegarde` · GET `/api/admin/sauvegardes` | EstAdmin | DB backup create/list |
| GET `/api/journal-audit` | PeutGererCatalogue | Audit log query |
| GET `/health/live`, `/health/ready` | anon | Liveness / readiness (DB check) |
| GET `/openapi/v1.json`, Scalar UI | anon, **dev only** | API docs |

## 2. BFF endpoints (`MediaLib.Web`, cookie session)

| Method & route | Purpose |
|---|---|
| GET `/bff/csrf` | issue antiforgery token (cookie `__Host-medialib-csrf` HttpOnly+Secure+Strict, header `RequestVerificationToken`) |
| POST `/bff/login` | calls API `/api/auth/connexion`, stores tokens server-side, sets `__Host-medialib-session` cookie |
| GET `/bff/user` | current user profile from session |
| POST `/bff/logout` | revokes at API, clears cookie |
| ANY `/api/{**path}` | `BffProxy.ForwardAsync` — injects `Authorization: Bearer <access token>` from the server-side session, streams response, strips hop-by-hop headers and `Set-Cookie` |

## 3. Cross-cutting behavior

- Middleware order (`Api/Program.cs`): exception handler → security headers (`nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`, CSP `default-src 'none'`, `Cache-Control: no-store` on `/api/auth`) → HSTS (non-dev) → routing → authN → authZ → **rate limiter** → **audit middleware** → endpoints.
- `AuditMiddleware`: logs every non-GET `/api` mutation (method, path, status, user id, IP) to `JournalAudit`; never logs bodies/secrets; audit failures never fail the request.
- Rate limiting: fixed window 10 req/min per IP on `/api/auth/*` only; 429 returned as ProblemDetails.
- OpenTelemetry tracing/metrics (AspNetCore, HttpClient, runtime), OTLP exporter only if `Observabilite:Otlp:Endpoint` set. Logging: JSON console (Serilog package referenced but unused — see repository-audit §6).
- Validation: `builder.Services.AddValidation()` (Microsoft.Extensions.Validation) + `ValidationProblemDetails` (400).
