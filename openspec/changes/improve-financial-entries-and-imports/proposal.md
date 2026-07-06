## Why

Poupa+ already tracks ganhos, gastos, categorias and CSV imports, but the current flows are too coarse for real daily use: ganhos are not separated between fixed and variable, category creation is mixed into planning, default categories are sparse, and the attached bank statement format is not parsed reliably. Improving these areas reduces manual entry and makes the transaction calendar feel more intentional.

## What Changes

- Add fixed and variable income classification alongside the existing fixed and variable expense model.
- Move standalone category creation to settings/adjustments, keeping transactional and budget flows focused on their primary jobs.
- Expand base categories created for new users with a richer default set for common Brazilian personal finance use cases.
- Improve bank statement import so the attached semicolon CSV format is recognized, parsed after metadata/header rows, classified, deduplicated, and offered as transaction candidates.
- Add a more polished calendar/date-picking experience for transaction entry and filtering, with library options evaluated in the design.

## Capabilities

### New Capabilities

- `financial-entry-classification`: Covers fixed and variable classification for both gains and expenses across manual entries, imports, summaries, and projections.
- `category-management`: Covers base category templates and the settings/adjustments flow for creating and maintaining categories.
- `statement-import-automation`: Covers CSV bank statement parsing, automatic transaction candidate creation, category suggestions, and duplicate detection.
- `calendar-experience`: Covers date selection and calendar UI behavior for transaction entry and transaction period navigation.

### Modified Capabilities

- None. `openspec/specs/` is currently empty, so this change introduces the first stable contracts for these areas.

## Impact

- Frontend domain types, Dexie storage/versioning, sync serialization, transaction forms, import parser/preview, dashboard/planning/settings navigation, styles, and tests.
- Backend finance domain and tests if the transaction kind enum or summaries/projections need to distinguish fixed income from variable income.
- New or updated dependencies may be required for a calendar/date-picker library.
- Story artifacts should be created under `docs/stories/` before implementation, per AIOX Constitution.
