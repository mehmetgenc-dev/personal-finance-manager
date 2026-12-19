import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Link } from 'react-router'
import { accountsApi } from '../api/endpoints'
import { ACCOUNT_TYPE_LABELS, CURRENCIES, type Account } from '../api/types'
import { ConfirmModal } from '../components/ConfirmModal'
import { EmptyState, ErrorAlert, QueryView } from '../components/Feedback'
import { Field } from '../components/Field'
import { Modal } from '../components/Modal'
import { PageHeader } from '../components/PageHeader'
import { useToast } from '../components/toast'
import { today } from '../lib/dates'
import { formatDate, formatMoney } from '../lib/format'
import { useAccounts, useMoneyMutation } from '../lib/queries'
import { accountSchema, optionalNumber, type AccountForm } from '../lib/schemas'

export function AccountsPage() {
  const [showClosed, setShowClosed] = useState(false)
  const [creating, setCreating] = useState(false)
  const [renaming, setRenaming] = useState<Account | null>(null)
  const [closing, setClosing] = useState<Account | null>(null)
  const accounts = useAccounts(showClosed)

  return (
    <>
      <PageHeader
        title="Accounts"
        description="Cash, bank accounts, credit cards and savings."
        actions={
          <>
            <label className="small">
              <input type="checkbox" checked={showClosed} onChange={(e) => setShowClosed(e.target.checked)} /> Show closed
            </label>
            <button type="button" className="btn btn-primary" onClick={() => setCreating(true)}>
              New account
            </button>
          </>
        }
      />

      <div className="card">
        <QueryView query={accounts}>
          {(list) =>
            list.length === 0 ? (
              <EmptyState>No accounts yet.</EmptyState>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Account</th>
                      <th>Type</th>
                      <th className="num">Balance</th>
                      <th className="num">Available</th>
                      <th>Opened</th>
                      <th aria-label="Actions" />
                    </tr>
                  </thead>
                  <tbody>
                    {list.map((a) => (
                      <tr key={a.accountId} className={a.isActive ? '' : 'reversed'}>
                        <td>
                          <strong>{a.accountName}</strong>
                          {!a.isActive && <span className="badge" style={{ marginLeft: 8 }}>Closed</span>}
                        </td>
                        <td>
                          {ACCOUNT_TYPE_LABELS[a.accountType]} <span className="muted">· {a.currencyCode}</span>
                        </td>
                        <td className={`num ${a.balance < 0 ? 'negative' : ''}`}>{formatMoney(a.balance, a.currencyCode)}</td>
                        <td className="num">
                          {formatMoney(a.availableBalance, a.currencyCode)}
                          {a.creditLimit !== null && (
                            <div className="muted small">limit {formatMoney(a.creditLimit, a.currencyCode)}</div>
                          )}
                        </td>
                        <td>{formatDate(a.createdAt)}</td>
                        <td className="actions-cell">
                          <div className="actions" style={{ justifyContent: 'flex-end' }}>
                            <Link className="btn btn-small" to={`/transactions?account=${a.accountId}`}>
                              Transactions
                            </Link>
                            {a.isActive && (
                              <>
                                <button type="button" className="btn btn-small" onClick={() => setRenaming(a)}>
                                  Edit
                                </button>
                                <button type="button" className="btn btn-small btn-danger" onClick={() => setClosing(a)}>
                                  Close
                                </button>
                              </>
                            )}
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )
          }
        </QueryView>
      </div>

      {creating && <CreateAccountModal onClose={() => setCreating(false)} />}
      {renaming && <EditAccountModal account={renaming} onClose={() => setRenaming(null)} />}
      {closing && <CloseAccountModal account={closing} onClose={() => setClosing(null)} />}
    </>
  )
}

function CreateAccountModal({ onClose }: { onClose: () => void }) {
  const toast = useToast()
  const create = useMoneyMutation(accountsApi.create)
  const { register, handleSubmit, control, formState } = useForm<AccountForm>({
    resolver: zodResolver(accountSchema),
    defaultValues: { accountName: '', accountType: 'Bank', currencyCode: 'TRY', openingBalance: 0, openingDate: today() },
  })
  const isCard = useWatch({ control, name: 'accountType' }) === 'CreditCard'

  const submit = handleSubmit(async (v) => {
    await create.mutateAsync({
      accountName: v.accountName,
      accountType: v.accountType,
      currencyCode: v.currencyCode,
      openingBalance: v.openingBalance,
      // The API refuses a credit limit on anything but a credit card
      creditLimit: v.accountType === 'CreditCard' ? v.creditLimit : null,
      openingDate: v.openingDate || null,
    })
    toast.show(`Account "${v.accountName}" opened.`)
    onClose()
  })

  return (
    <Modal title="New account" onClose={onClose}>
      <form className="form" onSubmit={(e) => void submit(e).catch(() => undefined)} noValidate>
        <ErrorAlert error={create.error} />
        <Field label="Name" error={formState.errors.accountName?.message}>
          <input autoFocus {...register('accountName')} />
        </Field>
        <div className="form-row">
          <Field label="Type" error={formState.errors.accountType?.message}>
            <select {...register('accountType')}>
              {Object.entries(ACCOUNT_TYPE_LABELS).map(([value, label]) => (
                <option key={value} value={value}>{label}</option>
              ))}
            </select>
          </Field>
          <Field label="Currency" error={formState.errors.currencyCode?.message}>
            <select {...register('currencyCode')}>
              {CURRENCIES.map((c) => <option key={c}>{c}</option>)}
            </select>
          </Field>
        </div>
        <div className="form-row">
          <Field label="Opening balance" error={formState.errors.openingBalance?.message}>
            <input type="number" step="0.01" min="0" {...register('openingBalance', { valueAsNumber: true })} />
          </Field>
          <Field label="Opening date" error={formState.errors.openingDate?.message}>
            <input type="date" max={today()} {...register('openingDate')} />
          </Field>
        </div>
        {isCard && (
          <Field label="Credit limit" error={formState.errors.creditLimit?.message}>
            <input type="number" step="0.01" min="0" {...register('creditLimit', { setValueAs: optionalNumber })} />
          </Field>
        )}
        <div className="form-actions">
          <button type="button" className="btn" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn btn-primary" disabled={formState.isSubmitting}>Open account</button>
        </div>
      </form>
    </Modal>
  )
}

function EditAccountModal({ account, onClose }: { account: Account; onClose: () => void }) {
  const toast = useToast()
  const [name, setName] = useState(account.accountName)
  const [limit, setLimit] = useState(account.creditLimit?.toString() ?? '')
  const update = useMoneyMutation((body: { accountName: string; creditLimit?: number | null }) =>
    accountsApi.update(account.accountId, body),
  )
  const isCard = account.accountType === 'CreditCard'
  const nameError = name.trim() === '' ? 'Account name is required.' : undefined

  return (
    <Modal title={`Edit ${account.accountName}`} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(e) => {
          e.preventDefault()
          if (nameError) return
          update.mutate(
            { accountName: name.trim(), creditLimit: isCard && limit !== '' ? Number(limit) : null },
            {
              onSuccess: () => {
                toast.show('Account updated.')
                onClose()
              },
            },
          )
        }}
      >
        <ErrorAlert error={update.error} />
        <Field label="Name" error={nameError}>
          <input autoFocus value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        {isCard && (
          <Field label="Credit limit" help="Leave empty to keep the current limit.">
            <input type="number" step="0.01" min="0" value={limit} onChange={(e) => setLimit(e.target.value)} />
          </Field>
        )}
        <div className="form-actions">
          <button type="button" className="btn" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn btn-primary" disabled={update.isPending || !!nameError}>Save</button>
        </div>
      </form>
    </Modal>
  )
}

function CloseAccountModal({ account, onClose }: { account: Account; onClose: () => void }) {
  const toast = useToast()
  const close = useMoneyMutation(() => accountsApi.close(account.accountId))
  return (
    <ConfirmModal
      title="Close account"
      confirmLabel="Close account"
      danger
      pending={close.isPending}
      error={close.error}
      onClose={onClose}
      onConfirm={() =>
        close.mutate(undefined, {
          onSuccess: () => {
            toast.show(`"${account.accountName}" closed.`)
            onClose()
          },
        })
      }
    >
      Close <strong>{account.accountName}</strong>? The balance must be zero; its history is kept.
    </ConfirmModal>
  )
}
