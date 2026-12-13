# Test Strategy — MediaLib Enterprise

- **Status:** proposed verification contract for all implementation phases
- **Baseline:** 42 passed, 3 E2E skipped; dependency scan has findings; current concurrent drift needs a fresh run

## 1. Principles

1. Never weaken, disable or rewrite an existing test merely to obtain a pass.
2. Characterize existing behavior before refactoring; expose bugs with a named regression test first.
3. Use fakes for Domain/Application logic, real SQL Server for provider/concurrency behavior, and real browser journeys for UI/accessibility.
4. Distinguish `PASS`, `FAIL`, `BLOCKED`, `NOT RUN` and `PENDING EXTERNAL`. Skipped tests are not passes.
5. No destructive database reset, production migration, real payment or unauthorized external call is a test prerequisite.
6. Record exact command, SDK/environment, scope, counts, skips, artifacts and working-tree state in each phase report.

## 2. Test layers

| Layer | Existing framework | Required enterprise use |
|---|---|---|
| Domain unit | xUnit + Shouldly | Invariants, state machines, fine/policy calculations, permission rules |
| Application unit | xUnit + fakes | Use-case orchestration, outcomes, idempotency logic, event creation, ownership |
| Architecture | NetArchTest | Existing layer rules + module boundaries/no cross-module entity or DbSet access |
| Database integration | EF + SQL Server/Testcontainers; SQLite supplemental | Migrations, constraints, queries, transaction isolation, concurrency, outbox/inbox |
| API integration | `WebApplicationFactory` | Contracts, ProblemDetails, authorization matrix, ownership, rate limits, uploads/webhooks |
| BFF/security integration | ASP.NET test host/browser as appropriate | Cookies, CSRF, refresh/revocation, headers, session lifecycle, proxy streaming |
| Component | bUnit | Rendering, validation, keyboard/focus semantics, states, reusable controls |
| E2E | Playwright | Visitor/member/librarian/admin/kiosk journeys, responsive and reduced motion |
| Accessibility | axe + keyboard/manual assistive checks | WCAG 2.2 AA contrast, labels, focus, targets, reflow, dialogs, reader/kiosk |
| AI evaluation | Versioned datasets + code/model graders | Retrieval relevance, citations, ACL isolation, prompt injection, hallucination/cost |
| Performance/load | Selected tool after ADR; no framework assumed | Catalogue, dashboard, downloads, jobs, p50/p95/p99, freshness, memory/queue depth |
| Hardware/provider | Sandbox + supported physical device where required | Payment/webhooks, RFID/scans; simulator evidence labelled separately |

## 3. Mandatory circulation characterization suite

Before changing current circulation implementation, add failing/regression coverage for:

- N parallel borrows against one eligible copy → exactly one success and consistent loan/copy/counter/outbox state.
- Parallel borrows by one member at the loan limit → never more than five active loans.
- A reservation offer for member A → member B cannot borrow the held copy; A can honor it within policy.
- Parallel reservation creation by one member → no duplicate active reservation and no limit overflow.
- Global FIFO rank with multiple members and stable tie-breaking; configurable priority only if authorized.
- Expiry/reassignment while return/borrow/cancel occurs → one valid winner, no double allocation.
- Duplicate return requests → one return, one stock restoration and at most one fine.
- Renewal versus new reservation → queue policy is respected.
- SQLite tests may supplement, but SQL Server is required for gate evidence.

## 4. Security matrix

Every route/module declares anonymous/member/staff/admin/device expectations and tests allowed + denied cases. Include:

- Cross-member 404/403 policy as intentionally specified; no resource enumeration.
- Role/permission changes, deactivated/locked accounts, refresh reuse and session revocation.
- BFF `HttpOnly`/`Secure`/`SameSite`, mutation without CSRF rejected, token never in browser payload/storage.
- Security headers/CSP, trusted forwarded-header behavior, rate-limit partitions and generic auth failures.
- Upload extension/content/size/path/parser attacks and download-time cross-user denial.
- Webhook invalid signature/replay/out-of-order/idempotency; no frontend payment trust.
- Logs/events/analytics/AI responses contain no passwords, tokens, private document bodies or unauthorized reading history.

## 5. Automation and integration reliability

- Business state and outbox commit/rollback atomically.
- Worker crash, lease expiry, bounded retry/backoff, poison message/DLQ and authorized replay.
- Duplicate and out-of-order delivery for every consumer; side effects remain idempotent.
- Payment, receiving, RFID and kiosk retries return the original outcome without duplicate effects.
- Backup **and isolated restore** are tested separately; never overwrite the only database.

## 6. AI/RAG evaluation gate

Use versioned public/member/staff/restricted fixtures and adversarial documents. Measure:

- Retrieval relevance and permission-filter recall/precision.
- Citation correctness and support for each factual source-based claim.
- Cross-user/cross-role denial, including IDs embedded in prompts and revoked ACL revisions.
- Prompt injection in documents/tool outputs; retrieved instructions are treated as untrusted.
- Hallucination/refusal behavior and fallback when provider is unavailable/over quota.
- Model/prompt/index/chunk versions, usage/cost and sensitive-log redaction.
- Proof that AI cannot waive fines, pay/refund, approve purchases, change roles or delete data.

## 7. Frontend and accessibility gate

- bUnit for each primitive and important state/interaction, not only snapshot markup.
- Executed Playwright journeys per role, mobile/desktop breakpoints, network/API failures and duplicate submissions.
- Keyboard-only navigation, focus trap/restore, visible focus, accessible names/descriptions, live regions.
- Contrast and 200%/400% zoom/reflow, touch targets, reduced motion and screen-reader smoke on critical flows.
- Third-party motion disabled does not hide content or block navigation; CSP and enhanced-navigation lifecycle are tested.

## 8. Performance and load gate

Before claiming performance, record dataset size, provider, hardware/environment, concurrency, duration and warmup. Measure catalogue search, staff dashboards, document access, outbox/workers and analytics separately from critical writes. Track p50/p95/p99, error rate, memory, DB queries and event freshness/queue depth. No p95 target is claimed from the current one-second SQLite smoke test.

## 9. Standard commands and artifact rules

```bash
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_ROOT="$HOME/.dotnet"
dotnet build MediaLib.slnx -warnaserror -c Release
dotnet format MediaLib.slnx --verify-no-changes
dotnet test MediaLib.slnx --no-build -c Release
dotnet list MediaLib.slnx package --vulnerable --include-transitive
```

Until `verify.sh` is fixed, its `VERIFY OK` line is insufficient; manually evaluate the vulnerability output. Future test runs should use unique TRX/log filenames per project and retain summarized counts plus environment metadata. Coverage tools, load tools or new packages require the repository's dependency justification rule.

## 10. Phase evidence template

Each phase report records objectives, initial state, scoped files, tests added, exact commands, pass/fail/skip counts, security controls, migration/data effects, performance where relevant, risks/limitations, acceptance criteria, rollback and next dependencies. No phase is marked complete based only on a successful build.
