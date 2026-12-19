// Shapes of the Web API's JSON (camelCase, enums as strings, dates as ISO strings).

export type AccountType = 'Cash' | 'Bank' | 'CreditCard' | 'Savings'
export type CategoryType = 'Income' | 'Expense'
export type TransactionType = 'Opening' | 'Income' | 'Expense' | 'TransferIn' | 'TransferOut'
export type TransactionStatus = 'Posted' | 'Reversed'
export type BudgetStatus = 'Ok' | 'Warning' | 'Exceeded'
export type GoalStatus = 'Active' | 'Completed' | 'Cancelled'

/** Date without time, as the API sends it: "2026-12-10T00:00:00". */
export type ApiDate = string

export interface UserProfile {
  userId: number
  email: string
  fullName: string
  createdAt: ApiDate
  lastLoginAt: ApiDate | null
}

export interface AuthResponse {
  accessToken: string
  tokenType: 'Bearer'
  expiresIn: number
  expiresAt: string
  user: UserProfile
}

export interface Account {
  accountId: number
  accountName: string
  accountType: AccountType
  currencyCode: string
  balance: number
  creditLimit: number | null
  availableBalance: number
  isActive: boolean
  createdAt: ApiDate
}

export interface Category {
  categoryId: number
  categoryName: string
  categoryType: CategoryType
  isSystem: boolean
}

export interface Transaction {
  transactionId: number
  accountId: number
  accountName: string
  currencyCode: string
  categoryId: number | null
  categoryName: string | null
  transactionType: TransactionType
  amount: number
  signedAmount: number
  transactionDate: ApiDate
  description: string | null
  transferRef: number | null
  status: TransactionStatus
  createdAt: ApiDate
}

export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export interface BudgetStatusItem {
  budgetId: number
  categoryId: number
  categoryName: string
  periodMonth: ApiDate
  limitAmount: number
  spentAmount: number
  remainingAmount: number
  usagePercent: number
  status: BudgetStatus
}

export interface BudgetAlert {
  budgetId: number
  categoryId: number
  categoryName: string
  status: BudgetStatus
  limitAmount: number
  spentAmount: number
  usagePercent: number
  message: string
}

export interface PostTransactionResult {
  transactionId: number
  budgetAlert: BudgetAlert | null
}

export interface SavingsGoal {
  goalId: number
  goalName: string
  targetAmount: number
  currentAmount: number
  remainingAmount: number
  progressPercent: number
  targetDate: ApiDate | null
  monthsLeft: number | null
  monthlyNeeded: number | null
  status: GoalStatus
  createdAt: ApiDate
}

export interface DashboardSummary {
  currencyCode: string
  accountCount: number
  totalAssets: number
  totalDebt: number
  netWorth: number
  monthIncome: number
  monthExpense: number
}

export interface MonthlySummary {
  monthStart: ApiDate
  monthLabel: string
  income: number
  expense: number
  net: number
  savingsRatePercent: number | null
}

export interface CategoryBreakdownItem {
  categoryId: number | null
  categoryName: string | null
  transactionCount: number
  totalAmount: number
  sharePercent: number
}

export interface DepositTerm {
  termNumber: number
  openingBalance: number
  grossInterest: number
  withholdingTax: number
  netInterest: number
  closingBalance: number
}

export interface TimeDepositResult {
  currencyCode: string
  principal: number
  termDays: number
  termCount: number
  totalDays: number
  totalGrossInterest: number
  totalWithholdingTax: number
  totalNetInterest: number
  maturityAmount: number
  netAnnualRate: number
  effectiveAnnualNetRate: number
  totalReturnPercent: number
  terms: DepositTerm[]
}

export interface SavingsPlanMonth {
  month: number
  openingBalance: number
  contribution: number
  grossInterest: number
  withholdingTax: number
  netInterest: number
  closingBalance: number
}

export interface SavingsPlanResult {
  currencyCode: string
  months: number
  totalContributed: number
  totalGrossInterest: number
  totalWithholdingTax: number
  totalNetInterest: number
  finalBalance: number
  targetReachedInMonth: number | null
  schedule: SavingsPlanMonth[]
}

// ---------- Requests ----------

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest extends LoginRequest {
  fullName: string
}

export interface CreateAccountRequest {
  accountName: string
  accountType: AccountType
  currencyCode: string
  openingBalance: number
  creditLimit?: number | null
  openingDate?: string | null
}

export interface PostTransactionRequest {
  accountId: number
  categoryId?: number | null
  transactionType: 'Income' | 'Expense'
  amount: number
  transactionDate: string
  description?: string | null
}

export interface TransferRequest {
  fromAccountId: number
  toAccountId: number
  amount: number
  transactionDate: string
  description?: string | null
}

export interface TransactionFilter {
  accountId?: number
  categoryId?: number
  transactionType?: TransactionType
  /** The API returns posted transactions unless this is set. */
  status?: TransactionStatus
  dateFrom?: string
  dateTo?: string
  search?: string
  page?: number
  pageSize?: number
}

export interface SetBudgetRequest {
  categoryId: number
  periodMonth: string
  limitAmount: number
}

export interface CreateSavingsGoalRequest {
  goalName: string
  targetAmount: number
  targetDate?: string | null
  initialAmount: number
}

export interface TimeDepositRequest {
  principal: number
  annualInterestRate: number
  termDays: number
  withholdingTaxRate: number
  dayCountBasis: 360 | 365
  termCount: number
  currencyCode: string
}

export interface SavingsPlanRequest {
  initialAmount: number
  monthlyContribution: number
  months: number
  annualInterestRate: number
  withholdingTaxRate: number
  targetAmount?: number | null
  currencyCode: string
}

export const CURRENCIES = ['TRY', 'USD', 'EUR', 'GBP'] as const

export const ACCOUNT_TYPE_LABELS: Record<AccountType, string> = {
  Cash: 'Cash',
  Bank: 'Bank',
  CreditCard: 'Credit card',
  Savings: 'Savings',
}

export const TRANSACTION_TYPE_LABELS: Record<TransactionType, string> = {
  Opening: 'Opening balance',
  Income: 'Income',
  Expense: 'Expense',
  TransferIn: 'Transfer in',
  TransferOut: 'Transfer out',
}
