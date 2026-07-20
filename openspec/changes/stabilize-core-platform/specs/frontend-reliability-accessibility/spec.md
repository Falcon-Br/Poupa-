## ADDED Requirements

### Requirement: Explicit asynchronous states
Every existing data flow and form SHALL expose appropriate loading, empty, submitting, success and recoverable error states and SHALL prevent duplicate submission while a mutation is in flight.

#### Scenario: Predictable income submission fails
- **WHEN** saving predictable income fails
- **THEN** the form remains recoverable, displays a sanitized error, re-enables submission and does not create a duplicate record

### Requirement: Accessible dialog behavior
Every modal dialog SHALL expose dialog semantics and accessible naming, move focus to a meaningful initial control, trap focus, close on Escape when safe and restore focus to its trigger.

#### Scenario: Keyboard-only modal interaction
- **WHEN** a keyboard user opens, navigates and closes a transaction dialog
- **THEN** focus never moves behind the dialog and returns to the opening control

### Requirement: Accessible forms and custom controls
Inputs SHALL have programmatic labels, names, required state, suitable autocomplete and field-level errors; custom selects, calendars and tabs SHALL implement their expected keyboard interaction and focus indication.

#### Scenario: Login validation by assistive technology
- **WHEN** login submission contains invalid fields
- **THEN** each error is associated with its field and announced without relying only on color or placeholder text

### Requirement: Honest recovery flow
The existing password recovery entry point SHALL either complete the secured request-and-reset flow or be unavailable; it MUST NOT present a dead-end “in development” action while an active reset API exists.

#### Scenario: User requests password reset
- **WHEN** the user follows the recovery action
- **THEN** the UI completes the documented secure flow and shows a non-enumerating result

### Requirement: User-scoped local data lifecycle
Local database records, sync queues and caches SHALL be scoped to the authenticated user, SHALL contain no reusable authentication secret and SHALL be cleared or safely transitioned on logout and user switch.

#### Scenario: Logout with no pending work
- **WHEN** the user logs out with an empty sync queue
- **THEN** the app clears that user's sensitive local state and protected screens no longer render cached data

#### Scenario: Logout with pending work
- **WHEN** the user attempts logout with unsynchronized mutations
- **THEN** the app warns about pending work and requires an explicit safe action before clearing it

### Requirement: Safe PWA assets and cache upgrades
Production assets and service-worker precache SHALL exclude development prototypes and remote executable styling scripts, and a cache version upgrade SHALL remove previously cached insecure assets.

#### Scenario: Upgrade from a cache containing stitch prototypes
- **WHEN** the new service worker activates
- **THEN** obsolete prototype caches are deleted and those pages are not served by the production application

### Requirement: Testable front-end boundaries
API access, authentication, synchronization, local persistence and clock behavior SHALL be encapsulated outside page components so flows and failure states can be tested without a live browser network.

#### Scenario: Dashboard insight test
- **WHEN** a component test supplies current and previous month data through the application boundary
- **THEN** the dashboard renders the expected comparison without depending on global mutable state
