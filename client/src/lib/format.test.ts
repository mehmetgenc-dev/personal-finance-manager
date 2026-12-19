import { describe, expect, it } from 'vitest'
import { formatDate, formatMoney, parseApiDate } from './format'

describe('parseApiDate', () => {
  it('keeps the calendar day of a date without time zone', () => {
    const d = parseApiDate('2026-12-10T00:00:00')
    expect([d.getFullYear(), d.getMonth(), d.getDate()]).toEqual([2026, 11, 10])
  })
})

describe('formatting', () => {
  it('formats money with two decimals and the currency', () => {
    expect(formatMoney(1234.5, 'TRY')).toMatch(/1,234\.50/)
    expect(formatMoney(-20, 'USD')).toMatch(/-?US?\$20\.00|-\$20\.00/)
  })

  it('shows a dash for a missing date', () => {
    expect(formatDate(null)).toBe('–')
    expect(formatDate('2026-03-05T00:00:00')).toBe('05 Mar 2026')
  })
})
