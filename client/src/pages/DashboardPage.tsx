import { useState } from 'react'
import { Link } from 'react-router'
import type { DashboardSummary } from '../api/types'
import { CategoryChart } from '../charts/CategoryChart'
import { MonthlyChart } from '../charts/MonthlyChart'
import { EmptyState, ErrorAlert, Loading, QueryView } from '../components/Feedback'
import { PageHeader } from '../components/PageHeader'
import { ProgressBar, StatusBadge } from '../components/Status'
import { currentMonth, currentYear, monthStart, today } from '../lib/dates'
import { formatDate, formatMoney, formatPercent } from '../lib/format'
import { useBudgets, useCategoryBreakdown, useDashboard, useGoals, useMonthlySummary, useTransactions } from '../lib/queries'

export function DashboardPage() {
  const dashboard = useDashboard()
  const [selected, setSelected] = useState<string | null>(null)

  const summaries = dashboard.data ?? []
  const currency = selected ?? summaries[0]?.currencyCode ?? 'TRY'
  const summary = summaries.find((s) => s.currencyCode === currency)

  return (
    <>
      <PageHeader
        title="Dashboard"
        description="Where your money is and how this month is going."
        actions={
          summaries.length > 1 && (
            <div className="segmented" role="group" aria-label="Currency">
              {summaries.map((s) => (
                <button key={s.currencyCode} type="button" aria-pressed={s.currencyCode === currency} onClick={() => setSelected(s.currencyCode)}>
                  {s.currencyCode}
                </button>
              ))}
            </div>
          )
        }
      />

      <div className="stack">
        {dashboard.isPending ? (
          <Loading />
        ) : dashboard.error ? (
          <ErrorAlert error={dashboard.error} />
        ) : summary ? (
          <StatTiles summary={summary} />
        ) : (
          <div className="card">
            <EmptyState>
              No accounts yet. <Link to="/accounts">Open your first account</Link> to get started.
            </EmptyState>
          </div>
        )}

        <div className="card">
          <div className="card-header">
            <div>
              <h2>Income and expense, {currentYear()}</h2>
              <p className="muted small">Monthly totals in {currency}, transfers excluded</p>
            </div>
          </div>
          <MonthlySection currency={currency} />
        </div>

        <div className="grid grid-2">
          <div className="card">
            <div className="card-header">
              <div>
                <h2>Spending by category</h2>
                <p className="muted small">This month in {currency}</p>
              </div>
              <Link to="/transactions?type=Expense" className="small">All expenses</Link>
            </div>
            <BreakdownSection currency={currency} />
          </div>

          <div className="card">
            <div className="card-header">
              <h2>Budgets this month</h2>
              <Link to="/budgets" className="small">Manage</Link>
            </div>
            <BudgetsSection />
          </div>
        </div>

        <div className="grid grid-2">
          <div className="card">
            <div className="card-header">
              <h2>Recent transactions</h2>
              <Link to="/transactions" className="small">View all</Link>
            </div>
            <RecentTransactions />
          </div>

          <div className="card">
            <div className="card-header">
              <h2>Savings goals</h2>
              <Link to="/goals" className="small">Manage</Link>
            </div>
            <GoalsSection />
          </div>
        </div>
      </div>
    </>
  )
}

function StatTiles({ summary }: { summary: DashboardSummary }) {
  const c = summary.currencyCode
  const net = summary.monthIncome - summary.monthExpense
  const savingsRate = summary.monthIncome > 0 ? (net / summary.monthIncome) * 100 : null

  return (
    <div className="grid grid-4">
      <div className="card stat">
        <div className="label">Net worth</div>
        <div className="value">{formatMoney(summary.netWorth, c)}</div>
        <div className="hint">{summary.accountCount} active account{summary.accountCount === 1 ? '' : 's'}</div>
      </div>
      <div className="card stat">
        <div className="label">Assets / debt</div>
        <div className="value">{formatMoney(summary.totalAssets, c)}</div>
        <div className="hint">Debt {formatMoney(summary.totalDebt, c)}</div>
      </div>
      <div className="card stat">
        <div className="label">Income this month</div>
        <div className="value">{formatMoney(summary.monthIncome, c)}</div>
        <div className="hint">Expense {formatMoney(summary.monthExpense, c)}</div>
      </div>
      <div className="card stat">
        <div className="label">Saved this month</div>
        <div className={`value ${net < 0 ? 'negative' : ''}`}>{formatMoney(net, c)}</div>
        <div className="hint">{savingsRate === null ? 'No income yet' : `${formatPercent(savingsRate)} of income`}</div>
      </div>
    </div>
  )
}

function MonthlySection({ currency }: { currency: string }) {
  const query = useMonthlySummary(currentYear(), currency)
  return (
    <QueryView query={query} loading={<div className="chart skeleton" />}>
      {(data) => {
        // Hide the empty months after today so the year does not look like a collapse
        const thisMonth = currentMonth()
        const months = data.filter((m) => m.monthStart.slice(0, 7) <= thisMonth)
        return months.some((m) => m.income > 0 || m.expense > 0) ? (
          <MonthlyChart data={months} currency={currency} />
        ) : (
          <EmptyState>No income or expense recorded this year.</EmptyState>
        )
      }}
    </QueryView>
  )
}

function BreakdownSection({ currency }: { currency: string }) {
  const query = useCategoryBreakdown({ from: monthStart(), to: today(), type: 'Expense', currency })
  return (
    <QueryView query={query} loading={<div className="chart skeleton" />}>
      {(items) => (items.length > 0 ? <CategoryChart items={items} currency={currency} /> : <EmptyState>No expenses this month.</EmptyState>)}
    </QueryView>
  )
}

function BudgetsSection() {
  const query = useBudgets(monthStart())
  return (
    <QueryView query={query}>
      {(budgets) =>
        budgets.length === 0 ? (
          <EmptyState>
            No budgets for this month. <Link to="/budgets">Set one</Link>
          </EmptyState>
        ) : (
          <div className="stack" style={{ gap: 14 }}>
            {[...budgets]
              .sort((a, b) => b.usagePercent - a.usagePercent)
              .slice(0, 5)
              .map((b) => (
                <div key={b.budgetId} className="stack" style={{ gap: 6 }}>
                  <div className="card-header" style={{ marginBottom: 0 }}>
                    <strong>{b.categoryName}</strong>
                    <StatusBadge status={b.status} />
                  </div>
                  <ProgressBar value={b.usagePercent} status={b.status} label={`${b.categoryName} budget used`} />
                  <span className="muted small">
                    {formatMoney(b.spentAmount)} of {formatMoney(b.limitAmount)} ({formatPercent(b.usagePercent)})
                  </span>
                </div>
              ))}
          </div>
        )
      }
    </QueryView>
  )
}

function RecentTransactions() {
  const query = useTransactions({ page: 1, pageSize: 6 })
  return (
    <QueryView query={query}>
      {(page) =>
        page.items.length === 0 ? (
          <EmptyState>No transactions yet.</EmptyState>
        ) : (
          <div className="table-wrap">
            <table>
              <tbody>
                {page.items.map((t) => (
                  <tr key={t.transactionId}>
                    <td>
                      <div>{t.description || t.categoryName || t.transactionType}</div>
                      <div className="muted small">
                        {formatDate(t.transactionDate)} · {t.accountName}
                      </div>
                    </td>
                    <td className={`num ${t.signedAmount < 0 ? 'negative' : 'positive'}`}>
                      {formatMoney(t.signedAmount, t.currencyCode)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      }
    </QueryView>
  )
}

function GoalsSection() {
  const query = useGoals()
  return (
    <QueryView query={query}>
      {(goals) => {
        const active = goals.filter((g) => g.status === 'Active')
        return active.length === 0 ? (
          <EmptyState>
            No active goals. <Link to="/goals">Create one</Link>
          </EmptyState>
        ) : (
          <div className="stack" style={{ gap: 14 }}>
            {active.slice(0, 4).map((g) => (
              <div key={g.goalId} className="stack" style={{ gap: 6 }}>
                <div className="card-header" style={{ marginBottom: 0 }}>
                  <strong>{g.goalName}</strong>
                  <span className="muted small">{formatPercent(g.progressPercent, 0)}</span>
                </div>
                <ProgressBar value={g.progressPercent} label={`${g.goalName} progress`} />
                <span className="muted small">
                  {formatMoney(g.currentAmount)} of {formatMoney(g.targetAmount)}
                  {g.monthlyNeeded !== null && ` · ${formatMoney(g.monthlyNeeded)} per month needed`}
                </span>
              </div>
            ))}
          </div>
        )
      }}
    </QueryView>
  )
}
