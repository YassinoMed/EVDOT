# Phase 0 Audit Addendum — Baseline Drift and Gate Correction

- **Date:** 2026-12-12
- **Author:** independent audit/planning pass
- **Reference baseline:** `main` @ `09a9eba9c7ebd35db09bc2602b84c9a0db51c8f9`
- **Purpose:** reconcile the verified baseline with concurrent changes and prevent an unsupported G0/G1 PASS

## 1. Objectives and scope

The objective was a complete read-only audit of the repository, followed by architecture, risks, dependencies and a detailed implementation roadmap. The audit used static source inspection and safe baseline build/test commands. No feature implementation, commit, push or intentional database operation was performed by this audit pass.

The resulting reports cover HEAD and the files as read at that time. The working tree subsequently became a moving target; this addendum defines exactly what is and is not certified.

## 2. Initial state and actual commands

Initial Git state:

```text
## main
 M .DS_Store
?? docs/
```

HEAD was `09a9eba`. Eight `docs/frontend` files were untracked user work. No application source modification was initially reported.

The default `dotnet` on PATH could not satisfy `global.json` (`10.0.404`). The required SDK was found under `$HOME/.dotnet` and used without changing repository configuration:

```bash
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_ROOT="$HOME/.dotnet"
dotnet --info
dotnet list MediaLib.slnx package
./07-dev/verify.sh
```

## 3. Tests executed and results

| Check | Actual result claimed by this audit |
|---|---|
| SDK | `10.0.404` resolved successfully |
| Restore | PASS |
| Release build, warnings as errors | PASS — 0 warnings, 0 errors |
| Format verification | PASS |
| Domain tests | 13 passed |
| Application tests | 15 passed |
| Architecture tests | 11 passed |
| Web component tests | 2 passed |
| SQLite API integration | 1 passed |
| Playwright E2E | 3 skipped because `E2E_BASE_URL` was absent |
| **Total executed test outcomes** | **42 passed, 3 skipped, 0 failed** |
| Vulnerability scan | High and Moderate advisories present |
| `verify.sh` final message | `VERIFY OK`, but invalid as a security gate because its locale-dependent grep missed French vulnerability output |

This audit does **not** claim the “152/0/3” result mentioned by the separately generated `phase-0-audit-report.md`; that run and its full output were not produced or independently verified by this pass.

The integration test uses a unique temporary SQLite file and deletes only that file on disposal (`tests/MediaLib.Api.IntegrationTests/SqliteApiFactory.cs`). It did not modify the tracked repository database.

## 4. Work completed

### Audit reports produced

- `01-audit/api-inventory.md`
- `01-audit/database-inventory.md`
- `01-audit/frontend-inventory.md`
- `01-audit/security-audit.md`
- `01-audit/integration-audit.md`
- `01-audit/test-baseline.md`
- `01-audit/git-baseline.md`

Two additional reports (`repository-audit.md` and `module-inventory.md`) appeared from concurrent work and were read as unverified drafts. Their later replacements were not overwritten by this audit.

### Architecture/planning reports produced

- `02-architecture/target-architecture.md`
- `02-architecture/domain-map.md`
- `02-architecture/module-contracts.md`
- `02-architecture/event-catalog.md`
- `02-architecture/data-governance.md`
- `02-architecture/architecture-decisions.md`
- `00-governance/dependency-register.md`
- `09-testing/test-strategy.md`
- `MASTER-ROADMAP.md`
- `MASTER-PROGRESS.md`
- `MASTER-RISK-REGISTER.md`
- `MASTER-DECISIONS.md`

Three read-only exploration subagents were attempted, but all failed at the provider/router level (429 or queue timeout) and returned no investigation results. The evidence above comes from direct local inspection and commands.

## 5. Concurrent drift observed

After the initial status, the working tree changed repeatedly. Observed examples include:

- tracked modifications to `launch-frontend.sh`, `src/MediaLib.Api/medialib.db`, `src/MediaLib.Domain/Errors/ErreursMetier.cs`, `src/MediaLib.Web/Bff/BffProxy.cs`, `03-decisions/README.md` and multiple frontend Razor/CSS files;
- new motion/GSAP/Lenis assets and ADR 0013;
- new AI-assistant draft entities/services/ports/DTO;
- numerous new CRUD tests and reports;
- repeatedly replaced enterprise audit documents and a separately generated phase report.

At one later observation, `git status --porcelain=v1 -uall` reported 86 entries. This is a point-in-time observation, not a final count. A separate Web host and other OpenCode/dotnet activity were visible. This audit did not terminate those processes or revert any changes.

All such work is preserved but excluded from the verified HEAD baseline until the integration owner reviews it.

## 6. Material corrections to the concurrent phase report

The separately generated `phase-0-audit-report.md` cannot be accepted as gate evidence in its observed form because:

1. It states “DB untouched” and `G0 PASS`, while `src/MediaLib.Api/medialib.db` is modified and WAL/SHM files appeared.
2. It states that no AI files exist while new assistant draft files are present in the working tree. The statement is true only for HEAD, not for the changing tree.
3. It describes borrowing as using a serializable transaction, but `EfTransactionManager.BeginSerializableTransactionAsync` currently calls parameterless `BeginTransactionAsync(ct)`, which uses provider-default isolation.
4. It reports 22 routes, whereas the HEAD page inventory contains 24 `@page` directives including `NotFound`.
5. Its later test count and gate assertions belong to a different, changing tree and are not independently reproduced here.

These are evidence-scope corrections, not an instruction to delete or overwrite the other report.

## 7. Risks and known limitations

- High/Moderate dependency advisories are present, and the vulnerability gate can false-PASS by locale.
- No real SQL Server/concurrency suite executed; the “serializable” Application test uses a fake.
- Copy allocation, reservation queues, duplicate returns/fines and reservation rank have concrete integrity risks documented in `database-inventory.md`.
- Only one SQLite API smoke test ran; authorization/BFF/security coverage is thin and all three E2E scenarios skipped.
- BFF session/cache/key persistence is not deployment-ready; payment is simulated; no outbox/worker exists in HEAD.
- Concurrent frontend and AI/database changes have not received an integration-owner review in this pass.
- No live payment, email, AI, RFID, SQL Server, backup/restore, hardware or production integration evidence was produced.

Full details and mitigations are in `MASTER-RISK-REGISTER.md`.

## 8. Acceptance criteria and gate decision

| Criterion | Decision |
|---|---|
| Initial Git state recorded | PASS |
| Existing work preserved | PASS — no reset/clean/restore/delete/commit/push by this audit |
| HEAD build/test/format baseline recorded | PASS with skipped E2E explicitly reported |
| Failures/vulnerabilities not hidden | PASS — false `VERIFY OK` called out |
| Nine inventory/audit areas covered | PASS for HEAD/static evidence |
| Stable current working tree audited | **BLOCKED** — concurrent source/test/docs/database writes continue |
| Database certified unchanged | **BLOCKED** — tracked DB changed concurrently; no global “untouched” claim |
| Architecture/risks/dependencies/roadmap prepared | PASS as proposals |
| G0 Git/database protection | **BLOCKED pending owner confirmation and fresh baseline** |
| G1 read-only audit | **COMPLETE FOR HEAD; CURRENT WORKTREE RE-AUDIT REQUIRED** |
| G2 architecture approval | **PENDING HUMAN REVIEW** |
| Feature implementation | **NOT AUTHORIZED / NOT STARTED** |

## 9. Modified files attributable to this audit

Only new Markdown files under `docs/enterprise/` listed in sections 4 and this addendum were intentionally created by this pass. Standard build/test artifacts were generated under `bin/`, `obj/` and `TestResults/`. No application source, test source, project configuration, migration or database content was intentionally edited by this pass.

No commit or push occurred.

## 10. Next dependencies

1. Pause or finish the concurrent implementation sessions and identify the integration owner.
2. Confirm which source/database/AI/motion/test changes are intentional and must be preserved.
3. Capture a fresh full Git status/diff and run a new baseline on that stabilized tree.
4. Review the new AI-assistant draft separately; do not infer RAG/provider completeness from file names.
5. Review/approve or revise the architecture and open decisions, then execute pre-G3 stabilization before any feature phase.

## 11. Post-arbitration baseline attempt

After the user selected “Stabiliser le dépôt”, a second full `./07-dev/verify.sh` run was attempted on the then-current working tree with Git status captured before and after.

- No Git-status difference was produced by the command itself.
- Restore succeeded.
- **Strict build failed** with `CS9113` in `src/MediaLib.Infrastructure/Assistant/AssistantContextBuilder.cs:20`: the primary-constructor parameter `horloge` is unread.
- Because `verify.sh` uses `set -e`, format, tests and the vulnerability step did not run in this second attempt. No current-tree test count is claimed.
- The earlier HEAD result remains 42 passed / 3 skipped; it must not be presented as the result for this draft worktree.
- Subsequent inspection showed another new file, `src/MediaLib.Infrastructure/Assistant/AssistantIndexer.cs`, proving that concurrent writes were still occurring despite the stabilization request.

### Assistant draft scope verified statically

The current draft adds six assistant-related DbSets/configurations (a potential 25-table model including Identity versus 19 in HEAD), Application ports/services, Infrastructure stores/context/indexing code and raw SQL schema initialization. `AssistantSchemaInitializer` operates outside the EF migration history. `EfAssistantIndexStore.RemplacerAsync` deletes existing index rows before inserting replacements and therefore requires a controlled staging/rebuild/idempotency review before use.

At the time of those searches, no assistant registration was found in `src/MediaLib.Api/Program.cs` or `InfrastructureServiceCollectionExtensions.cs`, and no assistant endpoint, Blazor page or assistant test file was found. A later final Git capture then showed these composition-root files being modified and new `Features/Assistant/` plus `AdminAssistantEndpoints.cs` appearing. The assistant is therefore a continuously changing draft, not a verified, usable AI/RAG capability, and it has received no G9 security approval.

### Updated gate decision

- **G0 remains BLOCKED:** writes continued after the user selected stabilization, and the tracked database is still modified.
- **Current-tree baseline: FAIL:** strict build stops on `CS9113`; tests were not run.
- **G1 remains HEAD-complete / current-worktree blocked.**
- **G2 remains pending human review; no feature implementation is authorized by this audit.**

The required next action is still to pause/finish the other writing session. Only then can a third stable baseline and current-tree audit be meaningful.
