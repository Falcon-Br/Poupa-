import type { Category, Transaction, TransactionKind } from '../../domain/types'

export interface StatementImportRow {
  occurredAt: string
  description: string
  amount: number
  rawAmount: number
  kind: TransactionKind
}

export interface StatementImportCandidate extends StatementImportRow {
  categoryId?: string
  duplicate: boolean
  duplicateReason?: string
}

interface StatementColumnMap {
  date: number
  description: number
  amount: number
  history?: number
}

export function parseStatementCsv(csv: string): StatementImportRow[] {
  const lines = csv
    .split(/\r?\n/)
    .map((line) => line.trim())
    .filter(Boolean)

  if (lines.length < 2) return []

  const delimiter = detectDelimiter(lines)
  const headerIndex = lines.findIndex((line) => getStatementColumnMap(splitStatementLine(line, delimiter)) !== null)
  if (headerIndex < 0) return []

  const headerColumns = splitStatementLine(lines[headerIndex], delimiter)
  const columnMap = getStatementColumnMap(headerColumns)
  if (!columnMap) return []

  return lines.slice(headerIndex + 1).flatMap((line) => {
    const columns = normalizeStatementColumns(splitStatementLine(line, delimiter), headerColumns.length, columnMap)
    const date = columns[columnMap.date]
    const history = columnMap.history === undefined ? '' : columns[columnMap.history]
    const description = columns[columnMap.description]
    const rawAmount = parseAmount(columns[columnMap.amount])

    if (!date || !Number.isFinite(rawAmount)) {
      return []
    }

    const candidateDescription = buildDescription(history, description)
    if (!candidateDescription) return []

    return [
      {
        occurredAt: normalizeDate(date),
        description: candidateDescription,
        amount: Math.abs(rawAmount),
        rawAmount,
        kind: rawAmount >= 0 ? 'variable_income' : 'variable_expense',
      },
    ]
  })
}

export function buildImportCandidates(
  rows: StatementImportRow[],
  categories: Category[],
  existingTransactions: Transaction[],
): StatementImportCandidate[] {
  const seenRows = new Set<string>()

  return rows.map((row) => {
    const categoryId = classifyCategory(row.description, categories)
    const duplicateKey = getTransactionDuplicateKey(row)
    const duplicateInFile = seenRows.has(duplicateKey)
    const duplicateInHistory = existingTransactions.some((transaction) => isSameTransaction(transaction, row))
    seenRows.add(duplicateKey)

    return {
      ...row,
      categoryId,
      duplicate: duplicateInFile || duplicateInHistory,
      duplicateReason: duplicateInFile
        ? 'Linha duplicada no arquivo.'
        : duplicateInHistory
          ? 'Mesmo dia, descricao, valor e tipo ja existem.'
          : undefined,
    }
  })
}

function detectDelimiter(lines: string[]) {
  const headerLike = lines.find((line) => /data|valor|descri|histor/i.test(normalizeText(line))) ?? lines[0]
  return headerLike.split(';').length >= headerLike.split(',').length ? ';' : ','
}

function splitStatementLine(line: string, delimiter: string) {
  const columns: string[] = []
  let current = ''
  let insideQuotes = false

  for (let index = 0; index < line.length; index += 1) {
    const char = line[index]
    const next = line[index + 1]

    if (char === '"' && next === '"' && insideQuotes) {
      current += '"'
      index += 1
      continue
    }

    if (char === '"') {
      insideQuotes = !insideQuotes
      continue
    }

    if (char === delimiter && !insideQuotes) {
      columns.push(current.trim())
      current = ''
      continue
    }

    current += char
  }

  columns.push(current.trim())
  return columns
}

function normalizeStatementColumns(columns: string[], expectedLength: number, columnMap: StatementColumnMap) {
  if (columns.length <= expectedLength) return columns

  const overflow = columns.length - expectedLength
  const normalized = [...columns]
  normalized.splice(columnMap.amount, overflow + 1, columns.slice(columnMap.amount, columnMap.amount + overflow + 1).join(','))
  return normalized
}

function getStatementColumnMap(columns: string[]): StatementColumnMap | null {
  const normalized = columns.map(normalizeHeader)
  const date = normalized.findIndex((column) => column === 'data' || column.includes('data lancamento'))
  const amount = normalized.findIndex((column) => column === 'valor' || column.includes('valor'))
  const history = normalized.findIndex((column) => column === 'historico' || column.includes('historico'))
  const description = normalized.findIndex((column) => column === 'descricao' || column.includes('descricao'))

  if (date < 0 || amount < 0) return null
  if (description < 0 && history < 0) return null

  return {
    date,
    amount,
    description: description >= 0 ? description : history,
    history: history >= 0 ? history : undefined,
  }
}

function parseAmount(value: string) {
  const normalized = value
    .replace(/\s/g, '')
    .replace(/R\$/gi, '')
    .replace(/\.(?=\d{3}(\D|$))/g, '')
    .replace(',', '.')

  return Number(normalized)
}

function normalizeDate(value: string) {
  const trimmed = value.trim()
  const brDate = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(trimmed)

  if (brDate) {
    const [, day, month, year] = brDate
    return `${year}-${month}-${day}`
  }

  return trimmed.slice(0, 10)
}

function buildDescription(history: string, description: string) {
  const parts = [history, description]
    .map((part) => part.trim())
    .filter(Boolean)

  return Array.from(new Set(parts)).join(' - ')
}

function classifyCategory(description: string, categories: Category[]) {
  const normalizedDescription = normalizeText(description)
  const match = categories.find((category) => normalizedDescription.includes(normalizeText(category.name)))
  return match?.id
}

function isSameTransaction(transaction: Transaction, row: StatementImportRow) {
  return getTransactionDuplicateKey(transaction) === getTransactionDuplicateKey(row)
}

function getTransactionDuplicateKey(transaction: Pick<Transaction, 'occurredAt' | 'description' | 'amount' | 'kind'>) {
  return [
    transaction.occurredAt,
    normalizeText(transaction.description),
    Math.round(transaction.amount * 100),
    transaction.kind,
  ].join('|')
}

function normalizeHeader(value: string) {
  return normalizeText(value)
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
}

function normalizeText(value: string) {
  return value.trim().toLowerCase().replace(/\s+/g, ' ')
}