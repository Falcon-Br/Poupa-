## ADDED Requirements

### Requirement: Category creation is available from settings
The system SHALL provide category creation and maintenance from the settings or adjustments area.

#### Scenario: User creates category in settings
- **WHEN** the user opens settings or adjustments and saves a category name and color
- **THEN** the category is created and becomes available for transactions, budgets, and imports

#### Scenario: User shares category from settings
- **WHEN** the user creates a category while household sharing is enabled and chooses to share it
- **THEN** the category is associated with the household

### Requirement: Product flows do not require inline category creation
The system SHALL keep transaction and planning flows focused on their primary action by moving standalone category creation out of those flows.

#### Scenario: User is entering a transaction
- **WHEN** the user opens the transaction form
- **THEN** the form offers existing categories for selection and does not present the standalone category creation form inline

### Requirement: Default categories cover common personal finance use cases
The system SHALL create a richer base category set for new users.

#### Scenario: New user signs in with no categories
- **WHEN** the user's default categories are initialized
- **THEN** the system creates base categories for housing, food, transport, health, leisure, education, subscriptions, utilities, shopping, work, family, travel, taxes, investments, emergency reserve, salary, freelance income, cashback, refunds, and uncategorized review

#### Scenario: Existing user already has categories
- **WHEN** a user with existing categories signs in
- **THEN** the system does not duplicate default categories automatically
