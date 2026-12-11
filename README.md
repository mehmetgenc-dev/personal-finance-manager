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

### 2. Verify the connection
```bash
# bash / Git Bash
docker exec -i pfm-oracle sqlplus -s FINANCE_APP/<APP_USER_PASSWORD>@FREEPDB1 < database/00_smoke_test.sql
```
```powershell
# PowerShell
Get-Content database/00_smoke_test.sql | docker exec -i pfm-oracle sqlplus -s FINANCE_APP/<APP_USER_PASSWORD>@FREEPDB1
```

| Setting | Value |
|---|---|
| Host | `localhost` |
| Port | `1521` |
| Service name | `FREEPDB1` |
| User | `FINANCE_APP` |

## 🗺️ Roadmap

- [x] Project setup (repository, license, Docker database)
- [ ] Database schema & PL/SQL packages
- [ ] Data Access Layer (ODP.NET)
- [ ] Business Layer & unit tests
- [ ] REST API with Swagger
- [ ] React + TypeScript client
- [ ] CI pipeline & screenshots

## 📄 License

This project is licensed under the [MIT License](LICENSE).
