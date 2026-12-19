import type { TransactionFilter, TransactionStatus, TransactionType } from '../api/types'

export const PAGE_SIZE = 20

const TYPES: TransactionType[] = ['Opening', 'Income', 'Expense', 'TransferIn', 'TransferOut']
const STATUSES: TransactionStatus[] = ['Posted', 'Reversed']

function positiveInt(value: string | null): number | undefined {
  if (!value || !/^\d+$/.test(value)) return undefined
  const n = Number(value)
  return n > 0 ? n : undefined
}

function isoDate(value: string | null): string | undefined {
  return value && /^\d{4}-\d{2}-\d{2}$/.test(value) ? value : undefined
}

/**
 * The transaction filters live in the URL (?account=3&type=Expense&page=2) so a filtered
 * list can be bookmarked, shared and survives a reload. Anything invalid is ignored.
 */
export function filterFromParams(params: URLSearchParams): TransactionFilter {
  const type = params.get('type') as TransactionType | null
  const status = params.get('status') as TransactionStatus | null
  return {
    accountId: positiveInt(params.get('account')),
    categoryId: positiveInt(params.get('category')),
    transactionType: type && TYPES.includes(type) ? type : undefined,
    status: status && STATUSES.includes(status) ? status : undefined,
    dateFrom: isoDate(params.get('from')),
    dateTo: isoDate(params.get('to')),
    search: params.get('q')?.trim() || undefined,
    page: positiveInt(params.get('page')) ?? 1,
    pageSize: PAGE_SIZE,
  }
}

const PARAM_NAMES: Record<string, keyof TransactionFilter> = {
  account: 'accountId',
  category: 'categoryId',
  type: 'transactionType',
  status: 'status',
  from: 'dateFrom',
  to: 'dateTo',
  q: 'search',
  page: 'page',
}

export function paramsFromFilter(filter: TransactionFilter): URLSearchParams {
  const params = new URLSearchParams()
  for (const [name, key] of Object.entries(PARAM_NAMES)) {
    const value = filter[key]
    if (value === undefined || value === '' || (key === 'page' && value === 1)) continue
    params.set(name, String(value))
  }
  return params
}

export function hasActiveFilters(filter: TransactionFilter): boolean {
  return Boolean(
    filter.accountId || filter.categoryId || filter.transactionType || filter.status || filter.dateFrom || filter.dateTo || filter.search,
  )
}
