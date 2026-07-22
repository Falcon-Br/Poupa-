import 'fake-indexeddb/auto'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import type { Budget, Category, Transaction } from '../domain/types'
import { db, deleteCategory, updateCategory } from './db'

const userId = 'user-1'
const category: Category = {
  id: 'category-1',
  userId,
  name: 'Casa',
  color: '#111111',
}

const transaction: Transaction = {
  id: 'transaction-1',
  userId,
  kind: 'fixed_expense',
  description: 'Aluguel',
  amount: 1000,
  categoryId: category.id,
  occurredAt: '2026-07-22',
  createdAt: '2026-07-22T00:00:00.000Z',
}

const budget: Budget = {
  id: 'budget-1',
  userId,
  categoryId: category.id,
  name: 'Moradia',
  color: '#111111',
  budgetKind: 'expense',
  monthlyAmount: 1000,
  limitAmount: 1000,
  allocationMode: 'fixed',
  allocationValue: 1000,
  preset: 'custom',
  isAutomatic: false,
  period: 'monthly',
  createdAt: '2026-07-22T00:00:00.000Z',
}

describe('local category lifecycle', () => {
  beforeEach(async () => {
    await db.delete()
    await db.open()
    await db.categories.add(category)
  })

  afterEach(async () => {
    await db.delete()
  })

  it('updates the owned category and queues an update', async () => {
    await updateCategory(userId, category.id, { name: '  Moradia  ', color: '#176b5b' })

    expect(await db.categories.get(category.id)).toEqual({
      ...category,
      name: 'Moradia',
      color: '#176b5b',
    })
    const queueItem = await db.syncQueue.where('entityId').equals(category.id).first()
    expect(queueItem).toMatchObject({ userId, entity: 'category', operation: 'update', status: 'pending' })
  })

  it('deletes an unused owned category and queues a delete', async () => {
    await deleteCategory(userId, category.id)

    expect(await db.categories.get(category.id)).toBeUndefined()
    const queueItem = await db.syncQueue.where('entityId').equals(category.id).first()
    expect(queueItem).toMatchObject({ userId, entity: 'category', operation: 'delete', status: 'pending' })
  })

  it.each([
    ['transaction', async () => db.transactions.add(transaction)],
    ['budget', async () => db.budgets.add(budget)],
  ])('blocks deletion while the category is referenced by a %s', async (_reference, seedReference) => {
    await seedReference()

    await expect(deleteCategory(userId, category.id)).rejects.toThrow('CATEGORY_IN_USE')

    expect(await db.categories.get(category.id)).toEqual(category)
    expect(await db.syncQueue.where('entityId').equals(category.id).count()).toBe(0)
  })
})
