## Context

The frontend is a React/Vite/TypeScript app using Dexie for offline-first data, lucide-react for icons, Recharts for charts, and a small custom CSS layer. Transactions currently use `income`, `fixed_expense`, and `variable_expense`; only expenses are split between fixed and variable. Categories are initialized from five templates in `frontend/src/data/db.ts`, standalone category creation currently lives in planning forms, and CSV import already exists but expects a simple `data,descrição,valor` shape.

The attached bank statement uses semicolon delimiters, metadata rows, and a table header:

`Data Lançamento;Histórico;Descrição;Valor;Saldo`

That means the current import parser needs header detection and column mapping instead of assuming the first row is a header with three columns.

## Goals / Non-Goals

**Goals:**

- Add fixed and variable income semantics without breaking existing income records.
- Move category management into settings/adjustments and keep selection-only category controls in transaction/planning flows.
- Expand default categories for new users while avoiding duplicates for existing users.
- Parse the attached bank statement format into import candidates with useful descriptions, classification, duplicate detection, and preview statuses.
- Improve calendar/date UX with an accessible, stylable React calendar library that fits the current lightweight UI stack.

**Non-Goals:**

- Full bank aggregation/Open Finance integration.
- Automatic category learning from historical user corrections.
- Recurring transaction automation beyond the existing predictable income concept.
- Replacing the app design system or adopting a large component framework only for date picking.

## Decisions

### Represent income subtype in transaction kind

Use explicit transaction kinds for fixed and variable income, and migrate existing `income` records/API enum values through compatibility mapping.

- Preferred model: extend the domain to include `fixed_income` and `variable_income`.
- Compatibility: treat legacy `income` as `fixed_income` in projections unless the UI lets the user reclassify it.
- Rationale: this mirrors existing fixed/variable expense behavior and keeps summaries simple.
- Alternative considered: add `incomeType` as a separate optional field. This reduces enum churn but creates two ways to describe the same financial behavior.

### Keep import parsing pure and testable

Update `statementImport.ts` to detect the transaction header row, normalize columns by header name, and parse rows independently from UI state.

- Header detection SHALL skip metadata rows until it finds a row containing date, description/history, value, and balance-like fields.
- Description construction SHOULD combine `Histórico` and `Descrição` when both are useful, for example `Pix enviado - 99 Food`.
- Amount parsing SHALL support Brazilian formats like `1.724,94`, `-149,50`, and optional currency symbols.
- Category matching can keep the current category-name heuristic initially, using normalized combined description.

### Move category creation to settings/adjustments

Create or expose a settings/adjustments area for category management and remove standalone category creation from planning forms by default.

- Transaction forms should select existing categories only.
- Budget creation may still create a category as part of a budget if that is intrinsic to the budget workflow, but category maintenance belongs in settings.
- Base categories remain data templates and are only applied when the user has no categories.

### Calendar library recommendation

Recommended: [React DayPicker](https://daypicker.dev/).

- It is a focused React calendar/date-picker component, TypeScript-friendly, CSS-stylable, supports single/multiple/range selections, localization, time zones, and WCAG-oriented accessibility guidance.
- It fits this project because the app already has custom CSS and does not use Material UI or a broader component library.
- It can be paired with `date-fns` locale support for `pt-BR`.

Alternatives:

- [React Aria DatePicker](https://react-aria.adobe.com/DatePicker): best if the app wants fully accessible primitives and is comfortable implementing more styling/composition.
- [MUI X Date Pickers](https://mui.com/x/react-date-pickers/): best if the project later adopts Material UI broadly; likely too heavy as a one-off dependency for the current custom UI.

## Risks / Trade-offs

- Transaction kind migration can break API sync mappings -> Keep backward-compatible mappings for legacy `Income` and add tests across frontend and backend enum conversions.
- Expanding default categories can surprise existing users if applied globally -> Only seed richer defaults for users with zero categories unless a separate opt-in migration is designed.
- Bank CSV formats vary by institution -> Implement header-based parsing and keep the parser tolerant of extra columns, blank lines, and metadata rows.
- Calendar libraries add bundle size and styling surface -> Prefer React DayPicker because it is narrow in scope and compatible with custom CSS.
- Moving category creation may hide a frequent shortcut -> Provide a clear settings entry point from category selectors without embedding the full creation form inline.

## Migration Plan

1. Add story artifacts under `docs/stories/` for this change before code implementation.
2. Extend domain transaction kinds and compatibility conversion in frontend/backend.
3. Add Dexie migration or compatibility layer for legacy `income` transactions.
4. Update sync/API payload mapping and tests for new income classifications.
5. Expand default categories for new users only.
6. Move category creation UI into settings/adjustments.
7. Update statement parser and import preview with attached CSV fixture coverage.
8. Add the selected calendar dependency, replace relevant date inputs, and verify mobile/keyboard behavior.
9. Run `npm run lint`, `npm run typecheck`, `npm test`, and relevant backend tests.

Rollback: keep legacy `income` read support so reverting UI changes does not make stored data unreadable.

## Open Questions

- Should legacy `income` default to fixed income or variable income? Design recommends fixed income because existing "predictable income" behavior implies recurring income is more important for projections.
- Should category suggestions include bank-specific rules such as `99 Food -> Alimentação` and `Shell Box -> Transporte`, or should the first implementation only match category names?
- Should calendar period navigation support only month selection first, or also custom ranges in the same change?
