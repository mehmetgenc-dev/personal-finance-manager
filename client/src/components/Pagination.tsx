import { formatNumber } from '../lib/format'

interface PaginationProps {
  page: number
  totalPages: number
  totalCount: number
  pageSize: number
  onChange: (page: number) => void
}

export function Pagination({ page, totalPages, totalCount, pageSize, onChange }: PaginationProps) {
  if (totalCount === 0) return null
  const first = (page - 1) * pageSize + 1
  const last = Math.min(page * pageSize, totalCount)

  return (
    <nav className="pagination" aria-label="Pagination">
      <span className="muted small">
        {formatNumber(first)}–{formatNumber(last)} of {formatNumber(totalCount)}
      </span>
      <div className="actions">
        <button type="button" className="btn btn-small" disabled={page <= 1} onClick={() => onChange(page - 1)}>
          Previous
        </button>
        <span className="small">
          Page {page} of {Math.max(totalPages, 1)}
        </span>
        <button type="button" className="btn btn-small" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>
          Next
        </button>
      </div>
    </nav>
  )
}
