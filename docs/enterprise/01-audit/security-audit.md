# Security Audit — Phase 0 (read-only)

**Date:** 2026-12-12 · No credentials were printed, stored, or modified.

## 1. Authentication / session

- **JWT access tokens**: HS256 only (`ValidAlgorithms = [HmacSha256]`), symmetric key from `Jwt:Key` (User Secrets / env; **≥256 bits enforced at startup**), issuer/audience validated (`MediaLib`), lifetime 15 min, `ClockSkew 30s`, `MapInboundClaims=false`, role claim `ClaimTypes.Role`, name claim `NameIdentifier`. (`JwtTokenService`, `InfrastructureServiceCollectionExtensions.cs`)
- **Refresh tokens**: random, stored **hashed** (SHA-256, unique index `UX_RefreshTokens_TokenHash`), grouped in a `Famille` Guid. Rotation on refresh; **reuse of a consumed token revokes the entire family** (`ConsommerAsync` + `RevoquerFamilleAsync`); revoked/expired/deactivated/locked-out user → family revoked. Logout revokes all user tokens. Covered by tests (`RafraichirAsyncReutilisationDuJetonConsommeRevoqueLaFamilleEntiere`, `...CompteDesactiveRevoqueLaFamille...`).
- **Identity password policy**: min length 8, uppercase + digit required, unique email, lockout 5 attempts / 15 min (`AllowedForNewUsers`), `RequireConfirmedEmail=false` (note: no email confirmation flow exists — gap for prod).
- **HIBP**: k-anonymity range check against `api.pwnedpasswords.com` (3 s timeout, resilience handler) at registration and password change (`VerificateurMotDePasseCompromis`).
- **TOTP 2FA**: optional per user (`AppUser.TotpSecret`), init/activate/deactivate endpoints under `/api/compte/securite/2fa*`; login requires the code when enabled (`CodeDeuxFacteursRequis/Invalide`).
- **BFF**: `__Host-medialib-session` cookie `HttpOnly+Secure+Strict`; CSRF via antiforgery cookie+header; tokens never exposed to the browser; proxy injects Bearer server-side and strips `Set-Cookie`/hop-by-hop headers. In-memory session store (single-node; see risk register).
- Login/borrow return **generic** `identifiants-invalides` for inactive/locked accounts (no account-state oracle).

## 2. Authorization

- API: `FallbackPolicy = RequireAuthenticatedUser`; named policies `PeutEmprunter`, `PeutGererCatalogue`, `EstAdmin` (role-based); 401/403 mapped to ProblemDetails via `JwtBearerEvents.OnChallenge/OnForbidden`.
- Object-level checks in services: members can only return/extend **their own** loans (`emprunt.UtilisateurId != utilisateurId && !peutGererCatalogue` → 404-style not-found to avoid enumeration).
- Blazor: same policies re-declared in `Web/Program.cs`; pages guarded by roles.

## 3. HTTP / transport hardening (API)

- Headers on every response: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy: camera=(), microphone=(), geolocation=()`, CSP `default-src 'none'; frame-ancestors 'none'`; `Cache-Control: no-store` on `/api/auth/*`; HSTS outside dev.
- HTTPS redirection in Web host; `__Host-` cookie prefixes (require Secure).
- Rate limiting: fixed window **10 req/min per IP** on `/api/auth/*` only → 429 ProblemDetails. **Gap:** no rate limit on other endpoints (brute-force/search abuse possible) — Phase 16.
- No CORS policy configured — BFF is same-origin; API has no CORS. Acceptable today; must be revisited if a non-BFF client appears.

## 4. Error handling / information disclosure

- All errors → RFC 9457 `ProblemDetails` with `code` + `traceId`; unhandled exceptions → generic 500 `erreur-interne` (logged server-side, no stack leak). `ConcurrencyException` → 409.
- Audit middleware logs only method/path/status/userId/IP for mutations — **no bodies, no tokens, no passwords**; audit write failures swallowed so auditing never breaks requests.
- JSON console logging; never logs secrets (verified by reading `Program.cs`/middleware; no `Jwt:Key` logging).

## 5. File handling

- Cover upload: max **2 MB**, content-type allowlist (`image/jpeg|png|webp`), **magic-byte signature check** matched to extension, server-generated filename `livre-{id}.{ext}` (no user-controlled path component → no path traversal), stored under `Stockage:CouverturePath` (default `covers/` inside content root). `.DisableAntiforgery()` on the upload endpoint — safe only while the API uses Bearer (not cookie) auth; flagged.
- Backups: `SauvegardeStore` copies DB file under `sauvegardes/`; admin-only endpoints.

## 6. Injection / data access

- EF Core LINQ everywhere; the only raw SQL is the FTS5 `MATCH` query, which is **parameterized** (`SqlQuery<int>` with FormattableString) and term-sanitized (quotes stripped, ≤8 terms, LIMIT 500). ✅
- FTS5 triggers maintain the index; rebuilt at startup.

## 7. Secrets management

- No secrets in the repo (verified: `appsettings.json` has no key; `.env.example` is a placeholder; CI injects `Jwt__Key` as env var; API has `UserSecretsId`). ✅
- `Seed:Comptes:MotDePasse` required via config when seeding demo accounts. ✅

## 8. Dependencies

- `dotnet list package --vulnerable --include-transitive` reports **4 advisories** affecting Microsoft.Extensions.Validation 10.0.15 (High, GHSA-rqwp-67g9-2w53), Microsoft.Bcl.Cryptography 10.0.2 (High, GHSA-jhxf-6qff-p2jg), Microsoft.AspNetCore.Identity.EntityFrameworkCore / Extensions.Identity.Core 10.0.15 (Moderate, GHSA-47j5-f64q-w7xc), plus one High advisory GHSA-fq9x-gv3c-8fxr in ArchTests transitives. **Pre-existing baseline failure of `verify.sh`'s vulnerability gate** — recorded, not hidden; remediation is Phase 16 scope (upgrade/patch, with ADR if versions must stay).
- Unused packages `Yarp.ReverseProxy`, `Serilog.AspNetCore` referenced by Api — candidates for removal (rule 8).

## 9. Gaps / risks for later phases

1. No email verification, no password-reset flow, no MFA enforcement policy (TOTP optional only).
2. Rate limiting only on auth endpoints.
3. In-memory BFF sessions (no scale-out, lost on restart).
4. Vulnerable transitive packages (above).
5. No security.txt / no formal threat model yet; no WAF; CSP is API-only (Web host has no CSP header — verify in Phase 2/16).
6. Audit log is append-only table but has no retention policy / tamper-evidence.
