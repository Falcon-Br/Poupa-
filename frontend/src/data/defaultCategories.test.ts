import 'fake-indexeddb/auto'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import type { Category, UserProfile } from '../domain/types'
import { db, reconcileServerCategories, storeAuthenticatedProfile } from './db'

const user: UserProfile = {
  id: 'user-default-categories',
  name: 'Category user',
  email: 'category-user@example.test',
  createdAt: '2026-07-15T00:00:00.000Z',
}

describe('authoritative default category reconciliation', () => {
  beforeEach(async () => {
    await db.delete()
    await db.open()
    localStorage.clear()
  })

  afterEach(async () => {
    await db.delete()
    localStorage.clear()
  })

  it('does not create a second local default catalog during authentication', async () => {
    await storeAuthenticatedProfile(user)

    expect(await db.categories.where('userId').equals(user.id).count()).toBe(0)
  })

  it('maps legacy Casa references to the authoritative Moradia category', async () => {
    const localCategory: Category = {
      id: 'local-casa',
      userId: user.id,
      name: 'Casa',
      color: '#000000',
    }
    const serverCategory: Category = {
      id: 'server-moradia',
      userId: user.id,
      name: 'Moradia',
      color: '#176b5b',
    }
    await db.users.add(user)
    await db.categories.add(localCategory)
    await db.transactions.add({
      id: 'transaction-casa',
      userId: user.id,
      kind: 'fixed_expense',
      description: 'Aluguel',
      amount: 1000,
      categoryId: localCategory.id,
      occurredAt: '2026-07-01',
      createdAt: '2026-07-01T00:00:00.000Z',
    })
    await db.budgets.add({
      id: 'budget-casa',
      userId: user.id,
      categoryId: localCategory.id,
      name: 'Moradia',
      color: '#000000',
      budgetKind: 'expense',
      monthlyAmount: 1000,
      limitAmount: 1000,
      allocationMode: 'fixed',
      allocationValue: 1000,
      preset: 'essential',
      isAutomatic: true,
      period: 'monthly',
      createdAt: '2026-07-01T00:00:00.000Z',
    })
    await db.syncQueue.add({
      id: 'queue-casa',
      userId: user.id,
      entity: 'category',
      entityId: localCategory.id,
      operation: 'create',
      status: 'pending',
      createdAt: '2026-07-01T00:00:00.000Z',
    })

    await reconcileServerCategories(user.id, [serverCategory])

    expect(await db.categories.get(localCategory.id)).toBeUndefined()
    expect(await db.categories.get(serverCategory.id)).toEqual(serverCategory)
    expect((await db.transactions.get('transaction-casa'))?.categoryId).toBe(serverCategory.id)
    expect((await db.budgets.get('budget-casa'))?.categoryId).toBe(serverCategory.id)
    expect(await db.syncQueue.get('queue-casa')).toBeUndefined()
  })
})
