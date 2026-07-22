# Stabilize Core Platform — Requirement Traceability

Each OpenSpec requirement is classified by stabilization priority and mapped to an automated test or operational verification. `Planned` entries become executable in the phase indicated by the task plan; baseline entries already exist.

Priority definition:

- **P0:** blocks any public/production release because it risks unauthorized access, credential compromise, data loss/corruption or known high-severity exposure.
- **P1:** required for stabilization because it affects correctness, recoverability, maintainability or operational reliability.
- **P2:** important quality improvement that does not independently block a controlled internal build.

## secure-account-access

| Requirement | Priority | Verification |
| --- | --- | --- |
| Authenticated server-side identity | P0 | Passed: HTTPS E2E compares sanitized 401 for missing/invalid sessions; integration regressions reject forged `userId` (task 4.10). |
| Safe session lifecycle | P0 | Integration/E2E: login rotates session; logout and reset invalidate it; production key persistence smoke test (tasks 4.1, 9.4). |
| Adaptive password hashing | P0 | Unit/integration: new hash format and transparent upgrade of a valid legacy SHA-256 credential (tasks 4.2, 4.10). |
| Secure password recovery | P0 | Passed: HTTPS E2E verifies unknown-account parity, expiry, single use, token hashing, session invalidation and login with the new password (tasks 4.3, 4.10). |
| Abuse and request-forgery protection | P0 | Passed: HTTPS E2E verifies 429/Retry-After before credential evaluation and rejects authenticated mutation without antiforgery while preserving storage (tasks 4.4, 4.10). |
| Minimal account disclosure | P0 | Passed: source regression and HTTPS E2E prove `/api/users` and `/api/auth/local` unavailable without PII disclosure; family invites remain name/email only (tasks 4.8, 4.10). |

## tenant-data-authorization

| Requirement | Priority | Verification |
| --- | --- | --- |
| Owner-scoped resource access | P0 | Passed: parameterized repository coverage plus HTTPS E2E compare foreign/missing transaction deletion and preserve the foreign row (tasks 4.5, 4.6, 4.10). |
| Sync ownership enforcement | P0 | Integration: forged sync envelope/payload owner fails without cross-tenant mutation (tasks 6.3, 6.9). |
| Household role authorization | P0 | Passed: HTTPS E2E denies member role escalation, preserves the role and returns no membership data to outsiders (tasks 4.7, 4.10). |
| Non-enumerable authorization responses | P0 | Passed: HTTPS E2E compares status/body for foreign and absent transaction/household identifiers without cross-tenant mutation or disclosure (task 4.10). |
| Ownership integrity in storage | P0 | PostgreSQL integration: invalid/missing owner violates FK/constraint and rolls back atomically (tasks 3.5, 3.8). |

## reliable-offline-sync

| Requirement | Priority | Verification |
| --- | --- | --- |
| Bidirectional synchronization | P0 | Multi-device integration/E2E: empty cache bootstrap plus cursor-based incremental pull (tasks 6.2, 6.9). |
| Idempotent push processing | P0 | Integration: retry after committed/lost response returns same receipt without duplicate data (tasks 6.3, 6.9). |
| Recoverable local queue | P1 | Vitest: operation compaction, create+delete cancellation, receipt pruning and retained failures (tasks 1.6, 6.5). |
| Explicit conflict handling | P0 | Multi-device integration: obsolete version returns authoritative conflict and preserves committed data (tasks 6.4, 6.9). |
| Bounded and observable sync batches | P1 | Integration: item/body/time limits and mixed per-item results without internal details (tasks 6.3, 6.9). |
| Honest synchronization status | P1 | Component/unit: failed/conflict/in-flight item prevents “Tudo sincronizado” (tasks 1.6, 6.7). |

## financial-data-correctness

| Requirement | Priority | Verification |
| --- | --- | --- |
| Lossless financial entry classification | P0 | Passed: HTTPS E2E and PostgreSQL integration preserve all four kinds; migration tests retain backfill counts/sums (tasks 1.4, 3.3, 5.1). |
| Complete transaction round trip | P0 | Server contract passed: HTTPS E2E preserves `details`, amount, date and type through create, update, read, import and push; empty-cache pull remains assigned to task 6.2 (tasks 1.4, 3.4, 5.1, 6.2). |
| Correct month comparison | P1 | Passed: deterministic Vitest domain/component coverage supplies the complete active-user dataset and compares civil `YYYY-MM` periods, including the December-to-January rollover (tasks 1.4, 5.2). |
| Stable existing projection | P1 | Passed: xUnit/Vitest domain, application and Dashboard regressions scope fixed expenses to the selected civil reference month; HTTP contracts require `year`/`month` and repositories receive the bounded period (tasks 1.4, 5.3). |
| Income budget categorization | P1 | Passed: creation/edit forms preserve optional income category; sync payload, application and HTTPS/PostgreSQL E2E retain it; Dashboard component counts only matching income once within the selected month (tasks 1.4, 5.4). |
| Local civil date correctness | P1 | Passed: shared civil clock helper, characterization and component regressions preserve the Manaus day after 20:00, refresh transaction defaults across midnight and select the local dashboard month at a UTC boundary (tasks 1.6, 5.5). |
| Deterministic recent ordering | P2 | Passed: shared immutable ordering uses occurrence date descending, creation timestamp descending and ID ascending; Dexie and dashboard regressions prove newest-first snapshot, stable ties, visible limit and pagination (tasks 1.6, 5.6). |
| Actionable and accurate CSV import | P1 | Passed: Vitest/component regressions keep invalid-file feedback visible and announced through reset/cancel, accept a corrected CSV, preserve same-type duplicate detection and distinguish equal income/expense rows by financial kind (tasks 1.6, 5.7). |
| Consistent category lifecycle | P1 | Passed: application, PostgreSQL repository/sync, IndexedDB and component tests enforce one defaults source and the explicit delete-in-use rule (tasks 1.4, 3.6, 5.8). |

### Phase 5 regression coverage

| Task | Unit / application | Integration / migration | Component |
| --- | --- | --- | --- |
| 5.1 Financial kind and details round trip | Domain/use-case and client payload tests | PostgreSQL repository plus HTTPS create/update/read/import/sync E2E | Dashboard details view |
| 5.2 Complete month comparison | Finance-domain month and year-rollover tests | Not applicable: deterministic calculation consumes an injected complete snapshot | Dashboard insights |
| 5.3 Reference-period projection | .NET domain/application and front-end domain tests | Repository query receives the bounded civil period | Dashboard projection |
| 5.4 Categorized income budget | Transaction use-case and client payload tests | HTTPS/PostgreSQL round trip | Transaction form and Dashboard budget actual |
| 5.5 Local civil dates | Injected clock unit tests | Not applicable: date-only behavior is client-local | Transaction form and Dashboard month boundary |
| 5.6 Deterministic recent ordering | Pure immutable comparator test | IndexedDB snapshot characterization | Dashboard visible limit and pagination |
| 5.7 Accurate CSV feedback and duplicates | Parser/candidate unit tests | Not applicable: import preview is client-local; persisted kinds are covered by 5.1 | Import panel recovery |
| 5.8 Category lifecycle | Application use-case tests | PostgreSQL repository/sync and IndexedDB lifecycle tests | Category settings error and confirmation flows |
| 5.9 Honest budget controls | Not applicable: no automation rule exists | Not applicable: legacy field remains contract-compatible and disabled | Dashboard omits unsupported automation control/status |

`TransactionKindMigrationTests` and `FullMigrationLifecycleTests` compare transaction counts and monetary sums before and after the versioned migration; the latter also verifies post-migration sums per financial kind.

## modular-backend-architecture

| Requirement | Priority | Verification |
| --- | --- | --- |
| Enforced module dependencies | P1 | Architecture tests inspect project/type references and reject forbidden dependencies (task 2.2). |
| HTTP-only controllers | P1 | Architecture/source tests plus controller integration verify no SQL/DDL/business calculations (tasks 2.6–2.8). |
| Use-case services and specific repositories | P1 | Architecture/unit tests verify explicit contracts and atomic unit-of-work behavior (tasks 2.3–2.5). |
| Versioned database migration source | P0 | Migration integration: baseline→latest, history/rerun and runtime readiness with pending migration (tasks 3.1, 3.2, 3.8). |
| Standard validation and errors | P1 | API contract tests for invalid year/date and sanitized ProblemDetails on unexpected failure (tasks 2.6, 4.10). |
| Cancellable bounded data access | P1 | Integration/load check for cancellation, command timeout and server-side aggregation/pagination (tasks 2.5, 8.5, 8.6). |
| Versioned secure API contracts | P1 | Contract tests for `/api/v1` and legacy adapter rejection of forged identity (tasks 2.7, 4.5). |

## frontend-reliability-accessibility

| Requirement | Priority | Verification |
| --- | --- | --- |
| Explicit asynchronous states | P1 | Component tests for failure recovery, disabled submitting state and no duplicate mutation (tasks 1.6, 7.3). |
| Accessible dialog behavior | P2 | Testing Library/user-event: initial focus, trap, Escape and trigger restoration for every modal primitive (tasks 7.4, 7.8). |
| Accessible forms and custom controls | P2 | Component/axe-style semantic checks plus keyboard tests for login, selects, calendar and tabs (tasks 7.5, 7.8). |
| Honest recovery flow | P0 | E2E: request/reset path, non-enumerating result, expiry and reuse state (tasks 7.2, 7.8). |
| User-scoped local data lifecycle | P0 | Dexie/E2E: user isolation, no reusable credential, logout clearing and pending-work warning (tasks 6.6, 7.6). |
| Safe PWA assets and cache upgrades | P0 | Passed: `npm run build` executes `verify:pwa`, excludes `stitch`/remote executable assets from the emitted precache and simulates activation purging unsafe legacy caches while preserving safe caches (task 4.9). |
| Testable front-end boundaries | P2 | Unit/component tests inject API, sync, persistence and clock without live network/global mutable state (task 7.7). |

## production-operational-hardening

| Requirement | Priority | Verification |
| --- | --- | --- |
| Fail-closed production configuration | P0 | Startup tests for missing/default secrets, origins, proxy, keys and connection settings (tasks 8.1, 9.4). |
| Security response headers | P0 | Production smoke test asserts CSP, HSTS, nosniff, Referrer/Permissions policies and restricted CORS (tasks 8.2, 9.4). |
| Separate liveness and readiness | P1 | Integration/smoke: DB outage keeps liveness and makes readiness return 503 (tasks 8.3, 9.4). |
| Least-privilege database operation | P0 | PostgreSQL privilege test: runtime DML succeeds and DDL is rejected (tasks 3.7, 9.3). |
| Hardened container and network defaults | P1 | Image/compose inspection verifies non-root users and private PostgreSQL network in production (tasks 8.8, 9.4). |
| Sanitized operational telemetry | P0 | Log-capture tests reject tokens, reset links, connection strings and financial payloads (tasks 8.4, 9.3). |
| Dependency and quality gates | P0 | CI/local gates fail on High advisory; specifically verify patched `Microsoft.OpenApi` and npm audit (tasks 8.7, 9.2). |
| Resource limits and graceful failure | P1 | Integration/load: oversized body/batch, cancellation, timeout and termination do not return false success (tasks 8.6, 9.4). |

## Coverage status

- Baseline evidence: `docs/qa/stabilize-core-platform-baseline.md`.
- Current automated gates: 77 front-end, 73 unit/API .NET, 71 PostgreSQL integration/E2E and 5 architecture tests; phase 5 regressions are mapped above.
- Missing automated coverage is intentionally assigned to concrete OpenSpec tasks above; release remains blocked until every P0 and P1 verification is executable and green.
