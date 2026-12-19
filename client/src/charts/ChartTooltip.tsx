import type { ReactNode } from 'react'

export interface TooltipRow {
  label: string
  value: string
  color?: string
}

/** Tooltip body shared by all charts: title + one row per series (text in text colours). */
export function ChartTooltipBox({ title, rows, footer }: { title: string; rows: TooltipRow[]; footer?: ReactNode }) {
  return (
    <div className="chart-tooltip">
      <strong>{title}</strong>
      {rows.map((row) => (
        <div className="row" key={row.label}>
          <span className="legend-item">
            {row.color && <span className="legend-swatch" style={{ background: row.color }} />}
            {row.label}
          </span>
          <span className="num">{row.value}</span>
        </div>
      ))}
      {footer}
    </div>
  )
}

export function Legend({ items }: { items: { label: string; color: string }[] }) {
  return (
    <div className="legend">
      {items.map((item) => (
        <span className="legend-item" key={item.label}>
          <span className="legend-swatch" style={{ background: item.color }} />
          {item.label}
        </span>
      ))}
    </div>
  )
}
