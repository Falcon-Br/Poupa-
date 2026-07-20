## ADDED Requirements

### Requirement: Enforced module dependencies
The back-end SHALL separate API, Application, Domain and Infrastructure and SHALL enforce that Domain has no dependency on other application layers, Application depends only on Domain, and Infrastructure implements Application contracts.

#### Scenario: Architecture dependency test
- **WHEN** the automated architecture test analyzes project references and types
- **THEN** it fails if a forbidden inward dependency or infrastructure type enters Domain or Application

### Requirement: HTTP-only controllers
Controllers SHALL translate authenticated HTTP requests into application use cases and SHALL contain no SQL, schema DDL or business calculation.

#### Scenario: Transaction controller request
- **WHEN** a transaction endpoint is invoked
- **THEN** the controller validates transport input, calls one application use case and maps its result to the documented HTTP response

### Requirement: Use-case services and specific repositories
Application services SHALL own orchestration, authorization and transaction boundaries and SHALL depend on repositories defined for aggregates or explicit queries rather than a generic repository abstraction.

#### Scenario: Atomic multi-record use case
- **WHEN** a use case must update multiple records as one business operation
- **THEN** it commits through one unit-of-work boundary or rolls back all changes

### Requirement: Versioned database migration source
All schema changes SHALL exist as ordered versioned migrations with recorded execution history, and the API runtime MUST NOT create, alter or silently repair schema during startup.

#### Scenario: Pending migration in production
- **WHEN** the runtime starts against a schema older than the required version
- **THEN** readiness fails with a sanitized diagnostic and the runtime does not apply DDL using its application credential

### Requirement: Standard validation and errors
The API SHALL validate command input before executing a use case and SHALL represent expected errors and unhandled failures as consistent ProblemDetails without stack traces, SQL details or raw exception messages.

#### Scenario: Invalid year or date
- **WHEN** a request contains a year or date outside the accepted range
- **THEN** the API returns HTTP 400 validation details and does not throw an unhandled date exception

### Requirement: Cancellable bounded data access
All asynchronous endpoints and persistence operations SHALL propagate cancellation, use configured command timeouts and apply server-side filtering, pagination or aggregation for potentially large datasets.

#### Scenario: Client cancels report request
- **WHEN** the client disconnects during a long report query
- **THEN** cancellation reaches the database operation and resources are released without returning an internal error payload

### Requirement: Versioned secure API contracts
Public application routes SHALL be versioned under `/api/v1`; any temporary legacy adapter MUST invoke the same secured use cases and MUST NOT preserve client-controlled identity.

#### Scenario: Legacy route during transition
- **WHEN** an old route is temporarily called with a forged `userId`
- **THEN** the adapter derives identity from the authenticated session or rejects the request
