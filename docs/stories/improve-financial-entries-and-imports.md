# Story: Improve Financial Entries And Imports

## Status

Ready for Review

## OpenSpec Change

`openspec/changes/improve-financial-entries-and-imports`

## Story

As a Poupa+ user, I want to classify gains and expenses more precisely, manage categories from adjustments, import my bank statement with less manual work, and use a better calendar experience so that monthly financial control feels accurate and quick.

## Acceptance Criteria

- [x] Gains can be registered as fixed income or variable income, and legacy income records remain readable.
- [x] Monthly summaries include fixed income, variable income, and legacy income as income; expenses remain fixed or variable expenses.
- [x] Category creation is available from Ajustes, including household sharing when a household exists.
- [x] New users receive the expanded default category set, while existing users do not get duplicate defaults.
- [x] The attached bank statement CSV format with metadata rows and `Data Lancamento;Historico;Descricao;Valor;Saldo` parses into import candidates.
- [x] Import preview identifies new, classified, and duplicate rows before import.
- [x] Transaction dates use React DayPicker with `pt-BR` calendar labels and preserve ISO date values.
- [x] Transaction period filtering supports calendar-aware month selection.
- [x] Frontend lint, typecheck, tests, and backend finance tests pass.

## Implementation Checklist

- [x] Create story and link OpenSpec change.
- [x] Implement financial entry classification.
- [x] Move category management to Ajustes and expand defaults.
- [x] Improve statement import automation.
- [x] Apply React DayPicker to transaction dates and period filtering.
- [x] Run quality gates.

## File List

- `docs/stories/improve-financial-entries-and-imports.md`
- `openspec/changes/improve-financial-entries-and-imports/tasks.md`
- `frontend/package.json`
- `frontend/package-lock.json`
- `frontend/src/App.tsx`
- `frontend/src/components/CalendarPicker.tsx`
- `frontend/src/components/CalendarPicker.test.tsx`
- `frontend/src/data/api.ts`
- `frontend/src/data/api.test.ts`
- `frontend/src/data/db.ts`
- `frontend/src/data/db.test.ts`
- `frontend/src/domain/finance.ts`
- `frontend/src/domain/finance.test.ts`
- `frontend/src/domain/types.ts`
- `frontend/src/features/categories/CategorySettingsPanel.tsx`
- `frontend/src/features/categories/CategorySettingsPanel.test.tsx`
- `frontend/src/features/dashboard/Dashboard.tsx`
- `frontend/src/features/dashboard/Dashboard.test.tsx`
- `frontend/src/features/imports/StatementImportPanel.tsx`
- `frontend/src/features/imports/statementImport.ts`
- `frontend/src/features/imports/statementImport.test.ts`
- `frontend/src/features/planning/PlanningForms.tsx`
- `frontend/src/features/planning/PlanningForms.test.tsx`
- `frontend/src/features/transactions/TransactionForm.tsx`
- `frontend/src/features/transactions/TransactionForm.test.tsx`
- `frontend/src/main.tsx`
- `frontend/src/styles.css`
- `backend/PoupaPlus.Api/Program.cs`
- `backend/PoupaPlus.Domain/Finance/FinanceCalculator.cs`
- `backend/PoupaPlus.Domain/Finance/TransactionKind.cs`
- `backend/PoupaPlus.Tests/Finance/FinanceCalculatorTests.cs`
