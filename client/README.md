# Personal Finance Manager – web client

React + TypeScript single-page app for the [Personal Finance Manager](../README.md) REST API.

| | |
|---|---|
| Build | Vite, TypeScript (strict) |
| Routing | React Router (each page is its own lazy-loaded chunk) |
| Server state | TanStack Query + axios |
| Forms | react-hook-form + zod (same rules as the API, checked before sending) |
| Charts | Recharts |
| Tests | Vitest, Testing Library, jsdom |
| Lint | oxlint |

## Pages

| Page | What it does |
|---|---|
| **Login** | Log in or create an account; the demo login can be filled in with one click |
| **Dashboard** | Net worth, assets / debt, this month's income, expense and savings rate per currency; monthly income vs expense chart (with a table view); spending by category; budgets, recent transactions and goals |
| **Accounts** | Open, rename and close accounts (cash, bank, credit card with limit, savings) |
| **Transactions** | Search and filter (account, type, category, dates, status) with paging; all filters live in the URL so a view can be bookmarked; add income / expense, transfer between accounts, reverse a transaction |
| **Budgets** | Monthly limits per expense category with usage and status; adding an expense that crosses 80 % or 100 % of a budget shows the warning the database returns |
| **Savings goals** | Goals with progress and the monthly amount needed to reach the target date; add money, cancel |
| **Calculator** | Time deposit return after withholding tax (multi-term roll-over), savings plan with a balance chart |

## Run it

Requires **Node.js 22.22+** and the API running (see the [root README](../README.md#3-run-the-api)).

```powershell
cd client
npm ci
npm run dev
```

Open http://localhost:5173 and log in with **`demo@example.com` / `Demo123!`**.

The dev server forwards `/api` to `http://localhost:5000`. If the API runs elsewhere, copy `.env.example`
to `.env` and change `VITE_API_PROXY_TARGET`.

## Scripts

| Command | |
|---|---|
| `npm run dev` | Dev server with hot reload |
| `npm run typecheck` | TypeScript, no output |
| `npm run lint` | oxlint |
| `npm test` | Unit and component tests (`npm run test:watch` to keep watching) |
| `npm run build` | Type check, then production build into `dist/` |
| `npm run preview` | Serve the production build locally |

## How it is put together

```
src/
├─ api/          axios client, typed endpoints, ApiError (the API's { error: { code, message, traceId } })
├─ auth/         session in localStorage, AuthProvider, RequireAuth route guard
├─ lib/          zod schemas, TanStack Query hooks, formatting, URL <-> filter mapping
├─ components/   layout, modal, form field, toasts, status badge, progress bar, pagination
├─ charts/       Recharts charts and their pure data helpers
├─ pages/        one file per route
└─ test/         test setup and the app-level tests
```

- **Authentication** – the JWT from `/api/auth/login` is kept with its expiry. Every request carries it;
  when the API answers `401 INVALID_TOKEN` / `TOKEN_EXPIRED` (or the token expires) the user is sent back
  to the login page with a message and the query cache is cleared, so no data of one user is shown to the next.
- **Errors** – every failed request becomes an `ApiError`; forms show the API message (for example
  *Insufficient funds*) together with the trace id that is also in the API log.
- **Money changes** – after a transaction, transfer, reversal, budget or goal change, the cached accounts,
  transactions, budgets, goals and reports are refreshed together, so balances never disagree between pages.
- **Accessibility** – labelled inputs with linked error messages, native `<dialog>` modals, status shown
  with icon + text (never colour alone), a table alternative for the monthly chart, light and dark themes.
- **Tests** – the app-level tests render the real routes, auth, queries and forms and replace only the API
  module, so they cover login and redirect, logout, validation, filtering through the URL and the budget
  warning without a server.
