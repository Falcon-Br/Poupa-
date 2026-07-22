import { describe, expect, it } from 'vitest'
import { currentCivilDate, currentCivilMonth, type Clock } from './clock'

describe('civil clock', () => {
  it('keeps the Manaus calendar day when UTC has already advanced', () => {
    const clock: Clock = {
      now: () => new Date('2026-07-16T03:30:00.000Z'),
      timeZone: 'America/Manaus',
    }

    expect(currentCivilDate(clock)).toBe('2026-07-15')
    expect(currentCivilMonth(clock)).toBe('2026-07')
  })

  it('uses a fresh clock reading for each request', () => {
    let instant = new Date('2026-07-16T03:30:00.000Z')
    const clock: Clock = {
      now: () => instant,
      timeZone: 'America/Manaus',
    }

    expect(currentCivilDate(clock)).toBe('2026-07-15')

    instant = new Date('2026-07-16T04:05:00.000Z')

    expect(currentCivilDate(clock)).toBe('2026-07-16')
  })
})