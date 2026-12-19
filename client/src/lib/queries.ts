import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  accountsApi,
  budgetsApi,
  categoriesApi,
  goalsApi,
  reportsApi,
  transactionsApi,
} from '../api/endpoints'
import type { CategoryType, TransactionFilter } from '../api/types'

/** Query keys in one place so mutations know exactly what to refresh. */
export const keys = {
  accounts: (includeInactive: boolean) => ['accounts', { includeInactive }] as const,
  categories: (type?: CategoryType) => ['categories', type ?? 'all'] as const,
  transactions: (filter: TransactionFilter) => ['transactions', filter] as const,
  budgets: (month: string) => ['budgets', month] as const,
  goals: ['goals'] as const,
  dashboard: ['reports', 'dashboard'] as const,
  monthly: (year: number, currency: string) => ['reports', 'monthly', year, currency] as const,
  breakdown: (args: object) => ['reports', 'breakdown', args] as const,
}

export const useAccounts = (includeInactive = false) =>
  useQuery({ queryKey: keys.accounts(includeInactive), queryFn: () => accountsApi.list(includeInactive) })

export const useCategories = (type?: CategoryType) =>
  useQuery({ queryKey: keys.categories(type), queryFn: () => categoriesApi.list(type), staleTime: 5 * 60_000 })

export const useTransactions = (filter: TransactionFilter) =>
  useQuery({
    queryKey: keys.transactions(filter),
    queryFn: () => transactionsApi.search(filter),
    // Keep the current page on screen while the next one loads
    placeholderData: keepPreviousData,
  })

export const useBudgets = (month: string) =>
  useQuery({ queryKey: keys.budgets(month), queryFn: () => budgetsApi.status(month) })

export const useGoals = () => useQuery({ queryKey: keys.goals, queryFn: goalsApi.list })

export const useDashboard = () => useQuery({ queryKey: keys.dashboard, queryFn: reportsApi.dashboard })

export const useMonthlySummary = (year: number, currency: string) =>
  useQuery({ queryKey: keys.monthly(year, currency), queryFn: () => reportsApi.monthlySummary(year, currency) })

export const useCategoryBreakdown = (args: { from: string; to: string; type: CategoryType; currency: string }) =>
  useQuery({ queryKey: keys.breakdown(args), queryFn: () => reportsApi.categoryBreakdown(args) })

/**
 * Money moved: balances, lists, budgets and reports may all have changed.
 * Refreshing these groups is cheap and keeps every screen consistent.
 */
const MONEY_KEYS = [['accounts'], ['transactions'], ['budgets'], ['goals'], ['reports']] as const

export function useMoneyMutation<TArgs, TResult>(fn: (args: TArgs) => Promise<TResult>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: async () => {
      await Promise.all(MONEY_KEYS.map((queryKey) => queryClient.invalidateQueries({ queryKey })))
    },
  })
}
