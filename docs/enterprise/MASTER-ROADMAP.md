# MediaLib Enterprise — Master Roadmap

- **Status:** PROPOSED — implementation blocked pending G0 revalidation and G2 approval
- **Date:** 2026-12-12
- **Git policy:** NO COMMIT, NO PUSH
- **Database policy:** no destructive operations or unapproved bulk changes
- **Cloud policy:** deployment/production changes excluded from initial scope

## 1. Execution contract

Each phase follows: inspect → audit → scope → dependencies → plan → acceptance/security criteria → implement → strict build → targeted tests → regression tests → diff review → documentation/evidence → gate decision.

A phase is `PASS` only with actual evidence. `BLOCKED`, `FAIL`, `PENDING EXTERNAL` and `NOT RUN` are valid outcomes; skipped E2E tests, package references, interfaces and simulated providers are not completion evidence.

No parallel work may edit overlapping files. One integration owner reviews every combined change and the final working-tree diff. Existing user work and concurrent motion/database changes are preserved.

## 2. Current gates

| Gate | State | Reason / next evidence |
|---|---|---|
| G0 Git/database protection | **BLOCKED** | Initial state recorded, but concurrent tracked frontend and `medialib.db` changes appeared; owner/stability confirmation required |
| G1 read-only audit | **COMPLETE WITH FINDINGS** | Nine audit reports; build/42 tests pass, 3 E2E skipped; vulnerable packages and coverage gaps recorded |
| G2 architecture/domain contracts | **PENDING HUMAN REVIEW** | Six architecture documents and roadmap drafted; no self-approval |
| G3–G16 | **NOT STARTED** | No feature implementation authorized |

## 3. Mandatory pre-G3 stabilization lane

This lane starts only after the user accepts the architecture/roadmap and confirms the current working-tree scope.

| ID | Work | Acceptance evidence |
|---|---|---|
| STAB-01 | Identify completed concurrent frontend/launch/database work; record fresh status/diff and approved scope | Owner-reviewed file list; no deletion/revert; current baseline established |
| STAB-02 | Review GSAP/Lenis provenance, versions, licenses, CSP, accessibility and runtime lifecycle | Dependency/license record; browser accessibility/performance smoke results |
| STAB-03 | Assess advisory fixes and update central package versions only with ADR/justification | No unaccepted High/Moderate known vulnerability, or documented accepted exception; full regression matrix |
| STAB-04 | Make local/CI vulnerable-package checks locale-independent and revisit NU1902/NU1903 suppression | Intentional failing fixture/command demonstrates gate failure; then passing clean scan |
| STAB-05 | Add characterization tests for current circulation and reservation behavior before refactoring | SQL Server last-copy, limit, return/fine and queue-race tests reproduce risks without weakening tests |
| STAB-06 | Record current SQLite schema/data role and safe backup strategy | No data mutation; isolated restore/check plan; tracked DB ownership decision |

## 4. Phase roadmap and gates

### Phase 2 — Design system and enterprise frontend shell (G3)

**Scope:** tokens, typography, light/dark/system themes, responsive layouts, accessible primitives/forms/tables/filters/dialogs/toasts/states; Member/Librarian/Admin shells. Preserve BFF and existing pages through incremental adapters. Kiosk is designed separately in Phase 15.

**Dependencies:** STAB-01–04; frontend owner review; accessibility baseline.

**Exit evidence:** component inventory and tokens; bUnit for primitives; executed Playwright keyboard/responsive/role-shell journeys; axe/contrast/target-size/reduced-motion checks; strict build/full tests; no regression to current routes. No duplicated competing motion/design system.

### Phase 3 — Advanced catalogue and bibliographic management (G4)

**Scope:** verify needed Work/Edition model, contributors/roles, publishers, collections/series/languages/subjects/keywords/formats/related works; optional MARC21/Dublin Core adapters after standards review; imports/exports.

**Dependencies:** G3; data inventory and Work/Edition/ISBN decision; Catalogue contracts.

**Exit evidence:** ISBN uniqueness at approved level; existing `Livre` compatibility; migration expand/contract review; known-answer imports; public/staff authorization; search regression/performance; no unnecessary migration.

### Phase 4 — Physical copies and inventory (G5)

**Scope:** copy identity, barcode/QR metadata, location hierarchy, condition/state history, movements, lost/damaged/maintenance, inventory sessions/scans/discrepancies/reconciliation.

**Dependencies:** G4; Physical Resources contracts; current stock/copy reconciliation dry run.

**Exit evidence:** one availability authority design implemented for managed copies; copy state transitions/history; `ExemplaireId` referential plan; duplicate scan/idempotency tests; parallel copy-state tests; no unapproved data rewrite.

### Phase 5 — Circulation and reservation engine (G6 part 1)

**Scope:** borrow/return/renewal, copy allocation, configurable policies, FIFO/approved priority, reservation offers/holds, expiry/reassignment/cancellation, overdue detection, authorized overrides.

**Dependencies:** G4/G5 physical authority; characterization tests; transaction isolation decision.

**Exit evidence:** real SQL Server tests for last copy, member limit, duplicate return/fine, reserved-copy denial, global FIFO rank, expiration/reassignment and outbox atomicity; current API compatibility; correct copy/fine state under failure.

### Phase 6 — Advanced automation and reservation jobs (G6 part 2)

**Scope:** relational outbox/inbox, background dispatcher, workflow definitions/versions, allowlisted conditions/actions, retries/backoff/DLQ/replay, approvals, scheduled expiry/reminders.

**Dependencies:** G5 event facts and transaction boundaries; worker/hosting design; notification port.

**Exit evidence:** business/outbox atomic commit, duplicate/out-of-order delivery, crash/lease recovery, retry/DLQ/replay idempotency, human approval/permission tests, no arbitrary code execution, reliable reservation expiry.

### Phase 7 — Fines and payments (G7)

**Scope:** configurable fine policies/caps/grace/exceptions/waivers, payment records, sandbox provider, signed webhooks, refunds, receipts, history and reconciliation.

**Dependencies:** G6 reliable events/idempotency; Finance contracts; sandbox and provider ADR.

**Exit evidence:** server-side amounts, signature/replay tests, idempotent callbacks/state ordering, one fine per loan, waiver/refund permissions, receipt access, reconciliation known-answer cases. No real payment without explicit authorization.

### Phase 8 — Digital Library and document management (G8)

**Scope:** PDF/EPUB ingestion, private storage, metadata/versions/editions/licenses, reader/progress/history, indexing pipeline, preview/download policies and audit.

**Dependencies:** G6 workers; BFF streaming limits; storage/parser/malware ADRs; Digital ACL model.

**Exit evidence:** malicious/oversized/path-traversal suite, current-license/cross-user tests, revoked access/index tests, no public-root private bytes, download-time authorization, parser/content validation, copyright policy.

### Phase 9 — MediaLib AI, RAG, semantic search and recommendations (G9)

**Scope:** provider abstraction/registry, embeddings/vector search/chunking/reranking/prompt registry/citations/evaluation/usage/cost/audit; member assistant, librarian copilot, metadata suggestions, predictive signals.

**Dependencies:** G8 ACL/index events; AI provider/data-residency/cost ADR; evaluation datasets; quotas.

**Exit evidence:** retrieval relevance/citation correctness, pre/post ACL isolation, revoked-content removal, prompt-injection/untrusted-document tests, hallucination evaluation, model/prompt/version logs with redaction, no autonomous sensitive action.

### Phase 10 — Analytics and business intelligence (G10)

**Scope:** KPI catalog, temporal projections, circulation/reservation/catalogue/digital/member/operational/acquisition metrics, freshness, exports and forecasting inputs.

**Dependencies:** G6 checkpoints/events; G9 approved aggregate signals; privacy/export policy.

**Exit evidence:** known-answer KPI data, duplicate/late-event handling, freshness metadata, export authorization/audit, cohort/privacy tests, transactional workload isolation and query/load budgets.

### Phase 11 — Acquisition intelligence (G11)

**Scope:** proposals, demand/gap analysis, budgets, approvals, orders, supplier sandbox if available, receiving and catalogue integration/history.

**Dependencies:** G10 demand analytics; Catalogue/Resources commands; approval permissions.

**Exit evidence:** human budget/order approval, concurrent budget tests, idempotent orders/receiving/partial receipts, rollback/compensation evidence, no AI auto-purchase, supplier authentication if implemented.

### Phase 12 — Events and community (G12)

**Scope:** events/clubs/workshops/conferences, registration/capacity/waitlist/attendance/feedback/notifications; preserve reviews/favorites and moderation/privacy.

**Dependencies:** G6 notifications; Engagement contracts; privacy policy.

**Exit evidence:** capacity/waitlist races, duplicate registration, attendance permissions, participant privacy, event reminders and feedback tests, responsive role journeys.

### Phase 13 — Gamification (G13)

**Scope:** opt-in challenges/goals/badges/achievements/progress/leaderboards/reward history and anti-abuse.

**Dependencies:** G12 privacy/Engagement model; approved progress events.

**Exit evidence:** idempotent progress/rewards, anti-abuse tests, opt-in/public visibility defaults, no private reading exposure, member accessibility journeys.

### Phase 14 — RFID and smart library (G14)

**Scope:** manufacturer-neutral HAL, device registration/auth/status, tag/scans/dedup/errors/monitoring, inventory/movement integration.

**Dependencies:** Physical Resources/Inventory contracts; actual reader/tag/SDK decision and test environment.

**Exit evidence:** duplicate/offline/invalid scans, revoked devices, adapter contract tests, monitoring. **Hardware PASS requires actual supported hardware evidence; otherwise mark `PENDING HARDWARE`, never PASS by simulator alone.**

### Phase 15 — Self-service kiosk (G15)

**Scope:** restricted kiosk shell, member identification, borrow/return/reservations/receipts, timeout/touch/accessibility/device monitoring/maintenance.

**Dependencies:** G5 circulation, G14 only if RFID is required for the selected identification flow (barcode flow may proceed independently), device/session design.

**Exit evidence:** member+device authorization, session leakage/timeout, duplicate requests, offline/network recovery, backend validation, receipt access, touch/keyboard/screen-reader journeys and maintenance mode.

### Phase 16 — Enterprise hardening and release readiness (G16)

**Scope:** full authz/MFA/session/CSRF/XSS/injection/upload/webhook/rate-limit/data-isolation/audit/secrets/backup-restore/dependency/privacy/observability/performance review.

**Dependencies:** all intended feature gates; external limitations explicitly accepted.

**Exit evidence:** clean Release build/format/full tests; SQL Server/concurrency/security/E2E/load results; isolated restore test; distributed-session/key decision; no unaccepted critical/High security issue; final report and fresh Git status. No commit/push/deploy without new explicit instruction.

## 5. Dependency graph

```mermaid
flowchart TD
  G0[G0 stable working tree] --> G2[G2 architecture approval]
  G1[Audit + findings] --> G2
  G2 --> STAB[Pre-G3 remediation]
  STAB --> G3[Design system]
  G3 --> G4[Catalogue]
  G4 --> G5[Physical resources + circulation]
  G5 --> G6[Outbox + automation]
  G6 --> G7[Fines + payments]
  G6 --> G8[Digital library]
  G8 --> G9[AI + RAG]
  G6 --> G10[Analytics]
  G9 --> G10
  G10 --> G11[Acquisition]
  G6 --> G12[Events + community]
  G12 --> G13[Gamification]
  G5 --> G14[RFID]
  G14 --> G15[Kiosk]
  G5 --> G15
  G7 --> G16[Hardening]
  G9 --> G16
  G11 --> G16
  G13 --> G16
  G15 --> G16
```

## 6. Standard verification and rollback

Until the vulnerability gate is fixed, every phase runs both the standard script and a manually evaluated vulnerability scan:

```bash
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_ROOT="$HOME/.dotnet"
./07-dev/verify.sh
dotnet list MediaLib.slnx package --vulnerable --include-transitive
```

Each change includes a rollback strategy appropriate to its scope:

- UI/code: restore the prior compatible behavior through a reviewed inverse change, never destructive Git commands on user work.
- Events/providers: disable new adapter/workflow through configuration; preserve durable records and avoid duplicate replay.
- Schema: application rollback to expand-compatible version; contract removals are later and separate. No destructive `Down()`.
- External operations: sandbox only; no real purchase/payment/hardware action to “test rollback.”

## 7. Final documentation obligation

`final-enterprise-report.md` is produced only after implementation exists. It must distinguish verified existing features, new features, missing/pending external capabilities, all file/database/API changes, security/AI/automation/digital/RFID/kiosk evidence, tests/performance, limitations, remaining work, release readiness and final Git status. The current Phase 0/1 work does not claim final enterprise completion.
