# 🗄️ Database

Oracle schema and PL/SQL packages for Personal Finance Manager.
Business-critical rules (balance checks, atomic transfers, reversals) live in the database, so every client gets the same guarantees.

## Entity Relationship Diagram

```mermaid
erDiagram
    USERS ||--o{ ACCOUNTS : owns
    USERS ||--o{ CATEGORIES : defines
    USERS ||--o{ BUDGETS : sets
    USERS ||--o{ SAVINGS_GOALS : plans
    ACCOUNTS ||--o{ TRANSACTIONS : has
    CATEGORIES |o--o{ TRANSACTIONS : classifies
    CATEGORIES ||--o{ BUDGETS : limits

    USERS {
        number user_id PK
        varchar2 email UK "lower case"
        varchar2 full_name
        varchar2 password_hash "PBKDF2, never the password"
        timestamp last_login_at
    }
    ACCOUNTS {
        number account_id PK
        number user_id FK
        varchar2 account_name
        varchar2 account_type "CASH | BANK | CREDIT_CARD | SAVINGS"
        char currency_code
        number balance
        number credit_limit
        char is_active
    }
    CATEGORIES {
        number category_id PK
        number user_id FK "NULL = system category"
        varchar2 category_name
        varchar2 category_type "INCOME | EXPENSE"
    }
    TRANSACTIONS {
        number transaction_id PK
        number account_id FK
        number category_id FK
        varchar2 txn_type "OPENING | INCOME | EXPENSE | TRANSFER_IN | TRANSFER_OUT"
        number amount
        date txn_date
        number transfer_ref "links both legs of a transfer"
        varchar2 status "POSTED | REVERSED"
    }
    BUDGETS {
        number budget_id PK
        number user_id FK
        number category_id FK
        date period_month
        number limit_amount
    }
    SAVINGS_GOALS {
        number goal_id PK
        number user_id FK
        varchar2 goal_name
        number target_amount
        number current_amount
        date target_date
        varchar2 status
    }
```

`AUDIT_LOG` is filled automatically by triggers on `ACCOUNTS` and `TRANSACTIONS` (old/new values as JSON).

## Design Decisions

| Decision | Why |
|---|---|
| **Immutable transactions** – corrections via `reverse_transaction` | Full history is kept, as in real banking ledgers |
| **Row locking** (`SELECT … FOR UPDATE`) before every balance change | Prevents lost updates under concurrent requests |
| **Fixed lock order** (by `account_id`) for transfers | Prevents deadlocks between opposite transfers |
| **SAVEPOINT + rollback** in each public procedure | A failed call never leaves partial changes |
| **No COMMIT inside packages** | The caller (.NET DAL) owns the transaction boundary |
| **Check constraints** as a second line of defense | Even direct SQL cannot create a negative balance |
| **Central error codes** in `PKG_ERRORS` | The DAL maps codes to typed .NET exceptions |

## Packages

| Package | Responsibility |
|---|---|
| `PKG_ERRORS` | Error code constants and `raise_error` |
| `PKG_CATEGORY` | Category CRUD and validation |
| `PKG_ACCOUNT` | Open / update / close accounts, row locking, available balance check |
| `PKG_TRANSACTION` | Income & expense, transfers, reversals, paged search |
| `PKG_BUDGET` | Monthly budgets (upsert with `MERGE`) and usage status |
| `PKG_SAVINGS_GOAL` | Savings goals, contributions and monthly saving needed |
| `PKG_REPORT` | Dashboard, monthly summary, category breakdown, account statement |
| `PKG_USER` | Registration, login data (password hash), last login, profile |

## Error Codes

| Code | Constant | Meaning |
|---|---|---|
| -20001 | `c_account_not_found` | Account does not exist or belongs to another user |
| -20002 | `c_account_inactive` | Account is closed |
| -20003 | `c_insufficient_funds` | Balance (or credit limit) is not enough |
| -20004 | `c_invalid_amount` | Amount is not positive or has more than 2 decimals |
| -20005 | `c_currency_mismatch` | Transfer between different currencies |
| -20006 | `c_same_account_transfer` | Source and target are the same account |
| -20007 | `c_invalid_category` | Category missing, inactive or wrong type |
| -20008 | `c_duplicate_name` | Name already used |
| -20009 | `c_transaction_not_found` | Transaction does not exist |
| -20010 | `c_already_reversed` | Transaction was already reversed |
| -20011 | `c_balance_not_zero` | Account must have zero balance to close |
| -20012 | `c_invalid_argument` | Other validation errors |
| -20013 | `c_budget_not_found` | Budget does not exist |
| -20014 | `c_goal_not_found` | Savings goal does not exist |
| -20015 | `c_goal_not_active` | Savings goal is completed or cancelled |
| -20016 | `c_email_registered` | E-mail address is already registered |
| -20017 | `c_user_not_found` | User does not exist |

## Scripts

| File | Purpose |
|---|---|
| `install.sql` | Runs everything below in order and checks for compilation errors |
| `01_tables.sql` | Tables, constraints, indexes, sequence |
| `02_audit.sql` | Audit triggers |
| `03`–`10_pkg_*.sql` | PL/SQL packages |
| `11_seed.sql` | System categories + demo user (`demo@example.com` / `Demo123!`) with ~4 months of data |
| `migrations/001_user_authentication.sql` | Upgrades a database installed before login support |
| `99_drop_all.sql` | Drops all objects (reset) |
| `00_smoke_test.sql` | Connection check |

## Try It

```sql
-- Demo user's dashboard
VARIABLE rc REFCURSOR
EXEC :rc := pkg_report.get_dashboard(1);
PRINT rc

-- Transfer 1,000 TRY from the bank account to cash
DECLARE
    v_ref NUMBER;
BEGIN
    pkg_transaction.post_transfer(1, 2, 1, 1000, SYSDATE, 'ATM', v_ref);
    COMMIT;
END;
/

-- Try to overdraw the cash wallet -> ORA-20003
DECLARE
    v_id NUMBER;
BEGIN
    pkg_transaction.post_transaction(1, 1, NULL, 'EXPENSE', 999999, SYSDATE, 'Too much', v_id);
END;
/
```
