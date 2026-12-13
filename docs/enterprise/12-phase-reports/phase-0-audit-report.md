# Phase 0 — Complete Audit Report (Gate G1 evidence)

**Date:** 2026-12-12 · **Mode:** read-only · **Git:** no commit, no push · **DB:** untouched
**Detail reports:** `docs/enterprise/01-audit/*.md` (9 files)

## 1. Objectives

Complete read-only audit of the MediaLib repository: inventory, database, backend, frontend, security, AI capabilities, integrations, baseline verification, git state. Then prepare architecture, risk analysis, dependencies, and roadmap.

## 2. Initial state (evidence)

- Git: branch `main` @ `09a9eba`; `M .DS_Store`, `?? docs/` only; no remote/stash/tags. (`git-baseline.md`)
- Build `dotnet build -warnaserror` → **0/0** with `~/.dotnet/dotnet` SDK 10.0.404 (system dotnet lacks .NET 10 — environment note, corrected from earlier untracked audit doc).
- Tests `dotnet test --no-build` → **42 passed / 0 failed / 3 skipped** at audit start (E2E gated on `E2E_BASE_URL`); **re-run at end of Phase 0 → 152/0/3** after a concurrent process added CRUD tests and AI-assistant draft entities mid-audit (drift recorded in `git-baseline.md` §5; this audit did not touch those files).
- Format `dotnet format --verify-no-changes` → clean (both runs).
- Vulnerability scan → **4 pre-existing advisories** (2 High) — recorded in `test-baseline.md` §4; `verify.sh`'s grep is locale-sensitive (French output) — robustness bug noted.

## 3. What exists today (verified, not user-reported)

- **Catalogue**: books/authors/categories CRUD, paged search with filters + FTS5 (SQLite), ISBN-13/10 value object with checksum + unique index, cover upload (2 MB, magic-byte check), CSV import/export, PDF reports, recommendations.
- **Circulation**: borrow (serializable tx + retry, max 5 active, stock invariant R2/R6, copy assignment), return (fine if late, reservation notification), renew (21-day duration, max 2, blocked if overdue/waiting), admin paged lists, overdue tracking.
- **Reservations**: create/cancel/list, max 3 active, FIFO queue (`OrderBy(Id)`), 3-day pickup window, honor on borrow, expiry.
- **AuthN/Z**: register (HIBP), login (lockout, generic errors, optional TOTP), JWT HS256 15 min + hashed refresh tokens with **family rotation and reuse detection**, logout revokes all, profile; BFF `__Host-` HttpOnly Strict cookie + CSRF antiforgery + Bearer-injecting proxy; 3 roles, 3 named policies, fallback = authenticated.
- **Admin**: user list, role change, activate/deactivate, DB backup create/list, audit journal query.
- **Extended domains**: fines (50 c/day, 1500 c cap, pay/cancel), reviews (1/user/book, moderation), favorites, physical copies (unique barcode, state machine, location), notifications (in-app), audit middleware, statistics (personal + dashboard), recommendations.
- **Frontend**: Blazor Auto (server+WASM), 22 routes, member/librarian/admin areas, dark theme toggle, design tokens in `app.css`.
- **Architecture**: 7+6 projects, Clean Architecture enforced by 11 NetArchTest tests; Result/ErreurMetier pattern; IClock abstraction; ProblemDetails everywhere.
- **AI**: **nothing exists** — no provider, embeddings, vector store, or RAG.
- **Integrations**: HIBP only (+ SQL Server/SQLite, local file storage, optional OTLP). No email/SMS/payment/RFID/AI/external catalogue.

## 4. Verified gaps vs. the 25 target domains

| Target domain | Status today |
|---|---|
| 1 Core Catalogue, 2 Bibliographic Mgmt | Partial — no Work/Edition split, publishers, series, subjects, MARC/DC |
| 3 Physical Copies | Partial — entity + states exist; no inventory sessions, movements, lost/damaged workflow depth |
| 4 Circulation | Solid core; renewals exist; no automation of overdue reminders |
| 5 Reservations | Exists (FIFO, expiry); no priority config, no reassignment automation |
| 6 Inventory | Only per-copy CRUD + basic page; no sessions/discrepancies/reconciliation |
| 7 Fines | Exists (calc + pay-record); no waivers/refunds/receipts/reconciliation |
| 8 Payments | **None** — pay = record only; needs provider abstraction + webhooks + idempotency |
| 9 Digital Library, 10 Document Mgmt | **None** — no PDF/EPUB ingestion, storage, reader, licenses |
| 11 MediaLib AI, 12 RAG, 13 Semantic Search, 14 Recommendation | Rule-based recommendations only; **no AI/vector/RAG** |
| 15 Automation Engine | **None** — no workflow engine, no outbox, no background jobs, no DLQ |
| 16 Notification Center | In-app only; no email/SMS channel |
| 17 Analytics | Basic stats endpoints; no KPI model, dimensions, privacy controls |
| 18 Acquisition Intelligence | **None** |
| 19 Events, 20 Community | **None** |
| 21 Gamification | **None** |
| 22 RFID | **None** (barcode data only) |
| 23 Kiosk | **None** |
| 24 Identity & Access | Solid (JWT/BFF/roles/TOTP/HIBP); missing email verification, reset, MFA policy |
| 25 Audit & Governance | Middleware + queryable journal; no retention/tamper-evidence |

## 5. Security posture summary

Strong: hashed refresh + rotation/reuse detection, lockout, HIBP, TOTP, rate limit on auth, security headers, ProblemDetails, parameterized FTS, magic-byte upload check, no secrets in repo, ArchTests. Gaps: 4 vulnerable packages, rate limiting only on auth, in-memory BFF sessions, no CSP on Web host, upload endpoint disables antiforgery (justified by Bearer), unused YARP/Serilog packages, no email verification/reset. (`security-audit.md`)

## 6. Phase 0 gate evaluation (G0/G1)

- **G0 (git/DB protection): PASS** — state recorded, nothing modified, no destructive commands, no commit/push, DB untouched.
- **G1 (read-only audit complete): PASS** — 9 audit reports + this report, all with file-level evidence; baseline commands executed and recorded, including pre-existing failures (vulnerable packages).

## 7. Deliverables of the "prepare" step

- `docs/enterprise/MASTER-ROADMAP.md` — phased plan mapping to gates G2–G16.
- `docs/enterprise/MASTER-RISK-REGISTER.md` — risks incl. all findings above.
- `docs/enterprise/MASTER-PROGRESS.md`, `MASTER-DECISIONS.md`.
- `docs/enterprise/02-architecture/*` — **proposed** target architecture, domain map, module contracts, event catalog, data governance, architecture decisions (Phase 1 output, pending review gate G2 before any code).

**No source code was modified. Development begins only after G2 review of the architecture plan.**
