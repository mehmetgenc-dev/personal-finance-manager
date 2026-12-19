import { describe, expect, it } from 'vitest'
import type { CategoryBreakdownItem, SavingsPlanResult } from '../api/types'
import { foldCategories } from './foldCategories'
import { planRows } from './planRows'

const item = (name: string, total: number, share: number): CategoryBreakdownItem => ({
  categoryId: 1,
  categoryName: name,
  transactionCount: 1,
  totalAmount: total,
  sharePercent: share,
})

describe('foldCategories', () => {
  it('sorts by amount and folds the tail into "Other"', () => {
    const rows = foldCategories([item('A', 10, 10), item('B', 50, 50), item('C', 25, 25), item('D', 15, 15)], 2)
    expect(rows.map((r) => r.name)).toEqual(['B', 'C', 'Other (2)'])
    expect(rows[2]).toMatchObject({ total: 25, share: 25, count: 2 })
  })

  it('labels a missing category', () => {
    expect(foldCategories([{ ...item('x', 1, 100), categoryName: null }])[0]?.name).toBe('Uncategorized')
  })
})

describe('planRows', () => {
  it('accumulates the starting amount and the contributions', () => {
    const result = {
      currencyCode: 'TRY',
      schedule: [
        { month: 1, openingBalance: 1000, contribution: 100, grossInterest: 0, withholdingTax: 0, netInterest: 10, closingBalance: 1110 },
        { month: 2, openingBalance: 1110, contribution: 100, grossInterest: 0, withholdingTax: 0, netInterest: 12, closingBalance: 1222 },
      ],
    } as SavingsPlanResult
    expect(planRows(result).map((r) => r.contributed)).toEqual([1100, 1200])
  })
})
