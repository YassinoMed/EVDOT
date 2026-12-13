# MediaLib Enterprise — Master Progress

- **Last updated:** 2026-12-13
- **Current phase:** G0/G2 approved by owner (« Go all », 2026-12-13) / pre-G3 stabilization lane executed / G3 next
- **Implementation:** Assistant RAG vertical slice shipped (ADR 0014) + security patch lane (ADR 0015)

## 1. Gate dashboard

| Gate | Status | Evidence / blocker |
|---|---|---|
| G0 | **APPROVED (2026-12-13)** | Owner approved current working-tree baseline (« Go all »); fresh status recorded below; all concurrent work preserved |
| G1 | **COMPLETE WITH FINDINGS** | Nine audit reports; findings now remediated where applicable (security patch lane below) |
| G2 | **APPROVED (2026-12-13)** | Owner approved architecture proposals and roadmap; ADR 0014/0015 recorded in repo ADRs |
| STAB-01 | **PASS** | Fresh `git status` (82 entries) inventoried in `00-governance/worktree-baseline.md`; nothing deleted or reverted |
| STAB-02 | **PASS (carried)** | Motion stack reviewed and accepted via ADR 0013 (vendored, reduced-motion, CSP-safe); no new finding |
| STAB-03 | **PASS** | All Microsoft packages aligned to 10.0.16 (patch 2026-12-08); 3 High + 1 Moderate advisories eliminated; ADR 0015 |
| STAB-04 | **PASS** | `verify.sh` forces `DOTNET_CLI_UI_LANGUAGE=en-US` + explicit `MediaLib.slnx` target; gate is locale-independent; `NU1902/NU1903` removed from `NoWarn`; full `verify.sh` → ✔ VERIFY OK |
| STAB-05 | **PARTIAL — PENDING ENV** | SQLite characterization added (fine tariff/cap, no-fine on-time, FIFO order, 3-day pickup window): 18/18 domain tests; SQL Server Testcontainers tests **PENDING** — Docker not installed on this machine; existing service tests already cover R1/R2/R6/R7/R8, fines, FIFO promotion |
| STAB-06 | **PASS** | `00-governance/sqlite-baseline.md` + `07-dev/backup-sqlite.sh` (`.backup` + `integrity_check`, retention 10); backup executed and verified |
| G3 | **IN PROGRESS — tranche 1 delivered (2026-12-13)** | Design tokens + contrast evidence (10/10 AA, 4 AAA) in `03-design-system/design-tokens.md`; component inventory + shells in `03-design-system/component-inventory.md`; primitives hardened (Pagination `aria-current` + **real loop-capture bug fixed**, modal keyboard covered by bUnit); 12 web bUnit tests passing. Remaining: NotificationBell/UserMenu bUnit, ThemeToggle system mode, executed Playwright keyboard/responsive/axe journeys (requires `E2E_BASE_URL`) |
| Circulation fix (pre-G6, discovered via new concurrent tests) | **PASS (2026-12-13)** | `ReservationService` now wraps creation in a serializable transaction — concurrent reservations get distinct FIFO ranks (`CirculationConcurrenceTests` 3/3 green, no test modified); one intermittent 401 flake in the favori concurrency test observed once, to watch |
| G4–G16 | NOT STARTED | Per dependency graph |

## 2. Baseline evidence (fresh, 2026-12-13)

| Check | Result |
|---|---|
| SDK | `10.0.404` at `$HOME/.dotnet` (PATH exported in every command) |
| Strict build (`-warnaserror`, current tree) | **PASS — 0 warnings, 0 errors** |
| Format `--verify-no-changes` | PASS |
| Tests | **191 passed, 3 E2E skipped, 0 failed** (18 domain incl. 5 STAB-05 characterizations, 145 application, 11 architecture, 6 web, 11 API integration incl. 6 assistant) |
| Dependency scan (locale-independent gate) | **CLEAN — no vulnerable packages in any project** |
| `./07-dev/verify.sh` | **✔ VERIFY OK** (restore, Release build, format, tests, vuln gate) |
| Assistant RAG live smoke (2026-12-12/13, real dev DB) | tables added non-destructively; `/health/ready` 200; anonymous 401; member 403 on admin; authenticated question → **503 ProblemDetails `assistant-indisponible`** without API keys; admin stats 200 |
| Database | 25 SQLite tables (19 + 6 assistant, additive only); 30 seeded books intact; backup verified `~/medialib-backups/medialib-20261213-060010.db` |
| Working tree | 82 tracked/untracked entries inventoried and preserved (motion stack, assistant RAG, docs/enterprise, concurrent repo files) |

## 2b. Delivered since Phase 1 (owner-approved implementation)

| Item | ADR | Evidence |
|---|---|---|
| Assistant RAG vertical slice (Gemini embeddings + generation, NVIDIA fallback; hybrid lexical+vector retrieval; private conversations; admin metrics/reports/reindex; prompt-injection defenses; quotas/rate limits) | ADR 0014 | 145 application tests + 6 API integration tests + live smoke; contract `03-contrat-api.md` updated with 503 |
| Security patch lane 10.0.16 + locale-independent vulnerability gate | ADR 0015 | `✔ VERIFY OK`, scan clean |
| SQLite governance + backup tooling | STAB-06 | `00-governance/sqlite-baseline.md`, `07-dev/backup-sqlite.sh` executed |
| Worktree baseline inventory | STAB-01 | `00-governance/worktree-baseline.md` |

## 3. Documentation delivered

### Phase 0 — audit

- `01-audit/repository-audit.md` (existing draft, corrections required by evidence)
- `01-audit/module-inventory.md` (existing draft, corrections required by evidence)
- `01-audit/api-inventory.md`
- `01-audit/database-inventory.md`
- `01-audit/frontend-inventory.md`
- `01-audit/security-audit.md`
- `01-audit/integration-audit.md`
- `01-audit/test-baseline.md`
- `01-audit/git-baseline.md`

### Phase 1 — architecture proposal

- `02-architecture/target-architecture.md`
- `02-architecture/domain-map.md`
- `02-architecture/module-contracts.md`
- `02-architecture/event-catalog.md`
- `02-architecture/data-governance.md`
- `02-architecture/architecture-decisions.md`

### Governance and planning

- `MASTER-ROADMAP.md`
- `MASTER-RISK-REGISTER.md`
- `MASTER-DECISIONS.md`
- `00-governance/dependency-register.md`
- `09-testing/test-strategy.md`
- `12-phase-reports/phase-0-audit-addendum.md` (authoritative drift/gate correction for this audit)
- `12-phase-reports/phase-0-audit-report.md` (concurrent draft; not accepted as stable gate evidence)

## 4. Verified application scope — not enterprise completion

Existing assets include physical book catalogue, authors/categories, borrowing/returns/renewals, reservations, fines simulation, reviews, favorites, copies, in-app notifications, audit, basic statistics/reports, Identity/JWT/refresh/TOTP, BFF and Blazor pages.

Absent or incomplete major areas include real payments, scheduled workflows/outbox, digital documents, AI/RAG/semantic search, advanced analytics, acquisitions, events/gamification, RFID and kiosk. Detailed statuses are in `01-audit/module-inventory.md` and the other audit reports.

## 5. Immediate next actions

1. **G3 — Phase 2 (design system + enterprise frontend shell)**: scope order review, then tokens/primitives → shells → accessibility journeys (bUnit + Playwright + axe evidence).
2. **STAB-05 SQL Server leg**: install Docker (or provide a reachable SQL Server) to run Testcontainers concurrency/last-copy characterization; SQLite leg already delivered.
3. **Assistant RAG live keys**: set `Assistant:GeminiApiKey` / `Assistant:NvidiaApiKey` via user secrets to verify real provider calls (fakes and 503 path already proven).
4. Update D-001/D-002/D-003/D-014 in `MASTER-DECISIONS.md` (now answered by owner approval + ADR 0014/0015).

## 6. Change-control statement

This audit/planning work created Markdown documents only. It did not intentionally edit application source, test source, configuration or database content; it did not commit or push. Concurrent modifications detected during the work were preserved and are explicitly excluded from the verified HEAD baseline until reviewed.
