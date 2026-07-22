import { describe, expect, it } from 'vitest'
import type { Transaction } from './types'
import { sortTransactionsByRecency } from './transactions'

function transaction(id: string, occurredAt: string, createdAt: string): Transaction {
  return {
    id,
    userId: 'user-1',
    kind: 'variable_expense',
    description: id,
    amount: 1,
    occurredAt,
    createdAt,
  }
}

describe('sortTransactionsByRecency', () => {
  it('orders by occurrence, creation and id without mutating the source snapshot', () => {
    const source = [
      transaction('tie-b', '2026-07-15', '2026-07-15T12:00:00.000Z'),
      transaction('oldest', '2026-07-01', '2026-07-01T12:00:00.000Z'),
      transaction('newest', '2026-07-20', '2026-07-20T12:00:00.000Z'),
      transaction('tie-a', '2026-07-15', '2026-07-15T12:00:00.000Z'),
      transaction('created-later', '2026-07-15', '2026-07-15T13:00:00.000Z'),
    ]

    expect(sortTransactionsByRecency(source).map((item) => item.id)).toEqual([
      'newest',
      'created-later',
      'tie-a',
      'tie-b',
      'oldest',
    ])
    expect(source.map((item) => item.id)).toEqual([
      'tie-b',
      'oldest',
      'newest',
      'tie-a',
      'created-later',
    ])
  })
})
