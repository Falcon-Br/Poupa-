import { cleanup, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { Category } from '../../domain/types'
import { TransactionForm } from './TransactionForm'

const categories: Category[] = [
  { id: 'food', userId: 'user-1', name: 'Alimentação', color: '#f97316' },
  { id: 'home', userId: 'user-1', name: 'Casa', color: '#176b5b' },
]

describe('TransactionForm', () => {
  afterEach(() => {
    cleanup()
  })

  it('shows validation feedback and does not submit incomplete data', async () => {
    const user = userEvent.setup()
    const onSubmit = vi.fn().mockResolvedValue(undefined)

    render(<TransactionForm categories={categories} onSubmit={onSubmit} />)

    await user.click(screen.getByRole('button', { name: /adicionar gasto/i }))

    expect(await screen.findByText('Informe uma descrição.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits a valid expense with cents, category and date', async () => {
    const user = userEvent.setup()
    const onSubmit = vi.fn().mockResolvedValue(undefined)

    render(<TransactionForm categories={categories} onSubmit={onSubmit} />)

    const expenseForm = screen.getByRole('heading', { name: 'Gastos' }).closest('form') as HTMLFormElement
    await user.type(within(expenseForm).getByLabelText('Descrição do gasto'), 'Mercado')
    await user.type(within(expenseForm).getByLabelText('Detalhes'), 'Compra da semana')
    await user.type(within(expenseForm).getByLabelText('Valor'), '123,45')
    await user.click(within(expenseForm).getByRole('button', { name: /sem categoria/i }))
    await user.click(screen.getByRole('option', { name: 'Alimentação' }))
    await user.click(within(expenseForm).getByRole('button', { name: /adicionar gasto/i }))

    await waitFor(() => {
      expect(onSubmit).toHaveBeenCalledWith({
        kind: 'variable_expense',
        description: 'Mercado',
        details: 'Compra da semana',
        amount: 123.45,
        categoryId: 'food',
        occurredAt: new Date().toISOString().slice(0, 10),
      })
    })
  })

  it('submits fixed and variable income kinds', async () => {
    const user = userEvent.setup()
    const onSubmit = vi.fn().mockResolvedValue(undefined)

    render(<TransactionForm categories={categories} onSubmit={onSubmit} />)

    const incomeForm = screen.getByRole('heading', { name: 'Ganhos' }).closest('form') as HTMLFormElement
    await user.type(within(incomeForm).getByLabelText('Descrição do ganho'), 'Salario')
    await user.type(within(incomeForm).getByLabelText('Valor'), '500000')
    await user.click(within(incomeForm).getByRole('button', { name: /adicionar ganho/i }))

    await waitFor(() => {
      expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
        kind: 'fixed_income',
        description: 'Salario',
        amount: 5000,
      }))
    })

    await user.type(within(incomeForm).getByLabelText('Descrição do ganho'), 'Freela')
    await user.type(within(incomeForm).getByLabelText('Valor'), '70000')
    await user.click(within(incomeForm).getByRole('button', { name: 'Variável' }))
    await user.click(within(incomeForm).getByRole('button', { name: /adicionar ganho/i }))

    await waitFor(() => {
      expect(onSubmit).toHaveBeenLastCalledWith(expect.objectContaining({
        kind: 'variable_income',
        description: 'Freela',
        amount: 700,
      }))
    })
  })
})
