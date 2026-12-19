// Formatting helpers. One locale for the whole UI keeps numbers consistent.
export const LOCALE = 'en-GB'

const moneyFormatters = new Map<string, Intl.NumberFormat>()

export function formatMoney(value: number, currency = 'TRY'): string {
  let formatter = moneyFormatters.get(currency)
  if (!formatter) {
    formatter = new Intl.NumberFormat(LOCALE, {
      style: 'currency',
      currency,
      currencyDisplay: 'narrowSymbol',
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    })
    moneyFormatters.set(currency, formatter)
  }
  return formatter.format(value)
}

/** Short form for axis ticks: 12.5K, 1.2M. */
export function formatCompact(value: number): string {
  return new Intl.NumberFormat(LOCALE, { notation: 'compact', maximumFractionDigits: 1 }).format(value)
}

export function formatPercent(value: number, digits = 1): string {
  return `${value.toLocaleString(LOCALE, { minimumFractionDigits: digits, maximumFractionDigits: digits })}%`
}

export function formatNumber(value: number): string {
  return value.toLocaleString(LOCALE)
}

/**
 * The API sends dates without a time zone ("2026-12-10T00:00:00").
 * Reading only the date part avoids shifting the day in time zones west of UTC.
 */
export function parseApiDate(value: string): Date {
  const [y, m, d] = value.slice(0, 10).split('-').map(Number)
  return new Date(y ?? 1970, (m ?? 1) - 1, d ?? 1)
}

export function formatDate(value: string | null | undefined): string {
  if (!value) return '–'
  return parseApiDate(value).toLocaleDateString(LOCALE, { day: '2-digit', month: 'short', year: 'numeric' })
}

export function formatMonth(value: string): string {
  return parseApiDate(value).toLocaleDateString(LOCALE, { month: 'long', year: 'numeric' })
}
