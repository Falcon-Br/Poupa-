## ADDED Requirements

### Requirement: Lossless financial entry classification
The system SHALL preserve `fixed_income`, `variable_income`, `fixed_expense` and `variable_expense` distinctly across form submission, API, persistence, synchronization and retrieval.

#### Scenario: Round trip for each entry type
- **WHEN** a user creates one entry of each supported type and reloads data from the server
- **THEN** every entry returns with the same type originally submitted

### Requirement: Complete transaction round trip
Transaction description/details, amount, civil occurrence date, type and applicable category SHALL be included consistently in create, update, read, import, push and pull contracts.

#### Scenario: Transaction details after cache clear
- **WHEN** a transaction with details is synchronized and the local cache is rebuilt from the server
- **THEN** its details and all other supported fields are restored without loss

### Requirement: Correct month comparison
Financial insights SHALL calculate the current and previous calendar month from a dataset or query containing both complete periods for the active user.

#### Scenario: Previous month has transactions
- **WHEN** the user has values in the current and previous month
- **THEN** the comparison uses both actual monthly totals rather than comparing the current month with zero

### Requirement: Stable existing projection
The existing projection SHALL use predictable income and fixed expenses from the selected reference period and MUST NOT sum all historical fixed expenses as though they recur simultaneously.

#### Scenario: Fixed expense exists in multiple historical months
- **WHEN** the same fixed expense type appears across several past months
- **THEN** the projection includes only the value selected by the documented reference-period rule, not the accumulated history

### Requirement: Income budget categorization
Income entries SHALL retain an applicable category when the user tracks an income budget by category, and budget actuals SHALL use the same category association.

#### Scenario: Categorized income reaches budget
- **WHEN** a categorized income entry occurs inside the budget period
- **THEN** its amount contributes once to the matching income budget actual

### Requirement: Local civil date correctness
User-facing dates SHALL be derived from the user's local calendar at interaction time through a testable clock abstraction and SHALL not use UTC conversion as the source of a date-only default.

#### Scenario: Entry after 20:00 in Manaus
- **WHEN** a user in America/Manaus opens or resets a form after 20:00 local time
- **THEN** the default date is the current local calendar day and remains fresh after a midnight boundary

### Requirement: Deterministic recent ordering
Lists labeled as recent SHALL order transactions by occurrence date and stable tie-breaker from newest to oldest.

#### Scenario: Dashboard recent list
- **WHEN** the dashboard has more transactions than its visible limit
- **THEN** it displays the newest records rather than reversing them to the oldest records

### Requirement: Actionable and accurate CSV import
CSV validation errors SHALL remain visible regardless of file state, and duplicate detection SHALL include direction/type so equal amounts on the same date with different financial meaning are not collapsed.

#### Scenario: Invalid CSV
- **WHEN** parsing rejects the selected CSV
- **THEN** the user sees the validation reason and can select a corrected file

#### Scenario: Same amount income and expense
- **WHEN** an income and an expense share date, amount and description
- **THEN** duplicate detection treats them as distinct because their financial types differ

### Requirement: Consistent category lifecycle
Default categories SHALL have one authoritative definition, and category update or deletion SHALL preserve referential integrity through an explicit reassignment, blocking or documented uncategorized behavior.

#### Scenario: Delete category in use
- **WHEN** a user attempts to delete a category referenced by financial data
- **THEN** the system follows the declared referential rule and does not leave invalid references
