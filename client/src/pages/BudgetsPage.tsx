import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { budgetsApi } from '../api/endpoints'
import type { BudgetStatusItem } from '../api/types'
import { ConfirmModal } from '../components/ConfirmModal'
import { EmptyState, ErrorAlert, QueryView } from '../components/Feedback'
import { Field } from '../components/Field'
import { Modal } from '../components/Modal'
import { PageHeader } from '../components/PageHeader'
import { ProgressBar, StatusBadge } from '../components/Status'
import { useToast } from '../components/toast'
import { addMonths, currentMonth, monthInputToDate } from '../lib/dates'
import { formatMoney, formatMonth, formatPercent } from '../lib/format'
import { useBudgets, useCategories, useMoneyMutation } from '../lib/queries'
import { budgetSchema, type BudgetForm } from '../lib/schemas'

export function BudgetsPage() {
  const [month, setMonth] = useState(currentMonth())
  const [editing, setEditing] = useState<BudgetStatusItem | 'new' | null>(null)
  const [removing, setRemoving] = useState<BudgetStatusItem | null>(null)
  const budgets = useBudgets(monthInputToDate(month))

  const totals = (budgets.data ?? []).reduce(
    (sum, b) => ({ limit: sum.limit + b.limitAmount, spent: sum.spent + b.spentAmount }),
    { limit: 0, spent: 0 },
  )

  return (
    <>
      <PageHeader
        title="Budgets"
        description="Monthly spending limits per expense category. Amounts are in TRY."
        actions={
          <>
            <button type="button" className="btn" aria-label="Previous month" onClick={() => setMonth(addMonths(month, -1))}>‹</button>
            <input type="month" aria-label="Month" value={month} onChange={(e) => e.target.value && setMonth(e.target.value)} />
            <button type="button" className="btn" aria-label="Next month" onClick={() => setMonth(addMonths(month, 1))}>›</button>
            <button type="button" className="btn btn-primary" onClick={() => setEditing('new')}>Set budget</button>
          </>
        }
      />

      <div className="card">
        <div className="card-header">
          <h2>{formatMonth(monthInputToDate(month))}</h2>
          {totals.limit > 0 && (
            <span className="muted small">
              {formatMoney(totals.spent)} spent of {formatMoney(totals.limit)} budgeted
            </span>
          )}
        </div>
        <QueryView query={budgets}>
          {(list) =>
            list.length === 0 ? (
              <EmptyState>No budgets for this month.</EmptyState>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Category</th>
                      <th style={{ width: '32%' }}>Used</th>
                      <th className="num">Spent</th>
                      <th className="num">Limit</th>
                      <th className="num">Remaining</th>
                      <th>Status</th>
                      <th aria-label="Actions" />
                    </tr>
                  </thead>
                  <tbody>
                    {list.map((b) => (
                      <tr key={b.budgetId}>
                        <td><strong>{b.categoryName}</strong></td>
                        <td>
                          <ProgressBar value={b.usagePercent} status={b.status} label={`${b.categoryName} budget used`} />
                          <span className="muted small">{formatPercent(b.usagePercent)}</span>
                        </td>
                        <td className="num">{formatMoney(b.spentAmount)}</td>
                        <td className="num">{formatMoney(b.limitAmount)}</td>
                        <td className={`num ${b.remainingAmount < 0 ? 'negative' : ''}`}>{formatMoney(b.remainingAmount)}</td>
                        <td><StatusBadge status={b.status} /></td>
                        <td className="actions-cell">
                          <div className="actions" style={{ justifyContent: 'flex-end' }}>
                            <button type="button" className="btn btn-small" onClick={() => setEditing(b)}>Edit</button>
                            <button type="button" className="btn btn-small btn-danger" onClick={() => setRemoving(b)}>Delete</button>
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

      {editing && (
        <BudgetModal budget={editing === 'new' ? null : editing} month={month} onClose={() => setEditing(null)} />
      )}
      {removing && <DeleteBudgetModal budget={removing} onClose={() => setRemoving(null)} />}
    </>
  )
}

function BudgetModal({ budget, month, onClose }: { budget: BudgetStatusItem | null; month: string; onClose: () => void }) {
  const toast = useToast()
  const categories = useCategories('Expense')
  const save = useMoneyMutation(budgetsApi.set)
  const { register, handleSubmit, formState } = useForm<BudgetForm>({
    resolver: zodResolver(budgetSchema),
    defaultValues: {
      categoryId: budget?.categoryId,
      periodMonth: budget ? budget.periodMonth.slice(0, 7) : month,
      limitAmount: budget?.limitAmount,
    },
  })

  const submit = handleSubmit(async (v) => {
    await save.mutateAsync({ categoryId: v.categoryId, periodMonth: monthInputToDate(v.periodMonth), limitAmount: v.limitAmount })
    toast.show('Budget saved.')
    onClose()
  })

  return (
    <Modal title={budget ? `Edit ${budget.categoryName} budget` : 'Set budget'} onClose={onClose}>
      <form className="form" onSubmit={(e) => void submit(e).catch(() => undefined)} noValidate>
        <ErrorAlert error={save.error} />
        {/* When editing, category and month are fixed: shown read-only, kept from defaultValues */}
        {budget ? (
          <Field label="Category">
            <input readOnly value={budget.categoryName} />
          </Field>
        ) : (
          <Field label="Category" error={formState.errors.categoryId?.message}>
            <select {...register('categoryId', { valueAsNumber: true })}>
              <option value="">Choose…</option>
              {(categories.data ?? []).map((c) => (
                <option key={c.categoryId} value={c.categoryId}>{c.categoryName}</option>
              ))}
            </select>
          </Field>
        )}
        <div className="form-row">
          <Field label="Month" error={formState.errors.periodMonth?.message}>
            {budget ? <input readOnly value={formatMonth(budget.periodMonth)} /> : <input type="month" {...register('periodMonth')} />}
          </Field>
          <Field label="Monthly limit (TRY)" error={formState.errors.limitAmount?.message}>
            <input type="number" step="0.01" min="0" autoFocus {...register('limitAmount', { valueAsNumber: true })} />
          </Field>
        </div>
        <p className="muted small" style={{ margin: 0 }}>Setting a budget for a category that already has one replaces its limit.</p>
        <div className="form-actions">
          <button type="button" className="btn" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn btn-primary" disabled={formState.isSubmitting}>Save</button>
        </div>
      </form>
    </Modal>
  )
}

function DeleteBudgetModal({ budget, onClose }: { budget: BudgetStatusItem; onClose: () => void }) {
  const toast = useToast()
  const remove = useMoneyMutation(() => budgetsApi.remove(budget.budgetId))
  return (
    <ConfirmModal
      title="Delete budget"
      confirmLabel="Delete"
      danger
      pending={remove.isPending}
      error={remove.error}
      onClose={onClose}
      onConfirm={() =>
        remove.mutate(undefined, {
          onSuccess: () => {
            toast.show('Budget deleted.')
            onClose()
          },
        })
      }
    >
      Delete the <strong>{budget.categoryName}</strong> budget for {formatMonth(budget.periodMonth)}? Transactions are not affected.
    </ConfirmModal>
  )
}
