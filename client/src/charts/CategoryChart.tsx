import { Bar, BarChart, LabelList, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { CategoryBreakdownItem } from '../api/types'
import { foldCategories, type CategoryRow } from './foldCategories'
import { formatMoney, formatPercent } from '../lib/format'
import { ChartTooltipBox } from './ChartTooltip'

/** Ranked horizontal bars: one series, so one colour and no legend; values are labelled. */
export function CategoryChart({ items, currency }: { items: CategoryBreakdownItem[]; currency: string }) {
  const rows = foldCategories(items)
  const height = Math.max(120, rows.length * 38)

  return (
    <div style={{ width: '100%', height }} role="img" aria-label="Spending by category">
      <ResponsiveContainer width="100%" height="100%">
        <BarChart data={rows} layout="vertical" margin={{ top: 0, right: 96, left: 0, bottom: 0 }} barCategoryGap={8}>
          <XAxis type="number" hide />
          <YAxis
            type="category"
            dataKey="name"
            width={120}
            tickLine={false}
            axisLine={false}
            tick={{ fill: 'var(--text)', fontSize: 13 }}
          />
          <Tooltip
            cursor={{ fill: 'var(--surface-2)' }}
            content={({ active, payload }) => {
              const row = payload?.[0]?.payload as CategoryRow | undefined
              if (!active || !row) return null
              return (
                <ChartTooltipBox
                  title={row.name}
                  rows={[
                    { label: 'Total', value: formatMoney(row.total, currency) },
                    { label: 'Share', value: formatPercent(row.share) },
                    { label: 'Transactions', value: String(row.count) },
                  ]}
                />
              )
            }}
          />
          <Bar dataKey="total" fill="var(--series-1)" radius={[0, 4, 4, 0]} maxBarSize={22}>
            <LabelList
              dataKey="total"
              position="right"
              formatter={(value: unknown) => formatMoney(Number(value), currency)}
              style={{ fill: 'var(--text-2)', fontSize: 12 }}
            />
          </Bar>
        </BarChart>
      </ResponsiveContainer>
    </div>
  )
}
