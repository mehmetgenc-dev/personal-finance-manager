# 💰 Personal Finance Manager

A full stack personal finance application for tracking accounts, income & expenses, budgets and savings goals — including a **time deposit (savings) interest calculator** with withholding tax.

> 🚧 **Work in progress** — see the [roadmap](#-roadmap) below.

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

## 🛠️ Tech Stack

| Layer | Technologies |
|---|---|
| Database | Oracle Database Free, PL/SQL (packages, ref cursors, triggers) |
| Back end | C#, .NET Framework 4.8, ASP.NET Web API 2 (OWIN), Autofac, JWT, ODP.NET Managed |
| Front end | React, TypeScript, Vite |
| DevOps | Docker, GitHub Actions |

## 🚀 Getting Started

### Prerequisites
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Visual Studio 2022 (for the .NET solution)
- Node.js 20+ (for the client)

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

### 4. Run the tests
```powershell
dotnet test tests/PersonalFinance.BAL.Tests     # business rules, no database
dotnet test tests/PersonalFinance.Api.Tests     # HTTP pipeline in memory, no database
dotnet test tests/PersonalFinance.DAL.IntegrationTests   # needs PFM_DB_CONNECTION
```

## 🗺️ Roadmap

- [x] Project setup (repository, license, Docker database)
- [x] Database schema & PL/SQL packages
- [x] Data Access Layer (ODP.NET)
- [x] Business Layer & unit tests (validation, budget alerts, time deposit & savings calculator)
- [x] REST API (Web API 2 on OWIN, Autofac, Swagger, CORS, global error handling)
- [x] JWT authentication (register / login, PBKDF2 password hashes)
- [ ] React + TypeScript client
- [ ] CI pipeline & screenshots

## 📄 License

This project is licensed under the [MIT License](LICENSE).
