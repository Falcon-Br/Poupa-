import type { Transaction } from './types'

function compareDescending(left: string, right: string) {
  if (left === right) return 0
  return left > right ? -1 : 1
}

function compareAscending(left: string, right: string) {
  if (left === right) return 0
  return left < right ? -1 : 1
}

export function compareTransactionsByRecency(left: Transaction, right: Transaction) {
  return compareDescending(left.occurredAt, right.occurredAt)
    || compareDescending(left.createdAt, right.createdAt)
    || compareAscending(left.id, right.id)
}

export function sortTransactionsByRecency(transactions: readonly Transaction[]) {
  return [...transactions].sort(compareTransactionsByRecency)
}
