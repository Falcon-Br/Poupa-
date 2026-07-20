## ADDED Requirements

### Requirement: Owner-scoped resource access
Every read, create, update and delete of user-owned financial data SHALL be constrained by the authenticated user's identity at the use-case and persistence boundaries.

#### Scenario: Cross-user identifier
- **WHEN** an authenticated user submits an identifier belonging to another user
- **THEN** the operation returns a non-disclosing not-found or forbidden response and does not read or mutate the other user's data

#### Scenario: Client-supplied ownership
- **WHEN** a request payload includes a user identifier different from the authenticated identity
- **THEN** the server ignores or rejects the field and never changes resource ownership

### Requirement: Sync ownership enforcement
Every entity and tombstone accepted by synchronization SHALL be resolved against the authenticated owner regardless of ownership values in the envelope or entity payload.

#### Scenario: Forged sync item
- **WHEN** a sync item references an entity owned by a different user
- **THEN** that item fails with a sanitized authorization result while unrelated valid items follow the documented batch transaction behavior

### Requirement: Household role authorization
Household membership operations SHALL require an authenticated membership and an explicit role policy; only authorized roles may invite, change roles or remove members.

#### Scenario: Member attempts role escalation
- **WHEN** a household member without management permission attempts to change a role or add a member
- **THEN** the server denies the operation and preserves all memberships

#### Scenario: Household data access
- **WHEN** an authenticated user requests household data for a household to which they do not belong
- **THEN** the server returns no household or member information

### Requirement: Non-enumerable authorization responses
Authorization failures SHALL use consistent, sanitized responses that do not disclose whether another user's resource, email or household exists.

#### Scenario: Identifier probing
- **WHEN** a client probes multiple foreign resource identifiers
- **THEN** response status and body do not expose which identifiers exist

### Requirement: Ownership integrity in storage
The database SHALL enforce required ownership references and uniqueness constraints so that application errors cannot create orphaned or ambiguously owned records.

#### Scenario: Invalid owner reference
- **WHEN** a persistence operation attempts to store a user-owned record without a valid owner
- **THEN** the transaction fails and no partial record is committed
