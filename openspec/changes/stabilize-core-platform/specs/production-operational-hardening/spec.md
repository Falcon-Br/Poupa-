## ADDED Requirements

### Requirement: Fail-closed production configuration
Production startup MUST fail when required secrets, connection settings, trusted proxy configuration, persistent protection keys or allowed origins are absent or use development defaults.

#### Scenario: Default database credential in production
- **WHEN** production starts with a bundled or fallback database password
- **THEN** startup fails before serving application traffic and the diagnostic does not print the secret

### Requirement: Security response headers
Production HTTP responses SHALL apply an explicit Content-Security-Policy, HSTS, `X-Content-Type-Options`, Referrer-Policy and Permissions-Policy compatible with the application, and CORS SHALL be restricted to configured trusted origins.

#### Scenario: Normal application response
- **WHEN** the browser loads the production application
- **THEN** the response includes the configured security headers and does not permit arbitrary cross-origin credentialed requests

### Requirement: Separate liveness and readiness
The service SHALL expose liveness for process health and readiness for required dependencies, and an unhealthy readiness check SHALL return HTTP 503.

#### Scenario: Database unavailable
- **WHEN** the application process is running but PostgreSQL is unavailable
- **THEN** liveness remains available while readiness returns HTTP 503 without database credentials or stack traces

### Requirement: Least-privilege database operation
Schema migrations SHALL use a dedicated credential with DDL permission, while the API runtime SHALL use a credential limited to required DML and execution privileges.

#### Scenario: Runtime attempts schema alteration
- **WHEN** the API runtime credential attempts DDL
- **THEN** PostgreSQL rejects the statement and normal DML permissions remain independently testable

### Requirement: Hardened container and network defaults
Production containers SHALL run as a non-root user with only required files and capabilities, and the database SHALL not be published to an external host interface unless explicitly configured for an isolated development environment.

#### Scenario: Production compose inspection
- **WHEN** production container configuration is validated
- **THEN** the API and front-end have non-root runtime users and PostgreSQL is reachable only on the private application network

### Requirement: Sanitized operational telemetry
Logs and metrics SHALL record correlation, endpoint, outcome, latency and aggregate auth/sync signals without passwords, tokens, reset links, connection strings or user financial payloads.

#### Scenario: Password recovery request
- **WHEN** a recovery request is processed
- **THEN** telemetry records an outcome and correlation identifier but excludes email where unnecessary, raw token and reset link

### Requirement: Dependency and quality gates
Release pipelines MUST block deployment on failed lint, typecheck, build, automated tests, migration validation, high-severity dependency findings or failed production smoke tests unless a time-bounded documented exception is approved.

#### Scenario: Vulnerable transitive package
- **WHEN** dependency scanning finds a known high-severity vulnerability such as an affected Microsoft.OpenApi version
- **THEN** the release is blocked until a patched version or documented temporary mitigation is verified

### Requirement: Resource limits and graceful failure
The platform SHALL configure request body limits, database timeouts, bounded sync batches and graceful shutdown so overload cannot cause unbounded memory or partially acknowledged work.

#### Scenario: Shutdown during request processing
- **WHEN** the service receives a termination signal
- **THEN** it stops accepting new work, cancels or completes in-flight operations within the configured grace period and reports no false success
