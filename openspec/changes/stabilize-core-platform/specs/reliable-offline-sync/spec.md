## ADDED Requirements

### Requirement: Bidirectional synchronization
The system SHALL push local mutations and pull server mutations, including tombstones, so an authenticated device can reconstruct the user's supported financial state from an empty local database.

#### Scenario: New device bootstrap
- **WHEN** a user signs in on a device with an empty local database
- **THEN** the client obtains all current server records within scope and renders the same supported financial state as an existing synchronized device

#### Scenario: Incremental pull
- **WHEN** a synchronized client supplies its last valid cursor
- **THEN** the server returns only later changes plus a new opaque cursor

### Requirement: Idempotent push processing
Each pushed mutation MUST include a stable queue item identifier, and the server SHALL guarantee that repeated delivery for the same authenticated user produces the recorded result without applying the mutation twice.

#### Scenario: Retry after lost response
- **WHEN** the client retries a mutation that the server committed but whose response was lost
- **THEN** the server returns the prior success result and creates no duplicate financial record

### Requirement: Recoverable local queue
The client SHALL compact compatible queued operations per entity, remove confirmed receipts and retain failed items with an actionable error and manual retry path.

#### Scenario: Offline create followed by delete
- **WHEN** an entity is created and deleted locally before either operation is sent
- **THEN** both operations are removed from the queue and the server receives neither mutation

#### Scenario: Failed item remains visible
- **WHEN** a queued mutation fails permanently or exhausts automatic retries
- **THEN** the UI reports the failed count, reason category and retry or discard action instead of reporting full synchronization

### Requirement: Explicit conflict handling
Mutable synchronized records SHALL carry a server-controlled version, and a push based on an obsolete version SHALL return a conflict containing the authoritative state needed for deterministic reconciliation.

#### Scenario: Two-device edit conflict
- **WHEN** two devices edit the same version and the second push reaches the server after the first commit
- **THEN** the second result is a conflict and does not silently overwrite the committed version

### Requirement: Bounded and observable sync batches
The API MUST limit request body size, item count and processing time and SHALL return a result per accepted item plus aggregate pending, failed and conflict counts.

#### Scenario: Oversized batch
- **WHEN** a client submits more than the configured item or body limit
- **THEN** the API rejects the batch with a sanitized client error before unbounded processing

#### Scenario: Mixed batch outcomes
- **WHEN** a bounded batch contains valid, conflicting and invalid items
- **THEN** the response identifies the outcome of each item without exposing stack traces or another user's data

### Requirement: Honest synchronization status
The client SHALL display “synchronized” only when there are no pending, in-flight, failed or unresolved conflict items for the active user.

#### Scenario: No pending items but one failure
- **WHEN** the queue has no pending item and at least one failed item
- **THEN** the client displays an error/recovery state and does not display “Tudo sincronizado”
