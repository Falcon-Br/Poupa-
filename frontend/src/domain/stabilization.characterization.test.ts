import { describe, expect, it } from 'vitest'
import { createFinancialInsights, projectNextMonth, summarizeMonth } from './finance'
import type { Category, Goal, PredictableIncome, Transaction } from './types'

const categories: Category[] = [
  { id: 'income', userId: 'user-1', name: 'Renda', color: '#176b5b' },
]

const noGoals: Goal[] = []

function transaction(overrides: Partial<Transaction>): Transaction {
  return {
    id: overrides.id ?? crypto.randomUUID(),
    userId: 'user-1',
    kind: 'variable_expense',
    description: 'Caracterização',
    amount: 100,
    occurredAt: '2026-06-10',
    createdAt: '2026-06-10T12:00:00.000Z',
    ...overrides,
  }
}

describe('financial stabilization characterization', () => {
  it('keeps fixed and variable income distinct while summing both as income', () => {
    const transactions = [
      transaction({ id: 'fixed', kind: 'fixed_income', amount: 1000 }),
      transaction({ id: 'variable', kind: 'variable_income', amount: 250 }),
    ]

    expect(transactions.map((item) => item.kind)).toEqual(['fixed_income', 'variable_income'])
    expect(summarizeMonth(transactions, '2026-06').income).toBe(1250)
  })

  it('preserves transaction details in the current local model', () => {
    const item = transaction({ details: 'Observação de caracterização' })

    expect(item.details).toBe('Observação de caracterização')
  })

  it('computes the real month delta when insights receive both complete periods', () => {
    const transactions = [
      transaction({ id: 'may', amount: 300, occurredAt: '2026-05-10' }),
      transaction({ id: 'june', amount: 450, occurredAt: '2026-06-10' }),
    ]

    expect(createFinancialInsights(transactions, categories, noGoals, '2026-06').trends).toEqual([
      'Gastos subiram R$ 150,00 em relação ao mês anterior.',
    ])
  })

  it('currently accumulates fixed expenses from every historical period in the projection', () => {
    const predictableIncomes: PredictableIncome[] = []
    const transactions = [
      transaction({ id: 'may', kind: 'fixed_expense', amount: 300, occurredAt: '2026-05-10' }),
      transaction({ id: 'june', kind: 'fixed_expense', amount: 450, occurredAt: '2026-06-10' }),
    ]

    expect(projectNextMonth(predictableIncomes, transactions).expenses).toBe(750)
  })

  it('characterizes categorized income as the association required by income budgets', () => {
    const item = transaction({ kind: 'fixed_income', categoryId: 'income', amount: 1000 })

    expect(item.categoryId).toBe('income')
    expect(categories.some((category) => category.id === item.categoryId)).toBe(true)
  })
})
