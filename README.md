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
| Back end | C#, .NET Framework 4.8, ASP.NET Web API 2, ODP.NET Managed |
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
See [database/README.md](database/README.md) for the ER diagram, packages and error codes.

| Setting | Value |
|---|---|
| Host | `localhost` |
| Port | `1521` |
| Service name | `FREEPDB1` |
| User | `FINANCE_APP` |

### 3. Run the API
Build the solution in Visual Studio (or with MSBuild), then start the self-hosted API:
```powershell
$env:PFM_DB_CONNECTION = "User Id=FINANCE_APP;Password=<APP_USER_PASSWORD>;Data Source=localhost:1521/FREEPDB1"
.\src\PersonalFinance.Api\bin\Debug\net48\PersonalFinance.Api.exe
```
- Swagger UI: http://localhost:5000/swagger/ui/index
- Every error has the same shape: `{ "error": { "code": "INSUFFICIENT_FUNDS", "message": "...", "traceId": "..." } }`
- Until JWT is added, requests act as the demo user; the `X-User-Id` header selects another user (development only).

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
- [ ] JWT authentication
- [ ] React + TypeScript client
- [ ] CI pipeline & screenshots

## 📄 License

This project is licensed under the [MIT License](LICENSE).
