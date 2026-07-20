## ADDED Requirements

### Requirement: Authenticated server-side identity
The system SHALL establish an authenticated session in a Secure, HttpOnly and SameSite cookie and SHALL derive the current user exclusively from server-validated session claims.

#### Scenario: Authenticated request
- **WHEN** a user with a valid session requests a protected resource
- **THEN** the server authorizes the request using the session identity without accepting a user identifier from query, route or body

#### Scenario: Missing or invalid session
- **WHEN** a request without a valid session reaches a protected endpoint
- **THEN** the server returns HTTP 401 with a sanitized ProblemDetails response and no protected data

### Requirement: Safe session lifecycle
The system SHALL rotate session state after authentication, persist protection keys outside ephemeral containers, expire sessions according to configuration and invalidate the local session on logout or credential recovery.

#### Scenario: Logout
- **WHEN** an authenticated user logs out
- **THEN** the server invalidates the session and the browser no longer sends a usable authentication credential

### Requirement: Adaptive password hashing
The system MUST store new passwords with a versioned adaptive password KDF supported by the platform and SHALL transparently upgrade a valid legacy hash after successful authentication.

#### Scenario: Legacy credential upgrade
- **WHEN** a user authenticates successfully with a password stored using the legacy SHA-256 format
- **THEN** the server replaces it with the current adaptive hash before completing the transaction and never logs the password

### Requirement: Secure password recovery
The system SHALL issue random, short-lived, single-use recovery tokens, store only a token hash, return indistinguishable responses for existing and unknown accounts and invalidate prior recovery tokens and active sessions after a successful reset.

#### Scenario: Recovery request for unknown email
- **WHEN** a recovery request uses an email that is not registered
- **THEN** the API returns the same status, shape and observable timing class used for a registered email

#### Scenario: Reused recovery token
- **WHEN** a previously consumed or expired recovery token is submitted
- **THEN** the reset is rejected without revealing account data or token internals

### Requirement: Abuse and request-forgery protection
Authentication, registration, recovery and synchronization endpoints MUST enforce configured rate limits, and every cookie-authenticated state-changing request MUST pass antiforgery validation.

#### Scenario: Authentication limit exceeded
- **WHEN** a client exceeds the configured authentication attempt limit
- **THEN** the API returns HTTP 429 with a retry indication and does not evaluate additional credentials during the limit window

#### Scenario: Missing antiforgery token
- **WHEN** a state-changing request has a valid session cookie but lacks a valid antiforgery token
- **THEN** the server rejects the request without changing state

### Requirement: Minimal account disclosure
Account APIs SHALL expose only the authenticated user's necessary profile data and MUST NOT offer an unauthenticated user directory or a public local-identity upsert operation.

#### Scenario: User enumeration attempt
- **WHEN** an unauthenticated client requests a user listing or local identity creation endpoint
- **THEN** the operation is unavailable and no user PII is returned
