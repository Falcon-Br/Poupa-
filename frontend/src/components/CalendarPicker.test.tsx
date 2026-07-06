import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { CalendarDatePicker, CalendarMonthPicker } from './CalendarPicker'

describe('CalendarPicker', () => {
  it('selects an ISO transaction date with React DayPicker', async () => {
    const user = userEvent.setup()
    const onChange = vi.fn()

    render(<CalendarDatePicker label="Data" value="2026-07-03" onChange={onChange} />)

    await user.click(screen.getByRole('button', { name: '03/07/2026' }))
    await user.click(screen.getByRole('button', { name: /15 de julho de 2026/i }))

    expect(onChange).toHaveBeenCalledWith('2026-07-15')
  })

  it('selects an ISO month without showing day options', async () => {
    const user = userEvent.setup()
    const onChange = vi.fn()

    render(<CalendarMonthPicker label="Mês" value="2026-07" onChange={onChange} />)

    await user.click(screen.getByRole('button', { name: 'julho de 2026' }))

    expect(screen.queryByRole('button', { name: /20 de julho de 2026/i })).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: /^ago/i }))

    expect(onChange).toHaveBeenCalledWith('2026-08')
  })
})
