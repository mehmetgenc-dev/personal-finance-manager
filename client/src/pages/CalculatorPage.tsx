import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { calculatorsApi } from '../api/endpoints'
import { CURRENCIES, type SavingsPlanResult, type TimeDepositResult } from '../api/types'
import { SavingsPlanChart } from '../charts/SavingsPlanChart'
import { ErrorAlert } from '../components/Feedback'
import { Field } from '../components/Field'
import { PageHeader } from '../components/PageHeader'
import { formatMoney, formatPercent } from '../lib/format'
import { optionalNumber, savingsPlanSchema, timeDepositSchema, type SavingsPlanForm, type TimeDepositForm } from '../lib/schemas'

type Tab = 'deposit' | 'plan'

export function CalculatorPage() {
  const [tab, setTab] = useState<Tab>('deposit')
  return (
    <>
      <PageHeader
        title="Calculator"
        description="Time deposit returns after withholding tax (stopaj), and regular savings plans."
        actions={
          <div className="segmented" role="group" aria-label="Calculator">
            <button type="button" aria-pressed={tab === 'deposit'} onClick={() => setTab('deposit')}>Time deposit</button>
            <button type="button" aria-pressed={tab === 'plan'} onClick={() => setTab('plan')}>Savings plan</button>
          </div>
        }
      />
      {tab === 'deposit' ? <TimeDepositCalculator /> : <SavingsPlanCalculator />}
    </>
  )
}

function TimeDepositCalculator() {
  const calc = useMutation({ mutationFn: calculatorsApi.timeDeposit })
  const { register, handleSubmit, formState } = useForm<TimeDepositForm>({
    resolver: zodResolver(timeDepositSchema),
    defaultValues: {
      principal: 100000,
      annualInterestRate: 45,
      termDays: 32,
      withholdingTaxRate: 15,
      dayCountBasis: 365,
      termCount: 1,
      currencyCode: 'TRY',
    },
  })
  const e = formState.errors

  return (
    <div className="grid grid-2" style={{ alignItems: 'start' }}>
      <form className="card form" onSubmit={handleSubmit((v) => calc.mutate(v))} noValidate>
        <h2>Deposit</h2>
        <div className="form-row">
          <Field label="Principal" error={e.principal?.message}>
            <input type="number" step="0.01" min="0" {...register('principal', { valueAsNumber: true })} />
          </Field>
          <Field label="Currency" error={e.currencyCode?.message}>
            <select {...register('currencyCode')}>{CURRENCIES.map((c) => <option key={c}>{c}</option>)}</select>
          </Field>
        </div>
        <div className="form-row">
          <Field label="Annual interest rate (%)" error={e.annualInterestRate?.message}>
            <input type="number" step="0.01" min="0" {...register('annualInterestRate', { valueAsNumber: true })} />
          </Field>
          <Field label="Withholding tax (%)" error={e.withholdingTaxRate?.message} help="Stopaj on the gross interest">
            <input type="number" step="0.01" min="0" {...register('withholdingTaxRate', { valueAsNumber: true })} />
          </Field>
        </div>
        <div className="form-row">
          <Field label="Term (days)" error={e.termDays?.message}>
            <input type="number" step="1" min="1" {...register('termDays', { valueAsNumber: true })} />
          </Field>
          <Field label="Number of terms" error={e.termCount?.message} help="Rolled over with the net interest">
            <input type="number" step="1" min="1" {...register('termCount', { valueAsNumber: true })} />
          </Field>
          <Field label="Day count" error={e.dayCountBasis?.message}>
            <select {...register('dayCountBasis', { valueAsNumber: true })}>
              <option value={365}>Actual/365</option>
              <option value={360}>Actual/360</option>
            </select>
          </Field>
        </div>
        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={calc.isPending}>Calculate</button>
        </div>
      </form>

      <div className="stack">
        <ErrorAlert error={calc.error} />
        {calc.data ? <TimeDepositView result={calc.data} /> : <div className="card empty">Enter the deposit details and press Calculate.</div>}
      </div>
    </div>
  )
}

function TimeDepositView({ result }: { result: TimeDepositResult }) {
  const c = result.currencyCode
  return (
    <>
      <div className="grid grid-4">
        <div className="card stat">
          <div className="label">Net interest</div>
          <div className="value positive">{formatMoney(result.totalNetInterest, c)}</div>
          <div className="hint">after {formatMoney(result.totalWithholdingTax, c)} tax</div>
        </div>
        <div className="card stat">
          <div className="label">At maturity</div>
          <div className="value">{formatMoney(result.maturityAmount, c)}</div>
          <div className="hint">{result.totalDays} days</div>
        </div>
      </div>
      <div className="card">
        <table>
          <tbody>
            <tr><td>Gross interest</td><td className="num">{formatMoney(result.totalGrossInterest, c)}</td></tr>
            <tr><td>Withholding tax</td><td className="num negative">−{formatMoney(result.totalWithholdingTax, c)}</td></tr>
            <tr><td><strong>Net interest</strong></td><td className="num"><strong>{formatMoney(result.totalNetInterest, c)}</strong></td></tr>
            <tr><td>Net annual rate</td><td className="num">{formatPercent(result.netAnnualRate, 2)}</td></tr>
            <tr><td>Effective annual net rate (compounded)</td><td className="num">{formatPercent(result.effectiveAnnualNetRate, 2)}</td></tr>
            <tr><td>Total return</td><td className="num">{formatPercent(result.totalReturnPercent, 2)}</td></tr>
          </tbody>
        </table>
      </div>
      {result.terms.length > 1 && (
        <div className="card">
          <h2 style={{ marginBottom: 10 }}>Terms</h2>
          <div className="table-wrap">
            <table>
              <thead>
                <tr><th>#</th><th className="num">Opening</th><th className="num">Gross</th><th className="num">Tax</th><th className="num">Net</th><th className="num">Closing</th></tr>
              </thead>
              <tbody>
                {result.terms.map((t) => (
                  <tr key={t.termNumber}>
                    <td>{t.termNumber}</td>
                    <td className="num">{formatMoney(t.openingBalance, c)}</td>
                    <td className="num">{formatMoney(t.grossInterest, c)}</td>
                    <td className="num">{formatMoney(t.withholdingTax, c)}</td>
                    <td className="num">{formatMoney(t.netInterest, c)}</td>
                    <td className="num">{formatMoney(t.closingBalance, c)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </>
  )
}

function SavingsPlanCalculator() {
  const calc = useMutation({ mutationFn: calculatorsApi.savingsPlan })
  const [target, setTarget] = useState<number | undefined>()
  const { register, handleSubmit, formState } = useForm<SavingsPlanForm>({
    resolver: zodResolver(savingsPlanSchema),
    defaultValues: {
      initialAmount: 10000,
      monthlyContribution: 2500,
      months: 12,
      annualInterestRate: 40,
      withholdingTaxRate: 15,
      currencyCode: 'TRY',
    },
  })
  const e = formState.errors

  return (
    <div className="stack">
      <form
        className="card form"
        noValidate
        onSubmit={handleSubmit((v) => {
          setTarget(v.targetAmount)
          calc.mutate({ ...v, targetAmount: v.targetAmount ?? null })
        })}
      >
        <div className="form-row">
          <Field label="Starting amount" error={e.initialAmount?.message}>
            <input type="number" step="0.01" min="0" {...register('initialAmount', { valueAsNumber: true })} />
          </Field>
          <Field label="Monthly contribution" error={e.monthlyContribution?.message}>
            <input type="number" step="0.01" min="0" {...register('monthlyContribution', { valueAsNumber: true })} />
          </Field>
          <Field label="Duration (months)" error={e.months?.message}>
            <input type="number" step="1" min="1" {...register('months', { valueAsNumber: true })} />
          </Field>
          <Field label="Annual interest rate (%)" error={e.annualInterestRate?.message}>
            <input type="number" step="0.01" min="0" {...register('annualInterestRate', { valueAsNumber: true })} />
          </Field>
          <Field label="Withholding tax (%)" error={e.withholdingTaxRate?.message}>
            <input type="number" step="0.01" min="0" {...register('withholdingTaxRate', { valueAsNumber: true })} />
          </Field>
          <Field label="Target (optional)" error={e.targetAmount?.message}>
            <input type="number" step="0.01" min="0" {...register('targetAmount', { setValueAs: optionalNumber })} />
          </Field>
          <Field label="Currency" error={e.currencyCode?.message}>
            <select {...register('currencyCode')}>{CURRENCIES.map((c) => <option key={c}>{c}</option>)}</select>
          </Field>
        </div>
        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={calc.isPending}>Calculate</button>
        </div>
      </form>

      <ErrorAlert error={calc.error} />
      {calc.data && <SavingsPlanView result={calc.data} target={target} />}
    </div>
  )
}

function SavingsPlanView({ result, target }: { result: SavingsPlanResult; target?: number }) {
  const c = result.currencyCode
  return (
    <>
      <div className="grid grid-4">
        <div className="card stat">
          <div className="label">Final balance</div>
          <div className="value">{formatMoney(result.finalBalance, c)}</div>
          <div className="hint">after {result.months} months</div>
        </div>
        <div className="card stat">
          <div className="label">You put in</div>
          <div className="value">{formatMoney(result.totalContributed, c)}</div>
        </div>
        <div className="card stat">
          <div className="label">Net interest</div>
          <div className="value positive">{formatMoney(result.totalNetInterest, c)}</div>
          <div className="hint">after {formatMoney(result.totalWithholdingTax, c)} tax</div>
        </div>
        {target !== undefined && (
          <div className="card stat">
            <div className="label">Target {formatMoney(target, c)}</div>
            <div className="value">{result.targetReachedInMonth ? `Month ${result.targetReachedInMonth}` : 'Not reached'}</div>
            <div className="hint">{result.targetReachedInMonth ? 'when the target is reached' : 'within this duration'}</div>
          </div>
        )}
      </div>
      <div className="card">
        <SavingsPlanChart result={result} target={target} />
      </div>
    </>
  )
}
