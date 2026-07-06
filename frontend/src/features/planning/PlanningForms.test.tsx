import { cleanup, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { PlanningForms } from './PlanningForms'
import type { Household } from '../../domain/types'

const household: Household = {
  id: 'household-1',
  ownerUserId: 'user-1',
  name: 'Casa Souza',
  createdAt: '2026-06-19T00:00:00.000Z',
}

describe('PlanningForms', () => {
  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
  })

  it('does not show category creation by default', () => {
    render(
      <PlanningForms
        household={household}
        onAddCategory={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onAddPredictableIncome={vi.fn().mockResolvedValue(undefined)}
      />,
    )

    expect(screen.queryByRole('heading', { name: 'Categoria' })).not.toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Renda previsível' })).toBeInTheDocument()
  })
})
