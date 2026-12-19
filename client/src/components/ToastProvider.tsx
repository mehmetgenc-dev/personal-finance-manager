import { useCallback, useMemo, useRef, useState, type ReactNode } from 'react'
import { CloseIcon } from './Icons'
import { ToastContext, type ToastApi, type ToastKind } from './toast'

interface Toast {
  id: number
  message: string
  kind: ToastKind
}

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([])
  const nextId = useRef(1)

  const dismiss = useCallback((id: number) => setToasts((list) => list.filter((t) => t.id !== id)), [])

  const show = useCallback(
    (message: string, kind: ToastKind = 'success') => {
      const id = nextId.current++
      setToasts((list) => [...list, { id, message, kind }])
      // Warnings stay longer: they carry information the user should read
      window.setTimeout(() => dismiss(id), kind === 'success' ? 4000 : 9000)
    },
    [dismiss],
  )

  const api = useMemo<ToastApi>(() => ({ show }), [show])

  return (
    <ToastContext.Provider value={api}>
      {children}
      <div className="toast-region" aria-live="polite">
        {toasts.map((toast) => (
          <div key={toast.id} className={`alert alert-${toast.kind} toast`} role={toast.kind === 'error' ? 'alert' : 'status'}>
            <div style={{ flex: 1 }}>{toast.message}</div>
            <button type="button" className="btn-link" onClick={() => dismiss(toast.id)} aria-label="Dismiss">
              <CloseIcon />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}
