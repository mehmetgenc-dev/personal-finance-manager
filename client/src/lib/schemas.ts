import { z } from 'zod'
import { CURRENCIES } from '../api/types'
import { today } from './dates'

// Client-side checks mirror the API's rules so most mistakes are caught before a request.
// The API stays the source of truth: its errors are shown as well.

const required = (label: string) => `${label} is required.`

/** Positive amount with at most two decimals. Inputs use valueAsNumber, so empty = NaN. */
export const money = (label: string) =>
  z
    .number({ error: required(label) })
    .positive(`${label} must be greater than zero.`)
    .refine((v) => /^\d+(\.\d{1,2})?$/.test(String(v)), `${label} can have at most two decimals.`)

const nonNegative = (label: string) =>
  z.number({ error: required(label) }).min(0, `${label} cannot be negative.`)

const id = (label: string) => z.number({ error: `Choose ${label}.` }).int().positive(`Choose ${label}.`)

const pastOrToday = (label: string) =>
  z
    .string()
    .min(1, required(label))
    .refine((v) => v <= today(), `${label} cannot be in the future.`)

const optionalText = (max: number) => z.string().trim().max(max, `At most ${max} characters.`).optional()

/** Converts "" from an empty optional number input to undefined. */
export const optionalNumber = (v: unknown) => (v === '' || v === null || v === undefined ? undefined : Number(v))

// ---------- Auth ----------

export const loginSchema = z.object({
  email: z.string().trim().min(1, required('E-mail')),
  password: z.string().min(1, required('Password')),
})

export const passwordRule = z
  .string()
  .min(8, 'Password must be at least 8 characters.')
  .max(128, 'Password must be at most 128 characters.')
  .refine((v) => /\p{L}/u.test(v) && /\d/.test(v), 'Password must contain at least one letter and one digit.')

export const registerSchema = z
  .object({
    fullName: z.string().trim().min(1, required('Full name')).max(100, 'At most 100 characters.'),
    email: z.string().trim().pipe(z.email('Enter a valid e-mail address.')),
    password: passwordRule,
    confirmPassword: z.string(),
  })
  .refine((v) => v.password === v.confirmPassword, { path: ['confirmPassword'], message: 'Passwords do not match.' })

// ---------- Accounts ----------

export const accountSchema = z
  .object({
    accountName: z.string().trim().min(1, required('Account name')).max(100, 'At most 100 characters.'),
    accountType: z.enum(['Cash', 'Bank', 'CreditCard', 'Savings']),
    currencyCode: z.enum(CURRENCIES),
    openingBalance: nonNegative('Opening balance'),
    creditLimit: z.number().positive('Credit limit must be greater than zero.').optional(),
    openingDate: z.string().optional(),
  })
  .superRefine((v, ctx) => {
    if (v.accountType === 'CreditCard' && v.creditLimit === undefined) {
      ctx.addIssue({ code: 'custom', path: ['creditLimit'], message: 'Credit cards need a credit limit.' })
    }
    if (v.openingDate && v.openingDate > today()) {
      ctx.addIssue({ code: 'custom', path: ['openingDate'], message: 'Opening date cannot be in the future.' })
    }
  })

// ---------- Transactions ----------

export const transactionSchema = z.object({
  transactionType: z.enum(['Income', 'Expense']),
  accountId: id('an account'),
  categoryId: z.number().int().positive().optional(),
  amount: money('Amount'),
  transactionDate: pastOrToday('Date'),
  description: optionalText(250),
})

export const transferSchema = z
  .object({
    fromAccountId: id('the source account'),
    toAccountId: id('the target account'),
    amount: money('Amount'),
    transactionDate: pastOrToday('Date'),
    description: optionalText(250),
  })
  .refine((v) => v.fromAccountId !== v.toAccountId, {
    path: ['toAccountId'],
    message: 'Source and target accounts must be different.',
  })

// ---------- Planning ----------

export const budgetSchema = z.object({
  categoryId: id('a category'),
  periodMonth: z.string().regex(/^\d{4}-\d{2}$/, required('Month')),
  limitAmount: money('Limit'),
})

export const goalSchema = z
  .object({
    goalName: z.string().trim().min(1, required('Goal name')).max(100, 'At most 100 characters.'),
    targetAmount: money('Target amount'),
    initialAmount: nonNegative('Initial amount'),
    targetDate: z.string().optional(),
  })
  .superRefine((v, ctx) => {
    if (v.initialAmount >= v.targetAmount) {
      ctx.addIssue({ code: 'custom', path: ['initialAmount'], message: 'Initial amount must be less than the target.' })
    }
    if (v.targetDate && v.targetDate <= today()) {
      ctx.addIssue({ code: 'custom', path: ['targetDate'], message: 'Target date must be in the future.' })
    }
  })

export const contributionSchema = z.object({ amount: money('Amount') })

// ---------- Calculators ----------

const rate = (label: string, max: number) =>
  z.number({ error: required(label) }).min(0, `${label} cannot be negative.`).max(max, `${label} can be at most ${max}%.`)

const wholeNumber = (label: string, min: number, max: number) =>
  z.number({ error: required(label) }).int(`${label} must be a whole number.`).min(min, `${label} must be at least ${min}.`).max(max, `${label} can be at most ${max}.`)

export const timeDepositSchema = z.object({
  principal: money('Principal').refine((v) => v <= 1e12, 'Principal is too large.'),
  annualInterestRate: rate('Annual interest rate', 500),
  termDays: wholeNumber('Term', 1, 3650),
  withholdingTaxRate: rate('Withholding tax', 100),
  dayCountBasis: z.union([z.literal(365), z.literal(360)]),
  termCount: wholeNumber('Number of terms', 1, 120),
  currencyCode: z.enum(CURRENCIES),
})

export const savingsPlanSchema = z.object({
  initialAmount: nonNegative('Initial amount'),
  monthlyContribution: nonNegative('Monthly contribution'),
  months: wholeNumber('Duration', 1, 600),
  annualInterestRate: rate('Annual interest rate', 500),
  withholdingTaxRate: rate('Withholding tax', 100),
  targetAmount: z.number().positive('Target must be greater than zero.').optional(),
  currencyCode: z.enum(CURRENCIES),
})

export type LoginForm = z.infer<typeof loginSchema>
export type RegisterForm = z.infer<typeof registerSchema>
export type AccountForm = z.infer<typeof accountSchema>
export type TransactionForm = z.infer<typeof transactionSchema>
export type TransferForm = z.infer<typeof transferSchema>
export type BudgetForm = z.infer<typeof budgetSchema>
export type GoalForm = z.infer<typeof goalSchema>
export type ContributionForm = z.infer<typeof contributionSchema>
export type TimeDepositForm = z.infer<typeof timeDepositSchema>
export type SavingsPlanForm = z.infer<typeof savingsPlanSchema>
