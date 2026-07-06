## 1. Story And Planning

- [x] 1.1 Create `docs/stories/` if missing and add an implementation story for this change with acceptance criteria.
- [x] 1.2 Link the story to `openspec/changes/improve-financial-entries-and-imports` and keep its checklist/file list updated during implementation.

## 2. Financial Entry Classification

- [x] 2.1 Extend frontend transaction domain types to distinguish fixed income and variable income while preserving legacy income reads.
- [x] 2.2 Update Dexie data handling and import/add transaction flows for the new income classifications.
- [x] 2.3 Update API/sync mapping for fixed income and variable income with backward compatibility for legacy `Income`.
- [x] 2.4 Update backend finance domain enum/calculations/tests if backend summaries or projections consume transaction kind.
- [x] 2.5 Update transaction forms to let users choose fixed income or variable income.
- [x] 2.6 Add frontend and backend tests for income classification, summaries, projections, and legacy income compatibility.

## 3. Category Management

- [x] 3.1 Expand `defaultCategoryTemplates` with the richer base category set from the spec.
- [x] 3.2 Add or expose a settings/adjustments category management view with create-category support.
- [x] 3.3 Remove standalone category creation from planning UI defaults while keeping category selection in transaction/budget flows.
- [x] 3.4 Preserve household category sharing behavior in the moved category form.
- [x] 3.5 Add tests for default category seeding, no duplicate defaults for existing users, and settings category creation.

## 4. Statement Import Automation

- [x] 4.1 Add a fixture or test case using the attached bank statement CSV shape.
- [x] 4.2 Update `parseStatementCsv` to detect metadata rows, semicolon delimiters, and the transaction header row.
- [x] 4.3 Map `Data LanÃ§amento`, `HistÃ³rico`, `DescriÃ§Ã£o`, `Valor`, and `Saldo` into normalized import candidates.
- [x] 4.4 Improve candidate descriptions and category matching using both history and description fields.
- [x] 4.5 Update duplicate detection and preview messaging for new/classified/duplicate states.
- [x] 4.6 Add import parser and UI tests covering positive values, negative values, Brazilian money format, metadata rows, and duplicates.

## 5. Calendar Experience

- [x] 5.1 Confirm calendar dependency choice; default recommendation is `react-day-picker` with `date-fns` locale support.
- [x] 5.2 Install the selected calendar dependency and add a reusable date picker component styled for the existing UI.
- [x] 5.3 Replace transaction date inputs with the reusable calendar component while preserving ISO date values.
- [x] 5.4 Add calendar-aware transaction period navigation or filtering for month/range selection.
- [x] 5.5 Verify keyboard navigation, screen-reader labels, mobile layout, and `pt-BR` localization.
- [x] 5.6 Add component tests for date selection and period navigation.

## 6. Quality Gates

- [x] 6.1 Run `npm run lint` in `frontend/`.
- [x] 6.2 Run `npm run typecheck` in `frontend/`.
- [x] 6.3 Run `npm test` in `frontend/`.
- [x] 6.4 Run backend tests for `backend/PoupaPlus.slnx` or the affected test project.
- [x] 6.5 Update the story file list and mark implementation checklist items according to completed work.
