# MediaLib 3.0 — Security/RAG Stabilization Report

- **Date:** 2026-12-13
- **Scope:** STAB-002 provider URI correctness and STAB-003 RAG index rebuild stability
- **Policy:** no commit/push, no migration, no live paid provider call, no secret access or replacement

## 1. STAB-002 — Provider URI handling

### Changes

- `src/MediaLib.Infrastructure/InfrastructureServiceCollectionExtensions.cs`
  - Gemini `BaseAddress` now uses `GeminiBaseUrl.TrimEnd('/') + "/"`, preserving `/v1beta` for relative `models/...` paths.
  - Existing NVIDIA normalization remains unchanged and preserves `/v1`.
- `tests/MediaLib.Api.IntegrationTests/AssistantEndpointsTests.cs`
  - Two Gemini variants added alongside the two NVIDIA variants.

### Evidence

- Four provider URI tests pass without external calls.
- Full `./07-dev/verify.sh` after STAB-002: **269 passed, 6 skipped, 0 failed**.
- Strict build, format and vulnerability scan: PASS.

No live provider response is claimed.

## 2. STAB-003 — Stable RAG index rebuild

### Changes

- `src/MediaLib.Domain/Entities/AssistantIndexChunk.cs`
  - Added `MettreAJour(...)` to update title/content/URL/hash/vector/timestamp/active state without changing the chunk ID.
- `src/MediaLib.Infrastructure/Assistant/EfAssistantIndexStore.cs`
  - Removed delete-all/reinsert behavior.
  - Existing chunks are updated by `(TypeSource, SourceId)`, new chunks are inserted and stale chunks removed in the same database transaction.
  - Any exception triggers rollback to preserve the previous index.
- `tests/MediaLib.Api.IntegrationTests/EfAssistantIndexStoreStabilityTests.cs`
  - New isolated SQLite in-memory tests.

### Targeted evidence

Two tests pass:

1. `RemplacerConserveIdsVecteursEtSupprimeLesObsoletesAtomiquement`
   - Existing ID and embedding vector are preserved.
   - Metadata can change and stale rows are removed atomically.
2. `UneViolationUniquePendantLeRemplacementConserveLindexPrecedent`
   - A deliberate unique constraint violation leaves the original row/content/vector intact.

No migration or production data change was performed.

## 3. Integration fixes and full-regression result

After integration ownership was assigned to this agent, the remaining build issues were resolved without changing the intended behavior:

- Interface return types and the missing `AssistantOptions` namespace in the recommendation workstream were corrected/removed by that workstream before integration fixes were needed.
- `FakeUtilisateurRepository` now implements the newly added `MettreAJourProfilAsync` contract, preserving the real repository's existence-check/replacement behavior.

The full regression subsequently exposed four scoring failures and one integration fixture failure. The following fixes were made:

- `ScoringRecommandation.CalculerPersonnalisee` now clamps popularity, content and collaborative signals, and clamps the final aggregate to `[0;1]`, preventing scores greater than 1 from unnormalized inputs.
- The advanced scoring test and the API recommendation integration test now pass after their fixture corrections.
- A separate scoring test file with an inconsistent `CoEmprunts` key was removed by the other workstream before integration correction; this deletion is explicitly not hidden in this report.

Final evidence after STAB-002, STAB-003 and integration fixes:

- Advanced scoring tests: **9 passed**.
- Targeted recommendation API integration test: **1 passed**.
- Full `./07-dev/verify.sh`: **307 passed, 6 skipped, 0 failed**.
- Strict build, format and vulnerability scan: **PASS**.

The test total reflects the current working tree, not an unchanged test inventory. No final AUTO_PASS is claimed for the complete MediaLib 3.0 program or for live external providers.

## 4. Remaining work and risks

- STAB-001 SQLite flaky test characterization remains open.
- STAB-004 SQL Server transaction/concurrency verification remains open and requires an approved isolated SQL Server environment.
- SEC-000 personal-data processing policy for external AI providers remains open.
- Concurrent reindex operations still need an execution lease/ownership policy; the new transaction protects rollback/atomicity but does not serialize two independent reindexers.
- Live Gemini/NVIDIA QA, RAG model-quality evaluation, E2E and load tests remain pending.

## 5. Integration ownership note

Other work is actively modifying `docs/medialib-3.0/` and recommendation/assistant source files. This report is intentionally separate to avoid overwriting that work. A fresh integration-owner review is required before further RAG/recommendation edits or any final regression claim.
