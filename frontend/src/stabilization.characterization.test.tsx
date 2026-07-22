import 'fake-indexeddb/auto'
import { cleanup, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterAll, afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { db, getSnapshot } from './data/db'
import { syncPendingItems } from './data/syncEngine'
import type { Category, SyncQueueItem, Transaction, UserProfile } from './domain/types'
import { StatementImportPanel } from './features/imports/StatementImportPanel'
import { buildImportCandidates, parseStatementCsv } from './features/imports/statementImport'
import { toCivilDate } from './time/clock'

const user: UserProfile = {
  id: 'user-1',
  name: 'Ana',
  email: 'ana@example.test',
  createdAt: '2026-06-01T00:00:00.000Z',
}

const categories: Category[] = [
  { id: 'food', userId: user.id, name: 'Alimentação', color: '#f97316' },
]

function transaction(overrides: Partial<Transaction>): Transaction {
  return {
    id: overrides.id ?? crypto.randomUUID(),
    userId: user.id,
    kind: 'variable_expense',
    description: 'Caracterização',
    amount: 10,
    occurredAt: '2026-06-10',
    createdAt: '2026-06-10T12:00:00.000Z',
    ...overrides,
  }
}

describe('front-end stabilization characterization', () => {
  beforeEach(async () => {
    await db.delete()
    await db.open()
  })

  afterEach(() => cleanup())

  afterAll(async () => {
    await db.delete()
  })

  it('currently leaves the create failed when an offline create is followed by delete', async () => {
    const createItem: SyncQueueItem = {
      id: 'queue-create',
      userId: user.id,
      entity: 'transaction',
      entityId: 'deleted-local-transaction',
      operation: 'create',
      status: 'pending',
      createdAt: '2026-06-10T12:00:00.000Z',
    }
    const deleteItem: SyncQueueItem = {
      ...createItem,
      id: 'queue-delete',
      operation: 'delete',
      createdAt: '2026-06-10T12:01:00.000Z',
    }
    const markFailed = vi.fn().mockResolvedValue(undefined)
    const markSynced = vi.fn().mockResolvedValue(undefined)

    const result = await syncPendingItems([createItem, deleteItem], {
      loadEntity: vi.fn().mockResolvedValue(undefined),
      buildBatchItem: vi.fn().mockReturnValue({ queueItemId: deleteItem.id }),
      pushBatch: vi.fn().mockResolvedValue([{ queueItemId: deleteItem.id, status: 'synced' }]),
      markSynced,
      markFailed,
    })

    expect(markFailed).toHaveBeenCalledWith(createItem.id)
    expect(markSynced).toHaveBeenCalledWith(deleteItem.id)
    expect(result).toEqual({ synced: 1, failed: 1 })
  })

  it('keeps the Manaus civil date when UTC has already advanced after 20:00', () => {
    const lateEveningInManaus = new Date('2026-07-15T23:30:00-04:00')

    expect(lateEveningInManaus.toISOString().slice(0, 10)).toBe('2026-07-16')
    expect(toCivilDate(lateEveningInManaus, 'America/Manaus')).toBe('2026-07-15')
  })

  it('returns recent transactions first with deterministic tie-breakers in getSnapshot', async () => {
    await db.users.add(user)
    await db.transactions.bulkAdd([
      transaction({ id: 'newest', occurredAt: '2026-06-20', createdAt: '2026-06-20T12:00:00.000Z' }),
      transaction({ id: 'tie-b', occurredAt: '2026-06-15', createdAt: '2026-06-15T12:00:00.000Z' }),
      transaction({ id: 'created-later', occurredAt: '2026-06-15', createdAt: '2026-06-15T13:00:00.000Z' }),
      transaction({ id: 'tie-a', occurredAt: '2026-06-15', createdAt: '2026-06-15T12:00:00.000Z' }),
      transaction({ id: 'oldest', occurredAt: '2026-06-01', createdAt: '2026-06-01T12:00:00.000Z' }),
    ])

    const snapshot = await getSnapshot(user.id)

    expect(snapshot?.transactions.map((item) => item.id)).toEqual([
      'newest',
      'created-later',
      'tie-a',
      'tie-b',
      'oldest',
    ])
  })

  it('currently treats equal income and expense rows as duplicates because kind is absent from the key', () => {
    const existingExpense = transaction({
      id: 'expense',
      kind: 'variable_expense',
      description: 'Transferência',
      amount: 25,
      occurredAt: '2026-06-10',
    })
    const incomeRows = parseStatementCsv('data,descricao,valor\n2026-06-10,Transferência,25')

    expect(buildImportCandidates(incomeRows, categories, [existingExpense])[0]).toEqual(
      expect.objectContaining({ kind: 'variable_income', duplicate: true }),
    )
  })

  it('currently hides an invalid-file error after resetting to the empty import branch', async () => {
    const browserUser = userEvent.setup({ applyAccept: false })
    const invalidFile = new File(['invalid'], 'statement.txt', { type: 'text/plain' })

    render(<StatementImportPanel categories={categories} transactions={[]} onImport={vi.fn()} />)
    await browserUser.upload(screen.getByLabelText(/selecionar arquivo csv/i), invalidFile)

    expect(screen.queryByText(/selecione um arquivo csv/i)).not.toBeInTheDocument()
  })
})
