import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useSearchParams } from 'react-router'
import { transactionsApi } from '../api/endpoints'
import { TRANSACTION_TYPE_LABELS, type Account, type Transaction, type TransactionFilter, type TransactionType } from '../api/types'
import { ConfirmModal } from '../components/ConfirmModal'
import { EmptyState, ErrorAlert, Loading } from '../components/Feedback'
import { Field } from '../components/Field'
import { Modal } from '../components/Modal'
import { PageHeader } from '../components/PageHeader'
import { Pagination } from '../components/Pagination'
import { useToast } from '../components/toast'
import { today } from '../lib/dates'
import { formatDate, formatMoney } from '../lib/format'
import { useAccounts, useCategories, useMoneyMutation, useTransactions } from '../lib/queries'
import { transactionSchema, transferSchema, type TransactionForm, type TransferForm } from '../lib/schemas'
import { filterFromParams, hasActiveFilters, paramsFromFilter } from '../lib/transactionFilter'
import { useDebounced } from '../lib/useDebounced'

export function TransactionsPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const filter = filterFromParams(searchParams)
  const transactions = useTransactions(filter)
  const accounts = useAccounts(true)
  const categories = useCategories()

  const [dialog, setDialog] = useState<'income' | 'expense' | 'transfer' | null>(null)
  const [reversing, setReversing] = useState<Transaction | null>(null)

  /** Any filter change goes back to page 1. */
  const update = (changes: Partial<TransactionFilter>) =>
    setSearchParams(paramsFromFilter({ ...filter, page: 1, ...changes }), { replace: true })

  // Search box: type freely, query when typing stops
  const [searchText, setSearchText] = useState(filter.search ?? '')
  const debouncedSearch = useDebounced(searchText)
  useEffect(() => {
    const search = debouncedSearch.trim() || undefined
    setSearchParams(
      (current) => {
        const latest = filterFromParams(current)
        return latest.search === search ? current : paramsFromFilter({ ...latest, page: 1, search })
      },
      { replace: true },
    )
  }, [debouncedSearch, setSearchParams])

  const page = transactions.data
  const activeAccounts = (accounts.data ?? []).filter((a) => a.isActive)

  return (
    <>
      <PageHeader
        title="Transactions"
        description="Search, filter and record income, expenses and transfers."
        actions={
          <>
            <button type="button" className="btn" onClick={() => setDialog('transfer')} disabled={activeAccounts.length < 2}>
              Transfer
            </button>
            <button type="button" className="btn" onClick={() => setDialog('income')} disabled={activeAccounts.length === 0}>
              Add income
            </button>
            <button type="button" className="btn btn-primary" onClick={() => setDialog('expense')} disabled={activeAccounts.length === 0}>
              Add expense
            </button>
          </>
        }
      />

      <div className="card">
        <div className="filters" role="search">
          <Field label="Search">
            <input type="search" placeholder="Description…" value={searchText} onChange={(e) => setSearchText(e.target.value)} />
          </Field>
          <Field label="Account">
            <select value={filter.accountId ?? ''} onChange={(e) => update({ accountId: e.target.value ? Number(e.target.value) : undefined })}>
              <option value="">All accounts</option>
              {(accounts.data ?? []).map((a) => (
                <option key={a.accountId} value={a.accountId}>
                  {a.accountName}{a.isActive ? '' : ' (closed)'}
                </option>
              ))}
            </select>
          </Field>
          <Field label="Type">
            <select
              value={filter.transactionType ?? ''}
              onChange={(e) => update({ transactionType: (e.target.value || undefined) as TransactionType | undefined })}
            >
              <option value="">All types</option>
              {Object.entries(TRANSACTION_TYPE_LABELS).map(([value, label]) => (
                <option key={value} value={value}>{label}</option>
              ))}
            </select>
          </Field>
          <Field label="Category">
            <select value={filter.categoryId ?? ''} onChange={(e) => update({ categoryId: e.target.value ? Number(e.target.value) : undefined })}>
              <option value="">All categories</option>
              {(categories.data ?? []).map((c) => (
                <option key={c.categoryId} value={c.categoryId}>
                  {c.categoryName} ({c.categoryType.toLowerCase()})
                </option>
              ))}
            </select>
          </Field>
          <Field label="From">
            <input type="date" value={filter.dateFrom ?? ''} max={filter.dateTo} onChange={(e) => update({ dateFrom: e.target.value || undefined })} />
          </Field>
          <Field label="To">
            <input type="date" value={filter.dateTo ?? ''} min={filter.dateFrom} onChange={(e) => update({ dateTo: e.target.value || undefined })} />
          </Field>
          <Field label="Status">
            <select value={filter.status ?? 'Posted'} onChange={(e) => update({ status: e.target.value === 'Reversed' ? 'Reversed' : undefined })}>
              <option value="Posted">Posted</option>
              <option value="Reversed">Reversed</option>
            </select>
          </Field>
          {hasActiveFilters(filter) && (
            <button
              type="button"
              className="btn"
              onClick={() => {
                setSearchText('')
                setSearchParams(new URLSearchParams(), { replace: true })
              }}
            >
              Clear filters
            </button>
          )}
        </div>

        {transactions.error ? (
          <ErrorAlert error={transactions.error} />
        ) : !page ? (
          <Loading />
        ) : page.items.length === 0 ? (
          <EmptyState>{hasActiveFilters(filter) ? 'No transactions match these filters.' : 'No transactions yet.'}</EmptyState>
        ) : (
          <>
            <div className="table-wrap" style={{ opacity: transactions.isPlaceholderData ? 0.6 : 1 }}>
              <table>
                <thead>
                  <tr>
                    <th>Date</th>
                    <th>Description</th>
                    <th>Account</th>
                    <th>Type</th>
                    <th className="num">Amount</th>
                    <th aria-label="Actions" />
                  </tr>
                </thead>
                <tbody>
                  {page.items.map((t) => (
                    <tr key={t.transactionId} className={t.status === 'Reversed' ? 'reversed' : ''}>
                      <td>{formatDate(t.transactionDate)}</td>
                      <td>
                        <div>{t.description || <span className="muted">No description</span>}</div>
                        {t.categoryName && <div className="muted small">{t.categoryName}</div>}
                      </td>
                      <td>{t.accountName}</td>
                      <td>
                        <span className="badge">{TRANSACTION_TYPE_LABELS[t.transactionType]}</span>
                      </td>
                      <td className={`num ${t.signedAmount < 0 ? 'negative' : 'positive'}`}>{formatMoney(t.signedAmount, t.currencyCode)}</td>
                      <td className="actions-cell" style={{ textAlign: 'right' }}>
                        {t.status === 'Posted' && t.transactionType !== 'Opening' && (
                          <button type="button" className="btn btn-small" onClick={() => setReversing(t)}>
                            Reverse
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination
              page={page.page}
              totalPages={page.totalPages}
              totalCount={page.totalCount}
              pageSize={page.pageSize}
              onChange={(p) => setSearchParams(paramsFromFilter({ ...filter, page: p }))}
            />
          </>
        )}
      </div>

      {(dialog === 'income' || dialog === 'expense') && (
        <TransactionModal type={dialog === 'income' ? 'Income' : 'Expense'} accounts={activeAccounts} onClose={() => setDialog(null)} />
      )}
      {dialog === 'transfer' && <TransferModal accounts={activeAccounts} onClose={() => setDialog(null)} />}
      {reversing && <ReverseModal transaction={reversing} onClose={() => setReversing(null)} />}
    </>
  )
}

function TransactionModal({ type, accounts, onClose }: { type: 'Income' | 'Expense'; accounts: Account[]; onClose: () => void }) {
  const toast = useToast()
  const categories = useCategories(type)
  const post = useMoneyMutation(transactionsApi.post)
  const { register, handleSubmit, formState } = useForm<TransactionForm>({
    resolver: zodResolver(transactionSchema),
    defaultValues: { transactionType: type, accountId: accounts[0]?.accountId, transactionDate: today(), description: '' },
  })

  const submit = handleSubmit(async (v) => {
    const result = await post.mutateAsync({ ...v, categoryId: v.categoryId ?? null, description: v.description || null })
    if (result.budgetAlert) {
      // Saved either way; the alert is information the user should see
      toast.show(result.budgetAlert.message, 'warning')
    } else {
      toast.show(`${type} saved.`)
    }
    onClose()
  })

  return (
    <Modal title={type === 'Income' ? 'Add income' : 'Add expense'} onClose={onClose}>
      <form className="form" onSubmit={(e) => void submit(e).catch(() => undefined)} noValidate>
        <ErrorAlert error={post.error} />
        <div className="form-row">
          <Field label="Account" error={formState.errors.accountId?.message}>
            <select {...register('accountId', { valueAsNumber: true })}>
              {accounts.map((a) => (
                <option key={a.accountId} value={a.accountId}>
                  {a.accountName} ({formatMoney(a.availableBalance, a.currencyCode)})
                </option>
              ))}
            </select>
          </Field>
          <Field label="Category" error={formState.errors.categoryId?.message}>
            <select {...register('categoryId', { setValueAs: (v: string) => (v ? Number(v) : undefined) })}>
              <option value="">No category</option>
              {(categories.data ?? []).map((c) => (
                <option key={c.categoryId} value={c.categoryId}>{c.categoryName}</option>
              ))}
            </select>
          </Field>
        </div>
        <div className="form-row">
          <Field label="Amount" error={formState.errors.amount?.message}>
            <input type="number" step="0.01" min="0" inputMode="decimal" autoFocus {...register('amount', { valueAsNumber: true })} />
          </Field>
          <Field label="Date" error={formState.errors.transactionDate?.message}>
            <input type="date" max={today()} {...register('transactionDate')} />
          </Field>
        </div>
        <Field label="Description" error={formState.errors.description?.message}>
          <input maxLength={250} {...register('description')} />
        </Field>
        <div className="form-actions">
          <button type="button" className="btn" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn btn-primary" disabled={formState.isSubmitting}>Save</button>
        </div>
      </form>
    </Modal>
  )
}

function TransferModal({ accounts, onClose }: { accounts: Account[]; onClose: () => void }) {
  const toast = useToast()
  const transfer = useMoneyMutation(transactionsApi.transfer)
  const { register, handleSubmit, formState } = useForm<TransferForm>({
    resolver: zodResolver(transferSchema),
    defaultValues: {
      fromAccountId: accounts[0]?.accountId,
      toAccountId: accounts[1]?.accountId,
      transactionDate: today(),
      description: '',
    },
  })

  const submit = handleSubmit(async (v) => {
    await transfer.mutateAsync({ ...v, description: v.description || null })
    toast.show('Transfer saved.')
    onClose()
  })

  const option = (a: Account) => (
    <option key={a.accountId} value={a.accountId}>
      {a.accountName} · {a.currencyCode} ({formatMoney(a.availableBalance, a.currencyCode)})
    </option>
  )

  return (
    <Modal title="Transfer between accounts" onClose={onClose}>
      <form className="form" onSubmit={(e) => void submit(e).catch(() => undefined)} noValidate>
        <ErrorAlert error={transfer.error} />
        <div className="form-row">
          <Field label="From" error={formState.errors.fromAccountId?.message}>
            <select {...register('fromAccountId', { valueAsNumber: true })}>{accounts.map(option)}</select>
          </Field>
          <Field label="To" error={formState.errors.toAccountId?.message}>
            <select {...register('toAccountId', { valueAsNumber: true })}>{accounts.map(option)}</select>
          </Field>
        </div>
        <div className="form-row">
          <Field label="Amount" error={formState.errors.amount?.message}>
            <input type="number" step="0.01" min="0" inputMode="decimal" autoFocus {...register('amount', { valueAsNumber: true })} />
          </Field>
          <Field label="Date" error={formState.errors.transactionDate?.message}>
            <input type="date" max={today()} {...register('transactionDate')} />
          </Field>
        </div>
        <Field label="Description" error={formState.errors.description?.message}>
          <input maxLength={250} {...register('description')} />
        </Field>
        <p className="muted small" style={{ margin: 0 }}>Both accounts must use the same currency.</p>
        <div className="form-actions">
          <button type="button" className="btn" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn btn-primary" disabled={formState.isSubmitting}>Transfer</button>
        </div>
      </form>
    </Modal>
  )
}

function ReverseModal({ transaction, onClose }: { transaction: Transaction; onClose: () => void }) {
  const toast = useToast()
  const reverse = useMoneyMutation(() => transactionsApi.reverse(transaction.transactionId))
  const isTransfer = transaction.transferRef !== null

  return (
    <ConfirmModal
      title="Reverse transaction"
      confirmLabel="Reverse"
      danger
      pending={reverse.isPending}
      error={reverse.error}
      onClose={onClose}
      onConfirm={() =>
        reverse.mutate(undefined, {
          onSuccess: () => {
            toast.show('Transaction reversed.')
            onClose()
          },
        })
      }
    >
      Reverse {formatMoney(transaction.amount, transaction.currencyCode)} on {formatDate(transaction.transactionDate)}?
      The balance is restored and the record is kept as reversed.
      {isTransfer && ' Both sides of the transfer are reversed.'}
    </ConfirmModal>
  )
}
