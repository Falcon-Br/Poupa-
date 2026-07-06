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

    render(<CategorySettingsPanel categories={categories} household={household} onAddCategory={onAddCategory} />)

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
    render(<CategorySettingsPanel categories={categories} onAddCategory={vi.fn().mockResolvedValue(undefined)} />)

    expect(screen.getByText('Alimentação')).toBeInTheDocument()
    expect(screen.getByText('Pessoal')).toBeInTheDocument()
  })
})
