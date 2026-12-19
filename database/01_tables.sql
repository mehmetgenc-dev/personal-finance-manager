-- ============================================================
-- 01_tables.sql
-- Core schema for Personal Finance Manager
-- Target: Oracle Database 19c+ (developed on Oracle Database Free)
-- ============================================================

-- ------------------------------------------------------------
-- USERS
-- ------------------------------------------------------------
CREATE TABLE users (
    user_id      NUMBER        GENERATED ALWAYS AS IDENTITY,
    email        VARCHAR2(150) NOT NULL,
    full_name      VARCHAR2(100) NOT NULL,
    password_hash  VARCHAR2(200) NOT NULL,
    last_login_at  TIMESTAMP,
    created_at     TIMESTAMP     DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_users          PRIMARY KEY (user_id),
    CONSTRAINT uq_users_email    UNIQUE (email),
    CONSTRAINT ck_users_email_lc CHECK (email = LOWER(email))
);

COMMENT ON TABLE users IS 'Application users';
COMMENT ON COLUMN users.email IS 'Stored in lower case, so the unique constraint is case-insensitive';
COMMENT ON COLUMN users.password_hash IS
    'Salted PBKDF2 hash created by the .NET business layer: PBKDF2-SHA256$<iterations>$<salt>$<hash>. Never the password itself.';

-- ------------------------------------------------------------
-- ACCOUNTS
--   balance > 0 : money the user has
--   balance < 0 : debt (only allowed for CREDIT_CARD, up to credit_limit)
-- ------------------------------------------------------------
CREATE TABLE accounts (
    account_id     NUMBER        GENERATED ALWAYS AS IDENTITY,
    user_id        NUMBER        NOT NULL,
    account_name   VARCHAR2(100) NOT NULL,
    account_type   VARCHAR2(20)  NOT NULL,
    currency_code  CHAR(3)       DEFAULT 'TRY' NOT NULL,
    balance        NUMBER(18,2)  DEFAULT 0 NOT NULL,
    credit_limit   NUMBER(18,2),
    is_active      CHAR(1)       DEFAULT 'Y' NOT NULL,
    created_at     TIMESTAMP     DEFAULT SYSTIMESTAMP NOT NULL,
    updated_at     TIMESTAMP,
    CONSTRAINT pk_accounts          PRIMARY KEY (account_id),
    CONSTRAINT fk_accounts_user     FOREIGN KEY (user_id) REFERENCES users (user_id),
    CONSTRAINT uq_accounts_name     UNIQUE (user_id, account_name),
    CONSTRAINT ck_accounts_type     CHECK (account_type IN ('CASH', 'BANK', 'CREDIT_CARD', 'SAVINGS')),
    CONSTRAINT ck_accounts_currency CHECK (currency_code IN ('TRY', 'USD', 'EUR', 'GBP')),
    CONSTRAINT ck_accounts_active   CHECK (is_active IN ('Y', 'N')),
    CONSTRAINT ck_accounts_limit    CHECK (
        (account_type = 'CREDIT_CARD' AND credit_limit IS NOT NULL AND credit_limit > 0)
        OR (account_type <> 'CREDIT_CARD' AND credit_limit IS NULL)
    ),
    CONSTRAINT ck_accounts_balance  CHECK (
        (account_type <> 'CREDIT_CARD' AND balance >= 0)
        OR (account_type = 'CREDIT_CARD' AND balance >= -credit_limit)
    )
);

CREATE INDEX ix_accounts_user ON accounts (user_id);

COMMENT ON TABLE  accounts         IS 'Money containers: cash, bank accounts, credit cards, savings';
COMMENT ON COLUMN accounts.balance IS 'Current balance. Negative only for credit cards (= outstanding debt)';

-- ------------------------------------------------------------
-- CATEGORIES
--   user_id IS NULL -> system (default) category visible to everyone
-- ------------------------------------------------------------
CREATE TABLE categories (
    category_id    NUMBER        GENERATED ALWAYS AS IDENTITY,
    user_id        NUMBER,
    category_name  VARCHAR2(50)  NOT NULL,
    category_type  VARCHAR2(10)  NOT NULL,
    is_active      CHAR(1)       DEFAULT 'Y' NOT NULL,
    CONSTRAINT pk_categories        PRIMARY KEY (category_id),
    CONSTRAINT fk_categories_user   FOREIGN KEY (user_id) REFERENCES users (user_id),
    CONSTRAINT uq_categories        UNIQUE (user_id, category_name, category_type),
    CONSTRAINT ck_categories_type   CHECK (category_type IN ('INCOME', 'EXPENSE')),
    CONSTRAINT ck_categories_active CHECK (is_active IN ('Y', 'N'))
);

CREATE INDEX ix_categories_user ON categories (user_id);

-- ------------------------------------------------------------
-- TRANSACTIONS
--   amount is always positive; txn_type defines the direction.
--   OPENING = opening balance of an account (excluded from income reports).
--   A transfer creates two rows (TRANSFER_OUT + TRANSFER_IN) sharing transfer_ref.
--   Rows are never deleted: a reversal sets status = 'REVERSED'.
-- ------------------------------------------------------------
CREATE SEQUENCE seq_transfer_ref START WITH 1000 INCREMENT BY 1 NOCACHE;

CREATE TABLE transactions (
    transaction_id  NUMBER        GENERATED ALWAYS AS IDENTITY,
    account_id      NUMBER        NOT NULL,
    category_id     NUMBER,
    txn_type        VARCHAR2(15)  NOT NULL,
    amount          NUMBER(18,2)  NOT NULL,
    txn_date        DATE          NOT NULL,
    description     VARCHAR2(250),
    transfer_ref    NUMBER,
    status          VARCHAR2(10)  DEFAULT 'POSTED' NOT NULL,
    reversed_at     TIMESTAMP,
    created_at      TIMESTAMP     DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_transactions          PRIMARY KEY (transaction_id),
    CONSTRAINT fk_transactions_account  FOREIGN KEY (account_id)  REFERENCES accounts (account_id),
    CONSTRAINT fk_transactions_category FOREIGN KEY (category_id) REFERENCES categories (category_id),
    CONSTRAINT ck_transactions_type     CHECK (txn_type IN ('OPENING', 'INCOME', 'EXPENSE', 'TRANSFER_IN', 'TRANSFER_OUT')),
    CONSTRAINT ck_transactions_amount   CHECK (amount > 0),
    CONSTRAINT ck_transactions_date     CHECK (txn_date = TRUNC(txn_date)),
    CONSTRAINT ck_transactions_status   CHECK (status IN ('POSTED', 'REVERSED')),
    CONSTRAINT ck_transactions_transfer CHECK (
        (txn_type IN ('TRANSFER_IN', 'TRANSFER_OUT') AND transfer_ref IS NOT NULL AND category_id IS NULL)
        OR (txn_type IN ('INCOME', 'EXPENSE') AND transfer_ref IS NULL)
        OR (txn_type = 'OPENING' AND transfer_ref IS NULL AND category_id IS NULL)
    )
);

CREATE INDEX ix_transactions_account_date ON transactions (account_id, txn_date);
CREATE INDEX ix_transactions_category     ON transactions (category_id);
CREATE INDEX ix_transactions_transfer_ref ON transactions (transfer_ref);

COMMENT ON TABLE transactions IS 'Account movements. Immutable: corrections are made by reversal';

-- ------------------------------------------------------------
-- BUDGETS  (monthly spending limit per expense category)
-- ------------------------------------------------------------
CREATE TABLE budgets (
    budget_id     NUMBER        GENERATED ALWAYS AS IDENTITY,
    user_id       NUMBER        NOT NULL,
    category_id   NUMBER        NOT NULL,
    period_month  DATE          NOT NULL,
    limit_amount  NUMBER(18,2)  NOT NULL,
    created_at    TIMESTAMP     DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_budgets          PRIMARY KEY (budget_id),
    CONSTRAINT fk_budgets_user     FOREIGN KEY (user_id)     REFERENCES users (user_id),
    CONSTRAINT fk_budgets_category FOREIGN KEY (category_id) REFERENCES categories (category_id),
    CONSTRAINT uq_budgets          UNIQUE (user_id, category_id, period_month),
    CONSTRAINT ck_budgets_period   CHECK (period_month = TRUNC(period_month, 'MM')),
    CONSTRAINT ck_budgets_limit    CHECK (limit_amount > 0)
);

-- ------------------------------------------------------------
-- SAVINGS_GOALS
-- ------------------------------------------------------------
CREATE TABLE savings_goals (
    goal_id         NUMBER        GENERATED ALWAYS AS IDENTITY,
    user_id         NUMBER        NOT NULL,
    goal_name       VARCHAR2(100) NOT NULL,
    target_amount   NUMBER(18,2)  NOT NULL,
    current_amount  NUMBER(18,2)  DEFAULT 0 NOT NULL,
    target_date     DATE,
    status          VARCHAR2(10)  DEFAULT 'ACTIVE' NOT NULL,
    created_at      TIMESTAMP     DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_savings_goals        PRIMARY KEY (goal_id),
    CONSTRAINT fk_savings_goals_user   FOREIGN KEY (user_id) REFERENCES users (user_id),
    CONSTRAINT ck_savings_goals_target CHECK (target_amount > 0),
    CONSTRAINT ck_savings_goals_curr   CHECK (current_amount >= 0),
    CONSTRAINT ck_savings_goals_status CHECK (status IN ('ACTIVE', 'COMPLETED', 'CANCELLED'))
);

CREATE INDEX ix_savings_goals_user ON savings_goals (user_id);

-- ------------------------------------------------------------
-- AUDIT_LOG  (filled by triggers in 02_audit.sql)
-- ------------------------------------------------------------
CREATE TABLE audit_log (
    audit_id     NUMBER        GENERATED ALWAYS AS IDENTITY,
    table_name   VARCHAR2(30)  NOT NULL,
    record_id    NUMBER        NOT NULL,
    action       CHAR(1)       NOT NULL,
    old_values   CLOB,
    new_values   CLOB,
    changed_by   VARCHAR2(128) DEFAULT USER NOT NULL,
    changed_at   TIMESTAMP     DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_audit_log        PRIMARY KEY (audit_id),
    CONSTRAINT ck_audit_log_action CHECK (action IN ('I', 'U', 'D'))
);

CREATE INDEX ix_audit_log_record ON audit_log (table_name, record_id);
