import { describe, expect, it } from 'vitest'
import {
  buildImportCandidates,
  parseStatementCsv,
} from './statementImport'
import type { Category, Transaction } from '../../domain/types'

const categories: Category[] = [
  { id: 'food', userId: 'u1', name: 'Alimentacao', color: '#f97316' },
  { id: 'transport', userId: 'u1', name: 'Transporte', color: '#2563eb' },
]

const existingTransactions: Transaction[] = [
  {
    id: 't1',
    userId: 'u1',
    kind: 'variable_expense',
    description: 'Uber centro',
    amount: 18.5,
    categoryId: 'transport',
    occurredAt: '2026-06-10',
    createdAt: '2026-06-10T10:00:00.000Z',
  },
]

describe('statement import', () => {
  it('parses csv rows with signed amounts into import rows', () => {
    const csv = `data,descricao,valor\n2026-06-10,Uber centro,-18.50\n2026-06-11,Salario,5000`

    expect(parseStatementCsv(csv)).toEqual([
      {
        occurredAt: '2026-06-10',
        description: 'Uber centro',
        amount: 18.5,
        kind: 'variable_expense',
        rawAmount: -18.5,
      },
      {
        occurredAt: '2026-06-11',
        description: 'Salario',
        amount: 5000,
        kind: 'variable_income',
        rawAmount: 5000,
      },
    ])
  })


  it('parses bank statement csv with metadata and semicolon header', () => {
    const csv = ` Extrato Conta Corrente
Conta ;47764147
Periodo ;03/06/2026 a 03/07/2026
Saldo ;1.724,94

Data Lancamento;Historico;Descricao;Valor;Saldo
03/07/2026;Pix recebido;Norma Maria De Queiroz;17,00;1.724,94
03/07/2026;Pix enviado ;99 Food;-30,37;1.888,44`

    expect(parseStatementCsv(csv)).toEqual([
      {
        occurredAt: '2026-07-03',
        description: 'Pix recebido - Norma Maria De Queiroz',
        amount: 17,
        kind: 'variable_income',
        rawAmount: 17,
      },
      {
        occurredAt: '2026-07-03',
        description: 'Pix enviado - 99 Food',
        amount: 30.37,
        kind: 'variable_expense',
        rawAmount: -30.37,
      },
    ])
  })
  it('classifies rows by matching category names in the description', () => {
    const rows = parseStatementCsv('data,descricao,valor\n2026-06-10,Transporte aplicativo,-22')

    expect(buildImportCandidates(rows, categories, [])).toEqual([
      expect.objectContaining({
        categoryId: 'transport',
        duplicate: false,
      }),
    ])
  })


  it('marks repeated rows from the same file as duplicates', () => {
    const rows = parseStatementCsv('data,descricao,valor\n2026-06-10,Mercado,-25\n2026-06-10, Mercado ,-25,00')

    expect(buildImportCandidates(rows, categories, [])).toEqual([
      expect.objectContaining({ duplicate: false }),
      expect.objectContaining({
        duplicate: true,
        duplicateReason: 'Linha duplicada no arquivo.',
      }),
    ])
  })
  it('marks duplicates by same date, normalized description, and amount', () => {
    const rows = parseStatementCsv('data,descricao,valor\n2026-06-10, uber   centro ,-18,50')

    expect(buildImportCandidates(rows, categories, existingTransactions)).toEqual([
      expect.objectContaining({
        duplicate: true,
        duplicateReason: 'Mesmo dia, descricao, valor e tipo ja existem.',
      }),
    ])
  })

  it('keeps income and expense rows with equal date, description, and amount distinct', () => {
    const rows = parseStatementCsv('data,descricao,valor\n2026-06-10,Transferencia,25\n2026-06-10,Transferencia,-25')

    expect(buildImportCandidates(rows, categories, [])).toEqual([
      expect.objectContaining({ kind: 'variable_income', duplicate: false }),
      expect.objectContaining({ kind: 'variable_expense', duplicate: false }),
    ])
  })
})
