import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { AuthProvider } from '../auth/AuthContext'
import { saveSession } from '../auth/session'
import { ToastProvider } from '../components/ToastProvider'
import { routes } from '../router'

export const demoUser = {
  userId: 22,
  email: 'demo@example.com',
  fullName: 'Demo User',
  createdAt: '2026-01-01T00:00:00',
  lastLoginAt: null,
}

/** Renders the real app routes in memory, optionally already logged in. */
export function renderApp(path: string, { loggedIn = true } = {}) {
  if (loggedIn) {
    saveSession({ token: 'test-token', expiresAt: new Date(Date.now() + 3600_000).toISOString(), user: demoUser })
  }
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  const router = createMemoryRouter(routes, { initialEntries: [path] })

  const result = render(
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <ToastProvider>
          <RouterProvider router={router} />
        </ToastProvider>
      </AuthProvider>
    </QueryClientProvider>,
  )
  return { ...result, router }
}
