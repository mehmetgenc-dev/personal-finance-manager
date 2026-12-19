import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../api/errors'
import type { Account, PagedResult, Transaction } from '../api/types'
import { demoUser, renderApp } from './render'

// The API layer is replaced; everything above it (routing, auth, queries, forms) is real.
const api = vi.hoisted(() => ({
  authApi: { login: vi.fn(), register: vi.fn(), me: vi.fn() },
  accountsApi: { list: vi.fn(), create: vi.fn(), update: vi.fn(), close: vi.fn() },
  categoriesApi: { list: vi.fn() },
  transactionsApi: { search: vi.fn(), post: vi.fn(), transfer: vi.fn(), reverse: vi.fn() },
  budgetsApi: { status: vi.fn(), set: vi.fn(), remove: vi.fn() },
  goalsApi: { list: vi.fn(), create: vi.fn(), contribute: vi.fn(), cancel: vi.fn() },
  reportsApi: { dashboard: vi.fn(), monthlySummary: vi.fn(), categoryBreakdown: vi.fn() },
  calculatorsApi: { timeDeposit: vi.fn(), savingsPlan: vi.fn() },
}))
vi.mock('../api/endpoints', () => api)

const bank: Account = {
  accountId: 3,
  accountName: 'Main Bank',
  accountType: 'Bank',
  currencyCode: 'TRY',
  balance: 5000,
  creditLimit: null,
  availableBalance: 5000,
  isActive: true,
  createdAt: '2026-01-01T00:00:00',
}
const cash: Account = { ...bank, accountId: 4, accountName: 'Wallet', accountType: 'Cash', balance: 300, availableBalance: 300 }

const coffee: Transaction = {
  transactionId: 11,
  accountId: 3,
  accountName: 'Main Bank',
  currencyCode: 'TRY',
  categoryId: 7,
  categoryName: 'Dining Out',
  transactionType: 'Expense',
  amount: 85.5,
  signedAmount: -85.5,
  transactionDate: '2026-06-10T00:00:00',
  description: 'Coffee',
  transferRef: null,
  status: 'Posted',
  createdAt: '2026-06-10T09:00:00',
}

const page = (items: Transaction[]): PagedResult<Transaction> => ({
  items,
  totalCount: items.length,
  page: 1,
  pageSize: 20,
  totalPages: 1,
})

beforeEach(() => {
  api.accountsApi.list.mockResolvedValue([bank, cash])
  api.categoriesApi.list.mockResolvedValue([{ categoryId: 7, categoryName: 'Dining Out', categoryType: 'Expense', isSystem: true }])
  api.transactionsApi.search.mockResolvedValue(page([coffee]))
  api.budgetsApi.status.mockResolvedValue([])
  api.goalsApi.list.mockResolvedValue([])
  api.reportsApi.dashboard.mockResolvedValue([
    { currencyCode: 'TRY', accountCount: 2, totalAssets: 5300, totalDebt: 0, netWorth: 5300, monthIncome: 1000, monthExpense: 400 },
  ])
  api.reportsApi.monthlySummary.mockResolvedValue([])
  api.reportsApi.categoryBreakdown.mockResolvedValue([])
})

describe('authentication', () => {
  it('sends anonymous visitors to the login page', async () => {
    const { router } = renderApp('/transactions', { loggedIn: false })

    expect(await screen.findByRole('button', { name: 'Log in' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/login')
  })

  it('logs in and returns to the page the user wanted', async () => {
    api.authApi.login.mockResolvedValue({
      accessToken: 'jwt',
      tokenType: 'Bearer',
      expiresIn: 3600,
      expiresAt: new Date(Date.now() + 3600_000).toISOString(),
      user: demoUser,
    })
    const { router } = renderApp('/transactions', { loggedIn: false })
    const user = userEvent.setup()

    await user.type(await screen.findByLabelText('E-mail'), 'demo@example.com')
    await user.type(screen.getByLabelText('Password'), 'Demo123!')
    await user.click(screen.getByRole('button', { name: 'Log in' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/transactions'))
    expect(api.authApi.login).toHaveBeenCalledWith({ email: 'demo@example.com', password: 'Demo123!' })
    expect(JSON.parse(localStorage.getItem('pfm.session') ?? '{}').token).toBe('jwt')
  })

  it('shows the API message for wrong credentials', async () => {
    api.authApi.login.mockRejectedValue(new ApiError(401, 'INVALID_CREDENTIALS', 'E-mail or password is incorrect.'))
    renderApp('/login', { loggedIn: false })
    const user = userEvent.setup()

    await user.type(await screen.findByLabelText('E-mail'), 'demo@example.com')
    await user.type(screen.getByLabelText('Password'), 'wrong')
    await user.click(screen.getByRole('button', { name: 'Log in' }))

    expect(await screen.findByText('E-mail or password is incorrect.')).toBeInTheDocument()
  })

  it('validates the form before calling the API', async () => {
    renderApp('/login', { loggedIn: false })
    await userEvent.setup().click(await screen.findByRole('button', { name: 'Log in' }))

    expect(await screen.findByText('E-mail is required.')).toBeInTheDocument()
    expect(api.authApi.login).not.toHaveBeenCalled()
  })

  it('logs out and clears the session', async () => {
    const { router } = renderApp('/')
    await userEvent.setup().click(await screen.findByRole('button', { name: 'Log out' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/login'))
    expect(localStorage.getItem('pfm.session')).toBeNull()
  })
})

describe('dashboard', () => {
  it('shows the summary for the user', async () => {
    renderApp('/')

    expect(await screen.findByText('Net worth')).toBeInTheDocument()
    expect(screen.getAllByText(/5,300\.00/).length).toBeGreaterThan(0)
    expect(await screen.findByText('Coffee')).toBeInTheDocument()
  })
})

describe('transactions', () => {
  it('lists transactions and filters by account through the URL', async () => {
    const { router } = renderApp('/transactions')
    const user = userEvent.setup()

    const table = await screen.findByRole('table')
    expect(within(table).getByText('Coffee')).toBeInTheDocument()

    await user.selectOptions(screen.getByLabelText('Account'), 'Wallet')

    await waitFor(() => expect(router.state.location.search).toBe('?account=4'))
    await waitFor(() => expect(api.transactionsApi.search).toHaveBeenLastCalledWith(expect.objectContaining({ accountId: 4, page: 1 })))
  })

  it('shows the budget warning returned after an expense', async () => {
    api.transactionsApi.post.mockResolvedValue({
      transactionId: 99,
      budgetAlert: {
        budgetId: 1,
        categoryId: 7,
        categoryName: 'Dining Out',
        status: 'Warning',
        limitAmount: 1000,
        spentAmount: 850,
        usagePercent: 85,
        message: 'Dining Out budget is 85% used.',
      },
    })
    renderApp('/transactions')
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: 'Add expense' }))
    const dialog = await screen.findByRole('dialog')
    await user.selectOptions(within(dialog).getByLabelText('Category'), 'Dining Out')
    await user.type(within(dialog).getByLabelText('Amount'), '120.5')
    await user.type(within(dialog).getByLabelText('Description'), 'Dinner')
    await user.click(within(dialog).getByRole('button', { name: 'Save' }))

    expect(await screen.findByText('Dining Out budget is 85% used.')).toBeInTheDocument()
    expect(api.transactionsApi.post.mock.calls[0]?.[0]).toMatchObject({
      accountId: 3,
      categoryId: 7,
      transactionType: 'Expense',
      amount: 120.5,
      description: 'Dinner',
    })
  })

  it('blocks a transfer to the same account before calling the API', async () => {
    renderApp('/transactions')
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: 'Transfer' }))
    const dialog = await screen.findByRole('dialog')
    // "From" defaults to the first account; pick the same one as target
    await user.selectOptions(within(dialog).getByLabelText('To'), String(bank.accountId))
    await user.type(within(dialog).getByLabelText('Amount'), '10')
    await user.click(within(dialog).getByRole('button', { name: 'Transfer' }))

    expect(await within(dialog).findByText('Source and target accounts must be different.')).toBeInTheDocument()
    expect(api.transactionsApi.transfer).not.toHaveBeenCalled()
  })
})
