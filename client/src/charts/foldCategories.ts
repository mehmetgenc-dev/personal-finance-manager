import type { CategoryBreakdownItem } from '../api/types'

export const MAX_BARS = 7

export interface CategoryRow {
  name: string
  total: number
  share: number
  count: number
}

/** Folds the long tail into "Other" so the chart never needs more than MAX_BARS bars. */
export function foldCategories(items: CategoryBreakdownItem[], max = MAX_BARS): CategoryRow[] {
  const sorted = [...items].sort((a, b) => b.totalAmount - a.totalAmount)
  const rows: CategoryRow[] = sorted.slice(0, max).map((i) => ({
    name: i.categoryName ?? 'Uncategorized',
    total: i.totalAmount,
    share: i.sharePercent,
    count: i.transactionCount,
  }))
  const rest = sorted.slice(max)
  if (rest.length > 0) {
    rows.push({
      name: `Other (${rest.length})`,
      total: rest.reduce((sum, i) => sum + i.totalAmount, 0),
      share: rest.reduce((sum, i) => sum + i.sharePercent, 0),
      count: rest.reduce((sum, i) => sum + i.transactionCount, 0),
    })
  }
  return rows
}
