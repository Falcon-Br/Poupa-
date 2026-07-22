import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createSyncBatchItem, pushSyncBatch } from './api'

describe('planning sync payloads', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn().mockImplementation((url: string) => Promise.resolve({
      ok: true,
      json: vi.fn().mockResolvedValue(url.endsWith('/api/v1/auth/antiforgery')
        ? { token: 'csrf-token' }
        : { results: [] }),
      text: vi.fn().mockResolvedValue(''),
    })))
  })

  it('preserves householdId without sending owner identity in a category payload', () => {
    const batchItem = createSyncBatchItem({
      id: 'queue-1',
      userId: 'user-1',
      entity: 'category',
      entityId: 'category-1',
      operation: 'create',
      status: 'pending',
      createdAt: '2026-06-19T12:00:00.000Z',
    }, {
      id: 'category-1',
      userId: 'user-1',
      householdId: 'household-1',
      name: 'Mercado',
      color: '#176b5b',
    })

    expect(batchItem).toEqual({
      queueItemId: 'queue-1',
      entity: 'category',
      entityId: 'category-1',
      operation: 'create',
      payload: {
        id: 'category-1',
        householdId: 'household-1',
        name: 'Mercado',
        color: '#176b5b',
      },
    })
  })

  it('preserves householdId and enum mapping without sending owner identity in a goal payload', () => {
    const batchItem = createSyncBatchItem({
      id: 'queue-2',
      userId: 'user-1',
      entity: 'goal',
      entityId: 'goal-1',
      operation: 'create',
      status: 'pending',
      createdAt: '2026-06-19T12:00:00.000Z',
    }, {
      id: 'goal-1',
      userId: 'user-1',
      householdId: 'household-1',
      kind: 'saving',
      name: 'Reserva',
      targetAmount: 1000,
      currentAmount: 250,
    })

    expect(batchItem.payload).toEqual({
      id: 'goal-1',
      householdId: 'household-1',
      kind: 'Saving',
      name: 'Reserva',
      targetAmount: 1000,
      currentAmount: 250,
    })
  })

  it('maps fixed and variable income transaction kinds in sync payloads', () => {
    const fixedIncome = createSyncBatchItem({
      id: 'queue-income-1',
      userId: 'user-1',
      entity: 'transaction',
      entityId: 'transaction-income-1',
      operation: 'create',
      status: 'pending',
      createdAt: '2026-06-19T12:00:00.000Z',
    }, {
      id: 'transaction-income-1',
      userId: 'user-1',
      kind: 'fixed_income',
      description: 'Salario',
      details: 'Contrato principal',
      amount: 5000,
      categoryId: 'income-category',
      occurredAt: '2026-06-05',
      createdAt: '2026-06-05T10:00:00.000Z',
    })

    const variableIncome = createSyncBatchItem({
      id: 'queue-income-2',
      userId: 'user-1',
      entity: 'transaction',
      entityId: 'transaction-income-2',
      operation: 'create',
      status: 'pending',
      createdAt: '2026-06-19T12:00:00.000Z',
    }, {
      id: 'transaction-income-2',
      userId: 'user-1',
      kind: 'variable_income',
      description: 'Freela',
      amount: 700,
      occurredAt: '2026-06-12',
      createdAt: '2026-06-12T10:00:00.000Z',
    })

    expect(fixedIncome.payload).toEqual(expect.objectContaining({
      kind: 'FixedIncome',
      details: 'Contrato principal',
      categoryId: 'income-category',
    }))
    expect(variableIncome.payload).toEqual(expect.objectContaining({ kind: 'VariableIncome' }))
    expect(fixedIncome.payload).not.toHaveProperty('userId')
    expect(variableIncome.payload).not.toHaveProperty('userId')
  })

  it('posts a protected identity-free batch with an antiforgery token', async () => {
    await pushSyncBatch([
      {
        queueItemId: 'queue-1',
        entity: 'transaction',
        entityId: 'transaction-1',
        operation: 'create',
        payload: {
          id: 'transaction-1',
          kind: 'VariableExpense',
          description: 'Mercado',
          amount: 120,
          occurredAt: '2026-06-18',
        },
      },
    ])

    expect(fetch).toHaveBeenNthCalledWith(
      1,
      'http://localhost:5254/api/v1/auth/antiforgery',
      expect.objectContaining({ credentials: 'include' }),
    )
    expect(fetch).toHaveBeenNthCalledWith(
      2,
      'http://localhost:5254/api/v1/sync/push',
      expect.objectContaining({
        headers: {
          'Content-Type': 'application/json',
          'X-CSRF-TOKEN': 'csrf-token',
        },
        body: JSON.stringify({
          items: [
            {
              queueItemId: 'queue-1',
              entity: 'transaction',
              entityId: 'transaction-1',
              operation: 'create',
              payload: {
                id: 'transaction-1',
                kind: 'VariableExpense',
                description: 'Mercado',
                amount: 120,
                occurredAt: '2026-06-18',
              },
            },
          ],
        }),
      }),
    )
  })

  it('falls back to port 5000 when the default API port is unreachable', async () => {
    const fetchMock = vi.fn()
      .mockRejectedValueOnce(new TypeError('Failed to fetch'))
      .mockRejectedValueOnce(new TypeError('Failed to fetch'))
      .mockResolvedValueOnce({
        ok: true,
        json: vi.fn().mockResolvedValue({ token: 'fallback-token' }),
        text: vi.fn().mockResolvedValue(''),
      })
      .mockResolvedValueOnce({
        ok: true,
        json: vi.fn().mockResolvedValue({ results: [] }),
        text: vi.fn().mockResolvedValue(''),
      })

    vi.stubGlobal('fetch', fetchMock)

    await pushSyncBatch([])

    expect(fetchMock).toHaveBeenNthCalledWith(1, 'http://localhost:5254/api/v1/auth/antiforgery', expect.any(Object))
    expect(fetchMock).toHaveBeenNthCalledWith(2, 'http://127.0.0.1:5254/api/v1/auth/antiforgery', expect.any(Object))
    expect(fetchMock).toHaveBeenNthCalledWith(3, 'http://localhost:5000/api/v1/auth/antiforgery', expect.any(Object))
    expect(fetchMock).toHaveBeenNthCalledWith(4, 'http://localhost:5000/api/v1/sync/push', expect.any(Object))
  })
})
