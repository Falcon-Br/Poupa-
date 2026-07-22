import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { Category } from '../../domain/types'
import { StatementImportPanel } from './StatementImportPanel'

const categories: Category[] = [
  { id: 'food', userId: 'u1', name: 'Alimentacao', color: '#f97316' },
]

describe('StatementImportPanel', () => {
  afterEach(() => cleanup())

  it('reads transactions from an uploaded bank CSV file and imports only after confirmation', async () => {
    const user = userEvent.setup()
    const onImport = vi.fn().mockResolvedValue(undefined)
    const csv = ` Extrato Conta Corrente\nConta ;47764147\nPeriodo ;03/06/2026 a 03/07/2026\nSaldo ;1.724,94\n\nData Lancamento;Historico;Descricao;Valor;Saldo\n03/07/2026;Pix recebido;Norma Maria De Queiroz;17,00;1.724,94\n03/07/2026;Pix enviado ;Quentinhas De Filo;-17,00;1.707,94`
    const file = new File([csv], 'Extrato-03-06-2026-a-03-07-2026-CSV.csv', { type: 'text/csv' })
    Object.defineProperty(file, 'text', { value: async () => csv })

    render(<StatementImportPanel categories={categories} transactions={[]} onImport={onImport} />)

    await user.upload(screen.getByLabelText(/selecionar arquivo csv/i), file)

    expect(await screen.findByText('2 linhas lidas')).toBeInTheDocument()
    expect(screen.getByText(/Pix recebido - Norma Maria De Queiroz/)).toBeInTheDocument()
    expect(onImport).not.toHaveBeenCalled()

    await user.click(screen.getByRole('button', { name: /adicionar novos/i }))

    await waitFor(() => {
      expect(onImport).toHaveBeenCalledWith([
        expect.objectContaining({
          occurredAt: '2026-07-03',
          description: 'Pix recebido - Norma Maria De Queiroz',
          amount: 17,
          kind: 'variable_income',
        }),
        expect.objectContaining({
          occurredAt: '2026-07-03',
          description: 'Pix enviado - Quentinhas De Filo',
          amount: 17,
          kind: 'variable_expense',
        }),
      ])
    })

    expect(await screen.findByText('2 lançamentos importados.')).toBeInTheDocument()
  })

  it('loads a CSV by drag and drop', async () => {
    const onImport = vi.fn().mockResolvedValue(undefined)
    const csv = 'data,descricao,valor\n2026-07-01,Compra arrastada,-10'
    const file = new File([csv], 'extrato.csv', { type: 'text/csv' })
    Object.defineProperty(file, 'text', { value: async () => csv })

    render(<StatementImportPanel categories={categories} transactions={[]} onImport={onImport} />)

    const dropzone = screen.getByText(/selecionar arquivo csv/i).closest('label') as HTMLLabelElement
    fireEvent.dragOver(dropzone, { dataTransfer: { dropEffect: 'copy' } })
    fireEvent.drop(dropzone, { dataTransfer: { files: [file] } })

    expect(await screen.findByText('1 linha lida')).toBeInTheDocument()
    expect(screen.getByText('Compra arrastada')).toBeInTheDocument()
    expect(onImport).not.toHaveBeenCalled()
  })

  it('keeps an invalid-file error visible and accepts a corrected CSV', async () => {
    const user = userEvent.setup({ applyAccept: false })
    const invalidFile = new File(['invalid'], 'statement.txt', { type: 'text/plain' })
    const csv = 'data,descricao,valor\n2026-07-01,Compra corrigida,-10'
    const correctedFile = new File([csv], 'statement.csv', { type: 'text/csv' })
    Object.defineProperty(correctedFile, 'text', { value: async () => csv })

    render(<StatementImportPanel categories={categories} transactions={[]} onImport={vi.fn()} />)

    await user.upload(screen.getByLabelText(/selecionar arquivo csv/i), invalidFile)

    expect(screen.getByRole('alert')).toHaveTextContent(/selecione um arquivo csv/i)

    fireEvent.change(screen.getByLabelText(/selecionar arquivo csv/i), { target: { files: [] } })
    expect(screen.getByRole('alert')).toHaveTextContent(/selecione um arquivo csv/i)

    await user.upload(screen.getByLabelText(/selecionar arquivo csv/i), correctedFile)

    expect(await screen.findByText('Compra corrigida')).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('paginates imported rows by ten before importing', async () => {
    const user = userEvent.setup()
    const onImport = vi.fn().mockResolvedValue(undefined)
    const csv = [
      'data,descricao,valor',
      ...Array.from({ length: 12 }, (_, index) => '2026-07-' + String(index + 1).padStart(2, '0') + ',Compra ' + (index + 1) + ',-' + (index + 1)),
    ].join('\n')
    const file = new File([csv], 'extrato.csv', { type: 'text/csv' })
    Object.defineProperty(file, 'text', { value: async () => csv })

    render(<StatementImportPanel categories={categories} transactions={[]} onImport={onImport} />)

    expect(screen.queryByText(/aguardando csv/i)).not.toBeInTheDocument()

    await user.upload(screen.getByLabelText(/selecionar arquivo csv/i), file)

    expect(await screen.findByText('12 linhas lidas')).toBeInTheDocument()
    expect(screen.getByText('Compra 10')).toBeInTheDocument()
    expect(screen.queryByText('Compra 11')).not.toBeInTheDocument()
    expect(onImport).not.toHaveBeenCalled()

    await user.click(screen.getByRole('button', { name: /próxima página/i }))

    expect(screen.getByText('Compra 11')).toBeInTheDocument()
    expect(screen.getByText('11-12 de 12')).toBeInTheDocument()
  })
})