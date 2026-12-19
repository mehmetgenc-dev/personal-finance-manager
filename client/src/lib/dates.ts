// Local calendar dates as "YYYY-MM-DD" strings (what <input type="date"> uses).

function pad(n: number): string {
  return String(n).padStart(2, '0')
}

export function toIsoDate(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

export function today(): string {
  return toIsoDate(new Date())
}

/** First day of the month that contains the given ISO date (defaults to today). */
export function monthStart(isoDate: string = today()): string {
  return isoDate.slice(0, 7) + '-01'
}

/** "2026-12" (for <input type="month">) -> "2026-12-01". */
export function monthInputToDate(value: string): string {
  return value + '-01'
}

/** Adds whole months to a "YYYY-MM" value. */
export function addMonths(month: string, delta: number): string {
  const [y, m] = month.split('-').map(Number)
  const d = new Date(y ?? 1970, (m ?? 1) - 1 + delta, 1)
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}`
}

export function currentMonth(): string {
  return today().slice(0, 7)
}

export function currentYear(): number {
  return Number(today().slice(0, 4))
}
