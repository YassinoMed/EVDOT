# MediaLib Enterprise — Master Risk Register

- **Status:** active initial register
- **Date:** 2026-12-12
- **Scales:** Critical/High/Medium/Low impact; status Open/Mitigating/Accepted/Closed

| ID | Risk / verified evidence | Impact | Probability | Response / target gate | Status |
|---|---|---|---|---|---|
| R-001 | Concurrent tracked frontend/launch and `medialib.db` changes appeared after initial status (`git-baseline.md`) | High | Observed | Preserve all files; identify owner/scope; fresh baseline before edits | **Open — G0 blocker** |
| R-002 | High/Moderate NuGet advisories affect Identity, Bcl.Cryptography and Validation | High | Observed | Central-version advisory review/update + full regression; ADR if dependency decision | Open — pre-G3 |
| R-003 | `verify.sh`/CI grep English text; French CLI yields `VERIFY OK` with vulnerabilities | High | Observed | Locale-independent fail test in local and CI; review NU1902/NU1903 suppression | Open — pre-G3 |
| R-004 | `BeginSerializableTransactionAsync` uses provider default isolation | High | Observed in code | Characterize race, then explicit provider-supported isolation/atomic transitions and SQL Server tests | Open — G5 blocker |
| R-005 | Aggregate stock, copy state and reservation offer can diverge; loan can continue without copy | High | Likely under races/specific states | One availability authority + physical allocation + queue hold + concurrency tests | Open — G4/G5 |
| R-006 | Member reservation list computes rank from member subset, not full queue | Medium | Deterministic code path | Regression test with multiple members; compute queue projection from full ordered queue | Open — G5 |
| R-007 | No loan concurrency token and non-unique `Amendes.EmpruntId`; duplicate returns/fines possible | High | Under concurrency | Idempotent return, unique constraint after data review, parallel tests | Open — G5/G7 |
| R-008 | `Emprunts.ExemplaireId` has no FK | High for integrity | Existing schema | Inspect orphan data without mutation; additive FK/migration plan and tests | Open — G4 |
| R-009 | Reservation duplicate/limit checks lack transaction/unique active constraint | High | Under concurrency | Queue revision/transaction/constraint + race tests | Open — G5 |
| R-010 | No outbox, background worker, scheduler or DLQ; reservation expiry is not run | High | Certain | Relational outbox/inbox + hosted worker + retry/DLQ tests | Open — G6 |
| R-011 | Member `payer` directly marks fine paid without provider proof | High if treated as real | Certain | Label simulation; provider sandbox + signed server confirmation/idempotency | Open — G7 |
| R-012 | BFF sessions/tokens use in-memory cache; refresh locks are process-local | High for deployment | Certain on restart/multi-instance | Single-instance constraint; protected distributed store + shared refresh/revocation tests | Open — G16 |
| R-013 | Data Protection key persistence is not configured | High for deployment | On restart/multi-instance | Persistent protected key ring and restore/rotation tests | Open — G16 |
| R-014 | Web/BFF lacks API-equivalent security headers/CSP, rate limits and trusted forwarded-header policy | Medium/High | Deployment-dependent | Web hardening + header/CSRF/rate-limit/proxy tests; trusted proxy configuration only | Open — G3/G16 |
| R-015 | BFF buffers entire uploads before API size checks | Medium/High for DoS | Under large requests | Streaming + early BFF/Kestrel/API limits + load/malicious tests | Open — before G8 |
| R-016 | TOTP secrets and serialized BFF tokens lack application at-rest encryption/key rotation | High if datastore disclosed | Deployment-dependent | Threat model, protected storage/key rotation, no logs/secrets | Open — G16 |
| R-017 | Audit covers mutations only; no retention/tamper evidence/sensitive-read governance | Medium/High | Certain | Audit classification, sensitive-read events, retention/tamper design and authorization tests | Open — G16 |
| R-018 | HIBP fails open on outage/non-success/timeout | Medium | External outage | Monitor/risk acceptance; do not claim guaranteed screening; consider bounded caching | Open — security review |
| R-019 | Only one SQLite API smoke test; no real concurrency/security matrix; 3 E2E skipped | High for false confidence | Certain | SQL Server/API/BFF/security/E2E matrices; skipped tests never count as pass | Open — every gate |
| R-020 | Same TRX filename is overwritten across test projects; no measured coverage percentage | Medium | Observed | Unique artifacts + coverage reporting without weakening tests | Open — test infrastructure |
| R-021 | SQLite staff pagination and Application mappers load full lists/N+1 user lookups | Medium/High at scale | With data growth | Query projections, pagination, representative load tests/p95/p99 budgets | Open — G10/G16 |
| R-022 | FTS5 catches all SQLite exceptions and may present outages as empty results | Medium | On SQLite errors | Differentiate missing index from failure, observable degradation and tests | Open — hardening |
| R-023 | Concurrent GSAP/Lenis assets have no approved provenance/license/CSP/a11y/performance review in this audit | High | Observed | Owner and dependency review, browser evidence, preserve files | Open — G3 blocker |
| R-024 | No payment/email/SMS/AI/RFID/external catalogue integrations exist | High if claimed complete | Certain | Provider ports/fakes/sandbox; evidence-specific gates | Open — respective phases |
| R-025 | Future RAG may leak restricted documents or obey injected content | Critical potential | Without controls | ACL pre/post filters, separate indexes as needed, citations, injection/evaluation/redaction tests | Open — G9 blocker |
| R-026 | Future analytics/gamification may expose private reading activity | High | Without controls | Private defaults, opt-in sharing, cohort thresholds/export audit/privacy tests | Open — G10/G12/G13 |
| R-027 | Future migrations may destroy/lock existing data; only full create/drop migration exists | Critical potential | If mishandled | Expand/contract, dry-run/backfill/counts/index-lock/rollback/restore reviews | Open — every DB phase |
| R-028 | No real backup restore has been tested | High for recovery | Until tested | Isolated restore including docs/keys/outbox and integrity/access checks | Open — G16 |
| R-029 | Hardware availability/standards/SDKs are unknown | Medium/High for schedule | Unknown | Keep RFID `PENDING HARDWARE`; simulator is contract evidence only | Open — G14 |
| R-030 | No-commit policy increases loss risk during long enterprise work | Medium | Ongoing | Preserve working tree, frequent external/user-approved backups and phase diffs; never auto-commit | Open — process |
| R-031 | Concurrent assistant draft fails strict build (`CS9113`) and adds six EF entity configurations plus raw SQL schema initialization outside migrations | High | Observed | Pause/owner-review draft, make build green before tests, review staging/rebuild/ACL/provider contracts and migration governance | **Open — current baseline blocker** |

## Risk acceptance rules

- A risk is closed only by observable mitigation and test evidence, not by moving it to a later phase.
- External/provider/hardware limitations remain explicitly pending if evidence is unavailable.
- No critical/High security issue may be silently accepted. Exceptions require documented owner, rationale, expiry and compensating controls.
- New risks discovered in a phase are added before its gate decision; the register is reviewed in every phase report.
