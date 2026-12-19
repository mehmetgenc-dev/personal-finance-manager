import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { goalsApi } from '../api/endpoints'
import type { GoalStatus, SavingsGoal } from '../api/types'
import { ConfirmModal } from '../components/ConfirmModal'
import { EmptyState, ErrorAlert, QueryView } from '../components/Feedback'
import { Field } from '../components/Field'
import { Modal } from '../components/Modal'
import { PageHeader } from '../components/PageHeader'
import { ProgressBar } from '../components/Status'
import { useToast } from '../components/toast'
import { today } from '../lib/dates'
import { formatDate, formatMoney, formatPercent } from '../lib/format'
import { useGoals, useMoneyMutation } from '../lib/queries'
import { contributionSchema, goalSchema, type ContributionForm, type GoalForm } from '../lib/schemas'

const statusLabel: Record<GoalStatus, string> = { Active: 'Active', Completed: 'Completed', Cancelled: 'Cancelled' }

export function GoalsPage() {
  const goals = useGoals()
  const [creating, setCreating] = useState(false)
  const [contributing, setContributing] = useState<SavingsGoal | null>(null)
  const [cancelling, setCancelling] = useState<SavingsGoal | null>(null)

  return (
    <>
      <PageHeader
        title="Savings goals"
        description="Targets you are saving towards and how much to put aside each month."
        actions={<button type="button" className="btn btn-primary" onClick={() => setCreating(true)}>New goal</button>}
      />

      <QueryView query={goals}>
        {(list) =>
          list.length === 0 ? (
            <div className="card"><EmptyState>No savings goals yet.</EmptyState></div>
          ) : (
            <div className="grid grid-2">
              {list.map((g) => (
                <article key={g.goalId} className="card stack" style={{ gap: 12, opacity: g.status === 'Cancelled' ? 0.65 : 1 }}>
                  <div className="card-header" style={{ marginBottom: 0 }}>
                    <h2>{g.goalName}</h2>
                    <span className={`badge ${g.status === 'Completed' ? 'badge-ok' : ''}`}>{statusLabel[g.status]}</span>
                  </div>
                  <div>
                    <div className="stat"><span className="value">{formatMoney(g.currentAmount)}</span> <span className="muted">of {formatMoney(g.targetAmount)}</span></div>
                  </div>
                  <ProgressBar value={g.progressPercent} label={`${g.goalName} progress`} />
                  <dl className="muted small" style={{ display: 'grid', gridTemplateColumns: 'auto 1fr', gap: '4px 12px', margin: 0 }}>
                    <dt>Progress</dt><dd style={{ margin: 0 }}>{formatPercent(g.progressPercent)}</dd>
                    <dt>Remaining</dt><dd style={{ margin: 0 }}>{formatMoney(g.remainingAmount)}</dd>
                    <dt>Target date</dt><dd style={{ margin: 0 }}>{g.targetDate ? `${formatDate(g.targetDate)}${g.monthsLeft !== null ? ` (${g.monthsLeft} months left)` : ''}` : 'None'}</dd>
                    {g.monthlyNeeded !== null && g.status === 'Active' && (
                      <><dt>Needed per month</dt><dd style={{ margin: 0 }}><strong>{formatMoney(g.monthlyNeeded)}</strong></dd></>
                    )}
                  </dl>
                  {g.status === 'Active' && (
                    <div className="actions">
                      <button type="button" className="btn btn-primary btn-small" onClick={() => setContributing(g)}>Add money</button>
                      <button type="button" className="btn btn-small btn-danger" onClick={() => setCancelling(g)}>Cancel goal</button>
                    </div>
                  )}
                </article>
              ))}
            </div>
          )
        }
      </QueryView>

      {creating && <CreateGoalModal onClose={() => setCreating(false)} />}
      {contributing && <ContributionModal goal={contributing} onClose={() => setContributing(null)} />}
      {cancelling && <CancelGoalModal goal={cancelling} onClose={() => setCancelling(null)} />}
    </>
  )
}

function CreateGoalModal({ onClose }: { onClose: () => void }) {
  const toast = useToast()
  const create = useMoneyMutation(goalsApi.create)
  const { register, handleSubmit, formState } = useForm<GoalForm>({
    resolver: zodResolver(goalSchema),
    defaultValues: { goalName: '', initialAmount: 0, targetDate: '' },
  })

  const submit = handleSubmit(async (v) => {
    await create.mutateAsync({ ...v, targetDate: v.targetDate || null })
    toast.show(`Goal "${v.goalName}" created.`)
    onClose()
  })

  return (
    <Modal title="New savings goal" onClose={onClose}>
      <form className="form" onSubmit={(e) => void submit(e).catch(() => undefined)} noValidate>
        <ErrorAlert error={create.error} />
        <Field label="Name" error={formState.errors.goalName?.message}>
          <input autoFocus placeholder="e.g. Summer holiday" {...register('goalName')} />
        </Field>
        <div className="form-row">
          <Field label="Target amount" error={formState.errors.targetAmount?.message}>
            <input type="number" step="0.01" min="0" {...register('targetAmount', { valueAsNumber: true })} />
          </Field>
          <Field label="Already saved" error={formState.errors.initialAmount?.message}>
            <input type="number" step="0.01" min="0" {...register('initialAmount', { valueAsNumber: true })} />
          </Field>
        </div>
        <Field label="Target date" error={formState.errors.targetDate?.message} help="Optional. Used to work out the monthly amount needed.">
          <input type="date" min={today()} {...register('targetDate')} />
        </Field>
        <div className="form-actions">
          <button type="button" className="btn" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn btn-primary" disabled={formState.isSubmitting}>Create goal</button>
        </div>
      </form>
    </Modal>
  )
}

function ContributionModal({ goal, onClose }: { goal: SavingsGoal; onClose: () => void }) {
  const toast = useToast()
  const contribute = useMoneyMutation((amount: number) => goalsApi.contribute(goal.goalId, amount))
  const { register, handleSubmit, formState } = useForm<ContributionForm>({ resolver: zodResolver(contributionSchema) })

  const submit = handleSubmit(async ({ amount }) => {
    await contribute.mutateAsync(amount)
    toast.show(amount >= goal.remainingAmount ? `Goal "${goal.goalName}" reached!` : 'Contribution added.')
    onClose()
  })

  return (
    <Modal title={`Add money to ${goal.goalName}`} onClose={onClose}>
      <form className="form" onSubmit={(e) => void submit(e).catch(() => undefined)} noValidate>
        <ErrorAlert error={contribute.error} />
        <Field label="Amount" error={formState.errors.amount?.message} help={`${formatMoney(goal.remainingAmount)} left to reach the target.`}>
          <input type="number" step="0.01" min="0" autoFocus {...register('amount', { valueAsNumber: true })} />
        </Field>
        <div className="form-actions">
          <button type="button" className="btn" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn btn-primary" disabled={formState.isSubmitting}>Add</button>
        </div>
      </form>
    </Modal>
  )
}

function CancelGoalModal({ goal, onClose }: { goal: SavingsGoal; onClose: () => void }) {
  const toast = useToast()
  const cancel = useMoneyMutation(() => goalsApi.cancel(goal.goalId))
  return (
    <ConfirmModal
      title="Cancel goal"
      confirmLabel="Cancel goal"
      danger
      pending={cancel.isPending}
      error={cancel.error}
      onClose={onClose}
      onConfirm={() =>
        cancel.mutate(undefined, {
          onSuccess: () => {
            toast.show('Goal cancelled.')
            onClose()
          },
        })
      }
    >
      Cancel <strong>{goal.goalName}</strong>? It stays in the list as cancelled and cannot receive money any more.
    </ConfirmModal>
  )
}
