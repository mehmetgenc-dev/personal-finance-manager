import type { ReactNode } from 'react'
import { toApiError } from '../api/errors'
import { AlertIcon } from './Icons'

/** Shows an API error with its message and trace id (useful when reporting a problem). */
export function ErrorAlert({ error, title }: { error: unknown; title?: string }) {
  if (!error) return null
  const apiError = toApiError(error)
  return (
    <div className="alert alert-error" role="alert">
      <AlertIcon />
      <div>
        {title && <strong>{title} </strong>}
        {apiError.message}
        {apiError.traceId && <span className="trace">Trace id: {apiError.traceId}</span>}
      </div>
    </div>
  )
}

export function EmptyState({ children }: { children: ReactNode }) {
  return <div className="empty">{children}</div>
}

export function Loading({ label = 'Loading…' }: { label?: string }) {
  return (
    <div className="loading" role="status">
      {label}
    </div>
  )
}

interface QueryViewProps<T> {
  query: { data: T | undefined; error: unknown; isPending: boolean }
  children: (data: T) => ReactNode
  loading?: ReactNode
}

/** Renders loading / error / data for one TanStack query. */
export function QueryView<T>({ query, children, loading }: QueryViewProps<T>) {
  if (query.isPending) return <>{loading ?? <Loading />}</>
  if (query.error) return <ErrorAlert error={query.error} />
  if (query.data === undefined) return null
  return <>{children(query.data)}</>
}
