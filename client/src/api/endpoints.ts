import { http } from './client'
import type {
  Account,
  AuthResponse,
  BudgetStatusItem,
  Category,
  CategoryBreakdownItem,
  CategoryType,
  CreateAccountRequest,
  CreateSavingsGoalRequest,
  DashboardSummary,
  LoginRequest,
  MonthlySummary,
  PagedResult,
  PostTransactionRequest,
  PostTransactionResult,
  RegisterRequest,
  SavingsGoal,
  SavingsPlanRequest,
  SavingsPlanResult,
  SetBudgetRequest,
  TimeDepositRequest,
  TimeDepositResult,
  Transaction,
  TransactionFilter,
  TransferRequest,
  UserProfile,
} from './types'

/** Drops undefined/empty values so they are not sent as query parameters. */
function params<T extends object>(values: T): Partial<T> {
  return Object.fromEntries(
    Object.entries(values).filter(([, v]) => v !== undefined && v !== null && v !== ''),
  ) as Partial<T>
}

export const authApi = {
  login: (body: LoginRequest) => http.post<AuthResponse>('/api/auth/login', body).then((r) => r.data),
  register: (body: RegisterRequest) => http.post<AuthResponse>('/api/auth/register', body).then((r) => r.data),
  me: () => http.get<UserProfile>('/api/auth/me').then((r) => r.data),
}

export const accountsApi = {
  list: (includeInactive = false) =>
    http.get<Account[]>('/api/accounts', { params: { includeInactive } }).then((r) => r.data),
  create: (body: CreateAccountRequest) => http.post<{ id: number }>('/api/accounts', body).then((r) => r.data),
  update: (id: number, body: { accountName: string; creditLimit?: number | null }) =>
    http.put(`/api/accounts/${id}`, body).then(() => undefined),
  close: (id: number) => http.post(`/api/accounts/${id}/close`).then(() => undefined),
}

export const categoriesApi = {
  list: (type?: CategoryType) =>
    http.get<Category[]>('/api/categories', { params: params({ type }) }).then((r) => r.data),
}

export const transactionsApi = {
  search: (filter: TransactionFilter) =>
    http.get<PagedResult<Transaction>>('/api/transactions', { params: params(filter) }).then((r) => r.data),
  post: (body: PostTransactionRequest) =>
    http.post<PostTransactionResult>('/api/transactions', body).then((r) => r.data),
  transfer: (body: TransferRequest) =>
    http.post<{ transferRef: number }>('/api/transactions/transfers', body).then((r) => r.data),
  reverse: (id: number) => http.post(`/api/transactions/${id}/reverse`).then(() => undefined),
}

export const budgetsApi = {
  status: (month: string) =>
    http.get<BudgetStatusItem[]>('/api/budgets', { params: { month } }).then((r) => r.data),
  set: (body: SetBudgetRequest) => http.put<{ id: number }>('/api/budgets', body).then((r) => r.data),
  remove: (id: number) => http.delete(`/api/budgets/${id}`).then(() => undefined),
}

export const goalsApi = {
  list: () => http.get<SavingsGoal[]>('/api/savings-goals').then((r) => r.data),
  create: (body: CreateSavingsGoalRequest) =>
    http.post<{ id: number }>('/api/savings-goals', body).then((r) => r.data),
  contribute: (id: number, amount: number) =>
    http.post(`/api/savings-goals/${id}/contributions`, { amount }).then(() => undefined),
  cancel: (id: number) => http.post(`/api/savings-goals/${id}/cancel`).then(() => undefined),
}

export const reportsApi = {
  dashboard: () => http.get<DashboardSummary[]>('/api/reports/dashboard').then((r) => r.data),
  monthlySummary: (year: number, currency: string) =>
    http.get<MonthlySummary[]>('/api/reports/monthly-summary', { params: { year, currency } }).then((r) => r.data),
  categoryBreakdown: (args: { from: string; to: string; type: CategoryType; currency: string }) =>
    http.get<CategoryBreakdownItem[]>('/api/reports/category-breakdown', { params: args }).then((r) => r.data),
}

export const calculatorsApi = {
  timeDeposit: (body: TimeDepositRequest) =>
    http.post<TimeDepositResult>('/api/calculators/time-deposit', body).then((r) => r.data),
  savingsPlan: (body: SavingsPlanRequest) =>
    http.post<SavingsPlanResult>('/api/calculators/savings-plan', body).then((r) => r.data),
}
