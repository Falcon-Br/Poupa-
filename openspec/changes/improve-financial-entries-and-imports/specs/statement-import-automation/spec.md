## ADDED Requirements

### Requirement: Bank statement CSV parser supports metadata and table headers
The system SHALL parse bank statement CSV files that include account metadata before the transaction table.

#### Scenario: User imports attached bank statement format
- **WHEN** the user provides a CSV containing metadata rows followed by `Data Lançamento;Histórico;Descrição;Valor;Saldo`
- **THEN** the system detects the transaction header row and parses subsequent rows as transaction candidates

### Requirement: Imported statement rows become transaction candidates
The system SHALL convert parsed bank statement rows into transaction candidates with normalized date, description, amount, raw amount, and kind.

#### Scenario: Positive statement value
- **WHEN** a parsed statement row has a positive value
- **THEN** the candidate is classified as income and keeps the absolute amount and raw signed amount

#### Scenario: Negative statement value
- **WHEN** a parsed statement row has a negative value
- **THEN** the candidate is classified as variable expense and keeps the absolute amount and raw signed amount

### Requirement: Import suggestions use bank history and description
The system SHALL use both the bank history and description columns to improve candidate descriptions and category suggestions.

#### Scenario: Candidate has history and description
- **WHEN** a row includes history `Pix enviado` and description `99 Food`
- **THEN** the candidate description includes enough information for the user to recognize the transaction and for category matching to run

### Requirement: Import avoids duplicate transactions
The system SHALL mark likely duplicate transaction candidates before import.

#### Scenario: Same date, normalized description, and amount already exist
- **WHEN** an imported candidate matches an existing transaction by date, normalized description, and amount
- **THEN** the candidate is marked duplicate and is not imported by the default import action

### Requirement: Import preview explains candidate status
The system SHALL show whether each previewed candidate is new, classified, or duplicate before importing.

#### Scenario: Candidate preview shows automatic status
- **WHEN** the import preview is rendered
- **THEN** each candidate displays a status based on duplicate detection and category suggestion
