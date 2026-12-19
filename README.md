# 💰 Personal Finance Manager

[![CI](https://github.com/mehmetgenc-dev/personal-finance-manager/actions/workflows/ci.yml/badge.svg)](https://github.com/mehmetgenc-dev/personal-finance-manager/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)
![Oracle](https://img.shields.io/badge/Oracle-PL%2FSQL-F80000?logo=oracle&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-strict-3178C6?logo=typescript&logoColor=white)

A full stack personal finance application for tracking accounts, income & expenses, budgets and savings goals — including a **time deposit (savings) interest calculator** with withholding tax.

Written from scratch as a portfolio project; every name and number in it is fake demo data.

![Dashboard](docs/screenshots/dashboard.jpg)

## ✨ Features

- **Accounts** – cash, bank, credit card (with limit) and savings accounts in TRY, USD, EUR or GBP
- **Transactions** – income, expenses and transfers between accounts; mistakes are *reversed*, never deleted, so the history stays complete
- **Search** – filter by account, type, category, date range, status and text, with paging; the filters live in the URL
- **Budgets** – monthly limits per category; recording an expense that passes 80 % or 100 % of a budget returns a warning
- **Savings goals** – progress and the monthly amount needed to reach the target date
- **Dashboard** – net worth, monthly income vs expense, spending by category, savings rate
- **Calculator** – time deposit return after withholding tax (stopaj) with roll-over terms, and savings plans
- **Per-user data** – JWT login; every query is limited to the signed-in user's own data

| Transactions | Savings goals | Calculator |
|---|---|---|
| ![Transactions](docs/screenshots/transactions.jpg) | ![Savings goals](docs/screenshots/goals.jpg) | ![Calculator](docs/screenshots/calculator.jpg) |

## 🏗️ Architecture

```
React + TypeScript (Vite)
        │  REST / JSON
        ▼
ASP.NET Web API 2 (.NET Framework 4.8)
  ├─ Presentation  → API controllers
  ├─ BAL           → business rules & validation
  └─ DAL           → ODP.NET Managed Driver
        │
        ▼
Oracle Database  →  PL/SQL packages (business-critical logic, transactions)
```

### Design notes
- **Money rules live in the database.** Balances, transfers, reversals and budget checks run inside PL/SQL
  packages in one database transaction, so no client can leave an account half-updated. Row locks
  (`SELECT … FOR UPDATE`) keep two concurrent transfers from overdrawing the same account.
- **One error vocabulary end to end.** PL/SQL raises numbered application errors (`-20001…`), the DAL maps them
  to typed exceptions, the API turns them into `{ error: { code, message, traceId } }` with the right HTTP status,
  and the client shows the message next to the form field that caused it.
- **Audit trail.** Triggers write every insert, update and delete on accounts and transactions to `audit_log` (old and new values as JSON).
- **Layers you can test alone.** The business layer is tested with mocked repositories, the API with an in-memory
  OWIN server, the DAL against a real Oracle database, and the client with the API module replaced.

## 🛠️ Tech Stack

| Layer | Technologies |
|---|---|
| Database | Oracle Database Free, PL/SQL (packages, ref cursors, triggers) |
| Back end | C#, .NET Framework 4.8, ASP.NET Web API 2 (OWIN), Autofac, JWT, ODP.NET Managed |
| Front end | React 19, TypeScript, Vite, React Router, TanStack Query, axios, react-hook-form + zod, Recharts |
| Tests | NUnit, Moq, Microsoft.Owin.Testing · Vitest, Testing Library |
| DevOps | Docker, GitHub Actions (windows-latest + MSBuild, Oracle Free container, Node) |

## 🚀 Getting Started

### Prerequisites
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Visual Studio 2022 17.13+ or its Build Tools (the solution uses the `.slnx` format)
- Node.js 22.22+ (for the client)

### 1. Start the database
```bash
cp .env.example .env        # then edit the passwords in .env
docker compose up -d
docker compose ps           # wait until the status is "healthy"
```

### 2. Create the schema and demo data
```bash
docker exec -it pfm-oracle sqlplus FINANCE_APP/<APP_USER_PASSWORD>@FREEPDB1 @/database/install.sql
```
This creates all tables and PL/SQL packages and loads a demo user with ~4 months of sample data.
To start over: run `@/database/99_drop_all.sql`, then `install.sql` again.

Demo login: **`demo@example.com` / `Demo123!`** (fake data only).

> Installed the database before login support was added? Run
> `@/database/migrations/001_user_authentication.sql` once instead of reinstalling.
See [database/README.md](database/README.md) for the ER diagram, packages and error codes.

| Setting | Value |
|---|---|
| Host | `localhost` |
| Port | `1521` |
| Service name | `FREEPDB1` |
| User | `FINANCE_APP` |

### 3. Run the API
Build the solution in Visual Studio (or with MSBuild), then start the self-hosted API.
Both secrets come from environment variables and are never committed:
```powershell
$env:PFM_DB_CONNECTION = "User Id=FINANCE_APP;Password=<APP_USER_PASSWORD>;Data Source=localhost:1521/FREEPDB1"
$env:PFM_JWT_SECRET = [Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
.\src\PersonalFinance.Api\bin\Debug\net48\PersonalFinance.Api.exe
```
- Swagger UI: http://localhost:5000/swagger/ui/index (click **Authorize** and enter `Bearer <accessToken>`)
- Every error has the same shape: `{ "error": { "code": "INSUFFICIENT_FUNDS", "message": "...", "traceId": "..." } }`

#### Authentication
```powershell
$login = Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/auth/login `
    -ContentType "application/json" -Body '{"email":"demo@example.com","password":"Demo123!"}'
Invoke-RestMethod -Uri http://localhost:5000/api/accounts -Headers @{ Authorization = "Bearer $($login.accessToken)" }
```
- `POST /api/auth/register`, `POST /api/auth/login` → `{ accessToken, tokenType: "Bearer", expiresIn, expiresAt, user }`
- Every other endpoint needs `Authorization: Bearer <token>`, except health and the calculators.
- Tokens are HMAC-SHA256 signed JWTs (issuer, audience and expiry are checked; 60 minutes by default).
- Passwords are stored as salted PBKDF2-SHA256 hashes. A wrong password and an unknown e-mail get the same `401 INVALID_CREDENTIALS`.
- `401` codes: `UNAUTHORIZED` (no token), `INVALID_TOKEN`, `TOKEN_EXPIRED`.

### 4. Run the web client
```powershell
cd client
npm ci
npm run dev
```
Open http://localhost:5173 and log in with the demo account. The dev server forwards `/api` to the API on port 5000.
See [client/README.md](client/README.md) for the pages, scripts and structure.

### 5. Run the tests
```powershell
dotnet test tests/PersonalFinance.BAL.Tests     # business rules, no database
dotnet test tests/PersonalFinance.Api.Tests     # HTTP pipeline in memory, no database
dotnet test tests/PersonalFinance.DAL.IntegrationTests   # needs PFM_DB_CONNECTION
cd client; npm test                             # client unit and component tests
```

## 🔄 Continuous integration

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs on every push and pull request:

| Job | Runner | What it checks |
|---|---|---|
| Back end | `windows-latest` | MSBuild restore + Release build of the solution, business layer and API tests |
| Database | `ubuntu-latest` | Starts Oracle Database Free in Docker, runs `install.sql`, checks that every object is valid and the demo data is there, then drops everything and installs again |
| Client | `ubuntu-latest` | `npm ci`, type check, lint, tests and production build |

The DAL integration tests target .NET Framework, so they need Windows, while the Oracle container needs Linux.
They run locally against the Docker database (`PFM_DB_CONNECTION`) and are left out of CI; the database job covers the PL/SQL side there.

## 🗺️ Roadmap

- [x] Project setup (repository, license, Docker database)
- [x] Database schema & PL/SQL packages
- [x] Data Access Layer (ODP.NET)
- [x] Business Layer & unit tests (validation, budget alerts, time deposit & savings calculator)
- [x] REST API (Web API 2 on OWIN, Autofac, Swagger, CORS, global error handling)
- [x] JWT authentication (register / login, PBKDF2 password hashes)
- [x] React + TypeScript client (dashboard, accounts, transactions, budgets, goals, calculator)
- [x] CI pipeline & screenshots

## 📄 License

This project is licensed under the [MIT License](LICENSE).
