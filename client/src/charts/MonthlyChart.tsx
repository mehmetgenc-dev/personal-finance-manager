import { useState } from 'react'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { MonthlySummary } from '../api/types'
import { formatCompact, formatMoney, formatPercent, parseApiDate } from '../lib/format'
import { ChartTooltipBox, Legend } from './ChartTooltip'

const INCOME = 'var(--series-1)'
const EXPENSE = 'var(--series-2)'

function shortMonth(row: MonthlySummary) {
  return parseApiDate(row.monthStart).toLocaleDateString('en-GB', { month: 'short' })
}

/**
 * Income vs expense per month: two series, one axis, grouped bars.
 * A table view is offered as well (orange is below 3:1 contrast on white).
 */
export function MonthlyChart({ data, currency }: { data: MonthlySummary[]; currency: string }) {
  const [view, setView] = useState<'chart' | 'table'>('chart')
  const rows = data.map((row) => ({ ...row, label: shortMonth(row) }))

  return (
    <div className="stack" style={{ gap: 10 }}>
      <div className="card-header" style={{ marginBottom: 0 }}>
        <Legend items={[{ label: 'Income', color: INCOME }, { label: 'Expense', color: EXPENSE }]} />
        <div className="segmented" role="group" aria-label="View">
          <button type="button" aria-pressed={view === 'chart'} onClick={() => setView('chart')}>Chart</button>
          <button type="button" aria-pressed={view === 'table'} onClick={() => setView('table')}>Table</button>
        </div>
      </div>

      {view === 'chart' ? (
        <div className="chart" role="img" aria-label={`Monthly income and expense in ${currency}`}>
          <ResponsiveContainer width="100%" height="100%">
            <BarChart data={rows} barGap={2} barCategoryGap="24%" margin={{ top: 8, right: 4, left: 0, bottom: 0 }}>
              <CartesianGrid vertical={false} stroke="var(--grid)" />
              <XAxis dataKey="label" tickLine={false} axisLine={{ stroke: 'var(--axis)' }} tick={{ fill: 'var(--text-2)', fontSize: 12 }} />
              <YAxis tickFormatter={formatCompact} tickLine={false} axisLine={false} width={48} tick={{ fill: 'var(--text-2)', fontSize: 12 }} />
              <Tooltip
                cursor={{ fill: 'var(--surface-2)' }}
                content={({ active, payload }) => {
                  const row = payload?.[0]?.payload as (MonthlySummary & { label: string }) | undefined
                  if (!active || !row) return null
                  return (
                    <ChartTooltipBox
                      title={row.monthLabel}
                      rows={[
                        { label: 'Income', value: formatMoney(row.income, currency), color: INCOME },
                        { label: 'Expense', value: formatMoney(row.expense, currency), color: EXPENSE },
                        { label: 'Net', value: formatMoney(row.net, currency) },
                      ]}
                    />
                  )
                }}
              />
              <Bar dataKey="income" name="Income" fill={INCOME} radius={[4, 4, 0, 0]} maxBarSize={28} />
              <Bar dataKey="expense" name="Expense" fill={EXPENSE} radius={[4, 4, 0, 0]} maxBarSize={28} />
            </BarChart>
          </ResponsiveContainer>
        </div>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Month</th>
                <th className="num">Income</th>
                <th className="num">Expense</th>
                <th className="num">Net</th>
                <th className="num">Savings rate</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.monthStart}>
                  <td>{row.monthLabel}</td>
                  <td className="num">{formatMoney(row.income, currency)}</td>
                  <td className="num">{formatMoney(row.expense, currency)}</td>
                  <td className={`num ${row.net < 0 ? 'negative' : ''}`}>{formatMoney(row.net, currency)}</td>
                  <td className="num">{row.savingsRatePercent === null ? '–' : formatPercent(row.savingsRatePercent)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
