## ADDED Requirements

### Requirement: Transaction date selection uses a polished calendar UI
The system SHALL provide a calendar-based date picker for transaction entry instead of relying only on the browser's default date input.

#### Scenario: User selects a transaction date
- **WHEN** the user opens the date selector in the transaction form and chooses a day
- **THEN** the selected date is saved in the transaction input using the existing ISO date format

### Requirement: Calendar supports Brazilian Portuguese formatting
The system SHALL display calendar labels and dates in Brazilian Portuguese where visible to the user.

#### Scenario: Calendar is shown to user
- **WHEN** the calendar is rendered
- **THEN** month names, weekdays, and formatted date text are localized for `pt-BR`

### Requirement: Calendar remains accessible and responsive
The system SHALL support keyboard navigation, screen-reader labels, and mobile layouts for calendar interactions.

#### Scenario: Keyboard user chooses a date
- **WHEN** the user navigates the calendar with keyboard controls and confirms a date
- **THEN** focus remains predictable and the selected date is reflected in the form

### Requirement: Transaction period navigation uses calendar affordances
The system SHALL improve transaction period filtering or navigation with calendar-aware controls.

#### Scenario: User changes the visible transaction period
- **WHEN** the user selects a month or range from the transaction calendar controls
- **THEN** the transaction list and summaries update to the selected period
