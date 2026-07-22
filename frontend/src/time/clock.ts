export interface Clock {
  now: () => Date
  timeZone?: string
}

export const systemClock: Clock = {
  now: () => new Date(),
}

export function currentCivilDate(clock: Clock = systemClock) {
  return toCivilDate(clock.now(), clock.timeZone)
}

export function currentCivilMonth(clock: Clock = systemClock) {
  return currentCivilDate(clock).slice(0, 7)
}

export function toCivilDate(date: Date, timeZone?: string) {
  if (!timeZone) {
    return formatCivilDate(date.getFullYear(), date.getMonth() + 1, date.getDate())
  }

  const parts = new Intl.DateTimeFormat('en-US', {
    day: '2-digit',
    month: '2-digit',
    timeZone,
    year: 'numeric',
  }).formatToParts(date)
  const values = Object.fromEntries(parts.map((part) => [part.type, part.value]))

  return values.year + '-' + values.month + '-' + values.day
}

function formatCivilDate(year: number, month: number, day: number) {
  return year + '-' + String(month).padStart(2, '0') + '-' + String(day).padStart(2, '0')
}