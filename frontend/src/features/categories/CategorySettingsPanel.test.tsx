import { cleanup, render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { Category, Household } from '../../domain/types'
import { CategorySettingsPanel } from './CategorySettingsPanel'

const household: Household = {
  id: 'household-1',
  ownerUserId: 'user-1',
  name: 'Casa Souza',
  createdAt: '2026-06-19T00:00:00.000Z',
}

const categories: Category[] = [
  { id: 'food', userId: 'user-1', name: 'Alimentação', color: '#f97316' },
]

describe('CategorySettingsPanel', () => {
  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
  })

  it('submits a category with the active household when sharing is enabled', async () => {
    const user = userEvent.setup()
    const onAddCategory = vi.fn().mockResolvedValue(undefined)

    render(<CategorySettingsPanel categories={categories} household={household} onAddCategory={onAddCategory} onUpdateCategory={vi.fn()} onDeleteCategory={vi.fn()} />)

    const categoryForm = screen.getByRole('heading', { name: 'Nova categoria' }).closest('form')
    expect(categoryForm).not.toBeNull()

    await user.type(within(categoryForm as HTMLFormElement).getByLabelText('Nome'), 'Mercado')
    await user.click(within(categoryForm as HTMLFormElement).getByRole('checkbox', { name: 'Compartilhar com grupo' }))
    await user.click(within(categoryForm as HTMLFormElement).getByRole('button', { name: 'Salvar categoria' }))

    expect(onAddCategory).toHaveBeenCalledWith({
      name: 'Mercado',
      color: '#176b5b',
      householdId: 'household-1',
    })
  })

  it('lists existing categories with ownership scope', () => {
    render(<CategorySettingsPanel categories={categories} onAddCategory={vi.fn().mockResolvedValue(undefined)} onUpdateCategory={vi.fn()} onDeleteCategory={vi.fn()} />)

    expect(screen.getByText('Alimentação')).toBeInTheDocument()
    expect(screen.getByText('Pessoal')).toBeInTheDocument()
  })

  it('edits an existing category and preserves its scope', async () => {
    const user = userEvent.setup()
    const onUpdateCategory = vi.fn().mockResolvedValue(undefined)
    render(<CategorySettingsPanel categories={categories} onAddCategory={vi.fn()} onUpdateCategory={onUpdateCategory} onDeleteCategory={vi.fn()} />)

    await user.click(screen.getByRole('button', { name: 'Editar Alimentação' }))
    const form = screen.getByRole('heading', { name: 'Editar categoria' }).closest('form') as HTMLFormElement
    const name = within(form).getByLabelText('Nome')
    await user.clear(name)
    await user.type(name, 'Mercado')
    await user.click(within(form).getByRole('button', { name: 'Salvar alterações' }))

    expect(onUpdateCategory).toHaveBeenCalledWith('food', {
      name: 'Mercado',
      color: '#f97316',
    })
  })

  it('keeps the in-use deletion error visible to the user', async () => {
    const user = userEvent.setup()
    const onDeleteCategory = vi.fn().mockRejectedValue(new Error('CATEGORY_IN_USE'))
    render(<CategorySettingsPanel categories={categories} onAddCategory={vi.fn()} onUpdateCategory={vi.fn()} onDeleteCategory={onDeleteCategory} />)

    await user.click(screen.getByRole('button', { name: 'Excluir Alimentação' }))
    await user.click(screen.getByRole('button', { name: 'Confirmar exclusão de Alimentação' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Esta categoria está em uso por transações ou orçamentos e não pode ser excluída.',
    )
    expect(screen.getByText('Alimentação')).toBeInTheDocument()
  })
  it('asks for confirmation before deleting a category', async () => {
    const user = userEvent.setup()
    const onDeleteCategory = vi.fn().mockResolvedValue(undefined)
    render(<CategorySettingsPanel categories={categories} onAddCategory={vi.fn()} onUpdateCategory={vi.fn()} onDeleteCategory={onDeleteCategory} />)

    await user.click(screen.getByRole('button', { name: 'Excluir Alimentação' }))
    expect(onDeleteCategory).not.toHaveBeenCalled()
    await user.click(screen.getByRole('button', { name: 'Confirmar exclusão de Alimentação' }))

    expect(onDeleteCategory).toHaveBeenCalledWith('food')
  })
})
