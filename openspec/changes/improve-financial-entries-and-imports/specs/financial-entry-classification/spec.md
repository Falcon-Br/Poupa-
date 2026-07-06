## ADDED Requirements

### Requirement: Income entries are classified as fixed or variable
The system SHALL allow income transactions to be classified as fixed income or variable income.

#### Scenario: User records fixed income
- **WHEN** the user creates an income transaction and selects fixed income
- **THEN** the transaction is saved as a fixed income entry with date, description, and amount

#### Scenario: User records variable income
- **WHEN** the user creates an income transaction and selects variable income
- **THEN** the transaction is saved as a variable income entry with date, description, and amount

### Requirement: Existing income behavior remains understandable
The system SHALL keep existing income transactions usable after the new income classifications are introduced.

#### Scenario: Existing income transaction has no subtype
- **WHEN** an existing income transaction is displayed after migration
- **THEN** the system presents it as income and assigns a sensible default classification for calculations that require fixed or variable income

### Requirement: Income classification participates in summaries and projections
The system SHALL include fixed and variable income classifications in financial summaries without mixing them with expense classifications.

#### Scenario: Monthly summary includes both income classifications
- **WHEN** the user views a month containing fixed income and variable income
- **THEN** the summary includes both entries in total income and preserves their separate classifications where breakdowns are shown

#### Scenario: Projection uses predictable fixed income
- **WHEN** the system calculates projected monthly results
- **THEN** fixed predictable income is used for predictable projections and variable income is not assumed to repeat automatically
