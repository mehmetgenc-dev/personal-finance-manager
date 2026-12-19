import { createBrowserRouter, type RouteObject } from 'react-router'
import { RequireAuth } from './auth/RequireAuth'
import { Loading } from './components/Feedback'
import { Layout } from './components/Layout'
import { LoginPage } from './pages/LoginPage'
import { NotFoundPage } from './pages/NotFoundPage'

// Every page is its own chunk: the login screen does not download the charts.
export const routes: RouteObject[] = [
  { path: '/login', element: <LoginPage /> },
  {
    element: (
      <RequireAuth>
        <Layout />
      </RequireAuth>
    ),
    hydrateFallbackElement: <Loading />,
    children: [
      { index: true, lazy: () => import('./pages/DashboardPage').then((m) => ({ Component: m.DashboardPage })) },
      { path: 'accounts', lazy: () => import('./pages/AccountsPage').then((m) => ({ Component: m.AccountsPage })) },
      { path: 'transactions', lazy: () => import('./pages/TransactionsPage').then((m) => ({ Component: m.TransactionsPage })) },
      { path: 'budgets', lazy: () => import('./pages/BudgetsPage').then((m) => ({ Component: m.BudgetsPage })) },
      { path: 'goals', lazy: () => import('./pages/GoalsPage').then((m) => ({ Component: m.GoalsPage })) },
      { path: 'calculator', lazy: () => import('./pages/CalculatorPage').then((m) => ({ Component: m.CalculatorPage })) },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]

export const createAppRouter = () => createBrowserRouter(routes)
