import { CartesianGrid, Line, LineChart, ReferenceLine, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { SavingsPlanResult } from '../api/types'
import { formatCompact, formatMoney } from '../lib/format'
import { ChartTooltipBox, Legend } from './ChartTooltip'
import { planRows } from './planRows'

const BALANCE = 'var(--series-1)'
const CONTRIBUTED = 'var(--series-2)'

/** Balance vs money put in: the gap between the lines is the net interest earned. */
export function SavingsPlanChart({ result, target }: { result: SavingsPlanResult; target?: number }) {
  const rows = planRows(result)
  const currency = result.currencyCode

  return (
    <div className="stack" style={{ gap: 10 }}>
      <Legend items={[{ label: 'Balance', color: BALANCE }, { label: 'Total contributed', color: CONTRIBUTED }]} />
      <div className="chart" role="img" aria-label="Savings plan balance by month">
        <ResponsiveContainer width="100%" height="100%">
          <LineChart data={rows} margin={{ top: 8, right: 12, left: 0, bottom: 16 }}>
            <CartesianGrid vertical={false} stroke="var(--grid)" />
            <XAxis
              dataKey="month"
              tickLine={false}
              axisLine={{ stroke: 'var(--axis)' }}
              tick={{ fill: 'var(--text-2)', fontSize: 12 }}
              label={{ value: 'Month', position: 'insideBottom', offset: -12, fill: 'var(--text-2)', fontSize: 12 }}
            />
            <YAxis tickFormatter={formatCompact} tickLine={false} axisLine={false} width={52} tick={{ fill: 'var(--text-2)', fontSize: 12 }} />
            {target !== undefined && (
              <ReferenceLine
                y={target}
                stroke="var(--text-2)"
                strokeDasharray="4 4"
                label={{ value: `Target ${formatCompact(target)}`, position: 'insideTopLeft', fill: 'var(--text-2)', fontSize: 12 }}
              />
            )}
            <Tooltip
              cursor={{ stroke: 'var(--axis)' }}
              content={({ active, payload }) => {
                const row = payload?.[0]?.payload as (typeof rows)[number] | undefined
                if (!active || !row) return null
                return (
                  <ChartTooltipBox
                    title={`Month ${row.month}`}
                    rows={[
                      { label: 'Balance', value: formatMoney(row.balance, currency), color: BALANCE },
                      { label: 'Contributed', value: formatMoney(row.contributed, currency), color: CONTRIBUTED },
                      { label: 'Net interest this month', value: formatMoney(row.interest, currency) },
                    ]}
                  />
                )
              }}
            />
            <Line type="monotone" dataKey="balance" stroke={BALANCE} strokeWidth={2} dot={false} activeDot={{ r: 4, strokeWidth: 2, stroke: 'var(--surface)' }} />
            <Line type="monotone" dataKey="contributed" stroke={CONTRIBUTED} strokeWidth={2} dot={false} activeDot={{ r: 4, strokeWidth: 2, stroke: 'var(--surface)' }} />
          </LineChart>
        </ResponsiveContainer>
      </div>
    </div>
  )
}
