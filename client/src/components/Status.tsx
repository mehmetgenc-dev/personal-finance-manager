import type { BudgetStatus } from '../api/types'
import { AlertIcon, CheckIcon, WarningIcon } from './Icons'

const statusText: Record<BudgetStatus, string> = { Ok: 'On track', Warning: 'Warning', Exceeded: 'Exceeded' }

/** Status is never shown by colour alone: icon + label + colour. */
export function StatusBadge({ status }: { status: BudgetStatus }) {
  const icon = status === 'Ok' ? <CheckIcon /> : status === 'Warning' ? <WarningIcon /> : <AlertIcon />
  return (
    <span className={`badge badge-${status.toLowerCase()}`}>
      {icon}
      {statusText[status]}
    </span>
  )
}

export function ProgressBar({ value, status, label }: { value: number; status?: BudgetStatus; label: string }) {
  const width = Math.max(0, Math.min(100, value))
  return (
    <div
      className={`progress ${status ? status.toLowerCase() : ''}`}
      role="progressbar"
      aria-label={label}
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={Math.round(width)}
    >
      <span style={{ width: `${width}%` }} />
    </div>
  )
}
