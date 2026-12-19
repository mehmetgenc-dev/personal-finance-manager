import type { ReactNode } from 'react'
import { ErrorAlert } from './Feedback'
import { Modal } from './Modal'

interface ConfirmModalProps {
  title: string
  children: ReactNode
  confirmLabel: string
  danger?: boolean
  pending: boolean
  error: unknown
  onConfirm: () => void
  onClose: () => void
}

/** Asks before an action that cannot be undone from the UI (close, reverse, delete). */
export function ConfirmModal({ title, children, confirmLabel, danger, pending, error, onConfirm, onClose }: ConfirmModalProps) {
  return (
    <Modal title={title} onClose={onClose}>
      <div className="form">
        <ErrorAlert error={error} />
        <div>{children}</div>
        <div className="form-actions">
          <button type="button" className="btn" onClick={onClose}>
            Cancel
          </button>
          <button type="button" className={`btn ${danger ? 'btn-danger' : 'btn-primary'}`} disabled={pending} onClick={onConfirm}>
            {pending ? 'Working…' : confirmLabel}
          </button>
        </div>
      </div>
    </Modal>
  )
}
