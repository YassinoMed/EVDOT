# MediaLib Enterprise — Master Decisions

- **Status:** decision register for G2 review
- **Rule:** existing ADR 0001–0012 remain authoritative; proposed enterprise decisions do not authorize implementation

## 1. Decisions already established by the repository

- Modular monolith + Clean Architecture (ADR 0001).
- Minimal API vertical slices and explicit Application services, no MediatR (ADR 0002/0003).
- Short JWT + hashed rotating refresh tokens (ADR 0004).
- BFF with HttpOnly cookie and server-side tokens (ADR 0005).
- Blazor Auto hosting (ADR 0006).
- SQL Server reference, SQLite local/test provider differences (ADR 0007/0011).
- Existing validation/history/account policies (ADR 0008–0010).
- Extended catalogue/circulation/reservation/fine/review/audit features (ADR 0012).

## 2. Decisions requiring human review now

| ID | Question | Proposal / default | Status |
|---|---|---|---|
| D-001 | Is the current working tree stable and which concurrent changes are intentional? | Preserve everything; owner identifies scope before any edit | **OPEN — G0 blocker** |
| D-002 | What is the role/state of tracked `medialib.db` and its WAL files? | Do not inspect/mutate/revert until owner confirms; then safe isolated schema/data review | **OPEN — G0 blocker** |
| D-003 | Should concurrent GSAP/Lenis work become the frontend baseline? | Adopt only after license/provenance/CSP/a11y/performance and owner review | OPEN — G3 blocker |
| D-004 | Are 13 logical modules within current projects accepted? | Accept logical boundaries, no microservices/new project per domain | OPEN — G2 |
| D-005 | Does `Livre` map primarily to an Edition? | Introduce Work + Edition compatibility; ISBN remains edition-level | OPEN — G4 |
| D-006 | What does a reservation target? | Edition queue; specific copy/allocation assigned when offered | OPEN — G5 |
| D-007 | Can legacy aggregate-only stock remain temporarily? | Yes behind one Circulation policy after reconciliation, with explicit migration/backfill plan | OPEN — G4/G5 |
| D-008 | Must late fines be immediate on return? | Yes initially via synchronous Finance Application command in same transaction; events for side effects | OPEN — G5/G7 |
| D-009 | Is relational outbox/inbox sufficient initially? | Yes; no broker until demonstrated need and ADR | OPEN — G6 |
| D-010 | Which permissions own overrides/waivers/refunds/budgets/exports/replay/devices? | Separate named permissions mapped to authorized roles; no broad implicit grant | OPEN — security design |
| D-011 | Is single-instance BFF acceptable for initial implementation? | Yes, documented; multi-instance blocked until cache/key/refresh/session design is proven | OPEN — G16 |
| D-012 | Which dependency versions remediate current advisories without regressions? | Assess official fixed versions, central update + full tests, ADR/justification | OPEN — pre-G3 |
| D-013 | What data retention/export/erasure obligations apply? | No periods invented; data owner supplies policy before analytics/AI/release | OPEN — governance |
| D-014 | Which AI/provider/model/vector store and data-residency/cost limits are allowed? | No provider selected; fake first, external only after ADR and security evaluation | OPEN — G9 |
| D-015 | Which payment provider/sandbox and regions/currencies are required? | No real payment; provider selected only in Phase 7 | OPEN — G7 |
| D-016 | Which document storage/parser/malware scanner is available? | Private local/provider abstraction; quarantine when scanner unavailable, no claim of scanning | OPEN — G8 |
| D-017 | Which RFID reader/tag standards/SDK and kiosk identification flow are supported? | Hardware pending; barcode-only kiosk may proceed independently | OPEN — G14/G15 |

## 3. Proposed decisions documented for approval

See `02-architecture/architecture-decisions.md` for ENT-DR-001–ENT-DR-016, including module boundaries, availability authority, events, API compatibility, schema governance, provider boundaries, AI restrictions and baseline stabilization.

## 4. Decision-change protocol

1. Record context, alternatives, consequences and verification in the repository ADR style.
2. Identify affected modules/data/API/frontend/tests and rollback.
3. Obtain human approval before structural implementation or new dependencies.
4. Update `MASTER-ROADMAP.md`, risk register and affected contracts.
5. Never silently resolve a specification ambiguity in code; record assumptions/decisions in the appropriate journal/ADR.
