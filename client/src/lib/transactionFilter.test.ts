import { describe, expect, it } from 'vitest'
import { filterFromParams, hasActiveFilters, PAGE_SIZE, paramsFromFilter } from './transactionFilter'

describe('transaction filter <-> URL', () => {
  it('reads valid parameters', () => {
    const filter = filterFromParams(new URLSearchParams('account=3&type=Expense&from=2026-01-01&q=coffee&page=2'))
    expect(filter).toEqual({
      accountId: 3,
      categoryId: undefined,
      transactionType: 'Expense',
      status: undefined,
      dateFrom: '2026-01-01',
      dateTo: undefined,
      search: 'coffee',
      page: 2,
      pageSize: PAGE_SIZE,
    })
  })

  it('ignores invalid values instead of sending them to the API', () => {
    const filter = filterFromParams(new URLSearchParams('account=abc&type=Hack&from=01.01.2026&page=-1&status=Deleted'))
    expect(filter.accountId).toBeUndefined()
    expect(filter.transactionType).toBeUndefined()
    expect(filter.dateFrom).toBeUndefined()
    expect(filter.status).toBeUndefined()
    expect(filter.page).toBe(1)
    expect(hasActiveFilters(filter)).toBe(false)
  })

  it('round-trips and leaves out page 1 and empty values', () => {
    const params = paramsFromFilter({ accountId: 5, search: 'rent', page: 1, pageSize: PAGE_SIZE })
    expect(params.toString()).toBe('account=5&q=rent')
    expect(filterFromParams(params).accountId).toBe(5)
  })
})
