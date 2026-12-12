-- ============================================================
-- 05_pkg_account.sql
-- Account lifecycle: open, update, close, query.
-- ============================================================

CREATE OR REPLACE PACKAGE pkg_account AS

    -- Locks the account row (SELECT ... FOR UPDATE) after checking ownership
    -- and that it is active. Used by other packages before changing a balance.
    FUNCTION lock_account (
        p_user_id    IN NUMBER,
        p_account_id IN NUMBER
    ) RETURN accounts%ROWTYPE;

    -- Raises c_insufficient_funds if p_amount cannot be withdrawn.
    -- Credit cards may go negative down to -credit_limit.
    PROCEDURE check_available_balance (
        p_account IN accounts%ROWTYPE,
        p_amount  IN NUMBER
    );

    PROCEDURE create_account (
        p_user_id          IN  NUMBER,
        p_account_name     IN  VARCHAR2,
        p_account_type     IN  VARCHAR2,
        p_currency_code    IN  VARCHAR2 DEFAULT 'TRY',
        p_opening_balance  IN  NUMBER   DEFAULT 0,
        p_credit_limit     IN  NUMBER   DEFAULT NULL,
        p_opening_date     IN  DATE     DEFAULT NULL,
        o_account_id       OUT NUMBER
    );

    PROCEDURE update_account (
        p_user_id       IN NUMBER,
        p_account_id    IN NUMBER,
        p_account_name  IN VARCHAR2,
        p_credit_limit  IN NUMBER DEFAULT NULL
    );

    -- An account can only be closed when its balance is exactly zero.
    PROCEDURE close_account (
        p_user_id    IN NUMBER,
        p_account_id IN NUMBER
    );

    FUNCTION get_accounts (
        p_user_id          IN NUMBER,
        p_include_inactive IN CHAR DEFAULT 'N'
    ) RETURN SYS_REFCURSOR;

    FUNCTION get_account (
        p_user_id    IN NUMBER,
        p_account_id IN NUMBER
    ) RETURN SYS_REFCURSOR;

END pkg_account;
/

CREATE OR REPLACE PACKAGE BODY pkg_account AS

    FUNCTION lock_account (
        p_user_id    IN NUMBER,
        p_account_id IN NUMBER
    ) RETURN accounts%ROWTYPE IS
        v_account accounts%ROWTYPE;
    BEGIN
        SELECT *
          INTO v_account
          FROM accounts
         WHERE account_id = p_account_id
           AND user_id    = p_user_id
           FOR UPDATE;

        IF v_account.is_active = 'N' THEN
            pkg_errors.raise_error(pkg_errors.c_account_inactive,
                'Account ' || p_account_id || ' is closed.');
        END IF;

        RETURN v_account;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            pkg_errors.raise_error(pkg_errors.c_account_not_found,
                'Account ' || p_account_id || ' was not found.');
    END lock_account;

    PROCEDURE check_available_balance (
        p_account IN accounts%ROWTYPE,
        p_amount  IN NUMBER
    ) IS
        v_floor NUMBER := CASE WHEN p_account.account_type = 'CREDIT_CARD'
                               THEN -p_account.credit_limit
                               ELSE 0 END;
    BEGIN
        IF p_account.balance - p_amount < v_floor THEN
            pkg_errors.raise_error(pkg_errors.c_insufficient_funds,
                'Insufficient funds in account ' || p_account.account_id
                || '. Available: ' || TO_CHAR(p_account.balance - v_floor, 'FM999G999G999G990D00')
                || ' ' || p_account.currency_code || '.');
        END IF;
    END check_available_balance;

    PROCEDURE create_account (
        p_user_id          IN  NUMBER,
        p_account_name     IN  VARCHAR2,
        p_account_type     IN  VARCHAR2,
        p_currency_code    IN  VARCHAR2 DEFAULT 'TRY',
        p_opening_balance  IN  NUMBER   DEFAULT 0,
        p_credit_limit     IN  NUMBER   DEFAULT NULL,
        p_opening_date     IN  DATE     DEFAULT NULL,
        o_account_id       OUT NUMBER
    ) IS
        v_name    accounts.account_name%TYPE := TRIM(p_account_name);
        v_opening NUMBER := NVL(p_opening_balance, 0);
    BEGIN
        SAVEPOINT sp_create_account;

        IF v_name IS NULL THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'Account name is required.');
        END IF;

        IF p_account_type IS NULL
           OR p_account_type NOT IN ('CASH', 'BANK', 'CREDIT_CARD', 'SAVINGS') THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Account type must be CASH, BANK, CREDIT_CARD or SAVINGS.');
        END IF;

        IF NVL(UPPER(p_currency_code), 'TRY') NOT IN ('TRY', 'USD', 'EUR', 'GBP') THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Currency must be TRY, USD, EUR or GBP.');
        END IF;

        IF p_account_type = 'CREDIT_CARD' AND NVL(p_credit_limit, 0) <= 0 THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Credit cards require a positive credit limit.');
        END IF;

        IF v_opening < 0 OR v_opening <> ROUND(v_opening, 2) THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_amount,
                'Opening balance must be zero or a positive amount with max. 2 decimals.');
        END IF;

        IF p_account_type = 'CREDIT_CARD' AND v_opening > 0 THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Credit cards start with a zero balance. Post existing spending as expenses.');
        END IF;

        INSERT INTO accounts (user_id, account_name, account_type, currency_code, credit_limit)
        VALUES (p_user_id,
                v_name,
                p_account_type,
                NVL(UPPER(p_currency_code), 'TRY'),
                CASE WHEN p_account_type = 'CREDIT_CARD' THEN p_credit_limit END)
        RETURNING account_id INTO o_account_id;

        IF v_opening > 0 THEN
            INSERT INTO transactions (account_id, txn_type, amount, txn_date, description)
            VALUES (o_account_id, 'OPENING', v_opening,
                    TRUNC(NVL(p_opening_date, SYSDATE)), 'Opening balance');

            UPDATE accounts
               SET balance = v_opening
             WHERE account_id = o_account_id;
        END IF;
    EXCEPTION
        WHEN DUP_VAL_ON_INDEX THEN
            ROLLBACK TO sp_create_account;
            pkg_errors.raise_error(pkg_errors.c_duplicate_name,
                'An account named "' || v_name || '" already exists.');
        WHEN OTHERS THEN
            ROLLBACK TO sp_create_account;
            RAISE;
    END create_account;

    PROCEDURE update_account (
        p_user_id       IN NUMBER,
        p_account_id    IN NUMBER,
        p_account_name  IN VARCHAR2,
        p_credit_limit  IN NUMBER DEFAULT NULL
    ) IS
        v_account accounts%ROWTYPE;
        v_name    accounts.account_name%TYPE := TRIM(p_account_name);
        v_limit   accounts.credit_limit%TYPE;
    BEGIN
        IF v_name IS NULL THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'Account name is required.');
        END IF;

        v_account := lock_account(p_user_id, p_account_id);

        IF v_account.account_type = 'CREDIT_CARD' THEN
            v_limit := NVL(p_credit_limit, v_account.credit_limit);

            IF v_limit <= 0 THEN
                pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                    'Credit limit must be positive.');
            END IF;

            IF v_account.balance < -v_limit THEN
                pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                    'New credit limit is lower than the current debt of '
                    || TO_CHAR(-v_account.balance, 'FM999G999G999G990D00') || '.');
            END IF;
        END IF;

        UPDATE accounts
           SET account_name = v_name,
               credit_limit = v_limit,
               updated_at   = SYSTIMESTAMP
         WHERE account_id = p_account_id;
    EXCEPTION
        WHEN DUP_VAL_ON_INDEX THEN
            pkg_errors.raise_error(pkg_errors.c_duplicate_name,
                'An account named "' || v_name || '" already exists.');
    END update_account;

    PROCEDURE close_account (
        p_user_id    IN NUMBER,
        p_account_id IN NUMBER
    ) IS
        v_account accounts%ROWTYPE;
    BEGIN
        v_account := lock_account(p_user_id, p_account_id);

        IF v_account.balance <> 0 THEN
            pkg_errors.raise_error(pkg_errors.c_balance_not_zero,
                'Account balance must be zero before closing. Current balance: '
                || TO_CHAR(v_account.balance, 'FM999G999G999G990D00') || '.');
        END IF;

        UPDATE accounts
           SET is_active  = 'N',
               updated_at = SYSTIMESTAMP
         WHERE account_id = p_account_id;
    END close_account;

    FUNCTION get_accounts (
        p_user_id          IN NUMBER,
        p_include_inactive IN CHAR DEFAULT 'N'
    ) RETURN SYS_REFCURSOR IS
        v_rc SYS_REFCURSOR;
    BEGIN
        OPEN v_rc FOR
            SELECT account_id,
                   account_name,
                   account_type,
                   currency_code,
                   balance,
                   credit_limit,
                   balance + NVL(credit_limit, 0) AS available_balance,
                   is_active,
                   created_at
              FROM accounts
             WHERE user_id = p_user_id
               AND (p_include_inactive = 'Y' OR is_active = 'Y')
             ORDER BY is_active DESC, account_type, account_name;
        RETURN v_rc;
    END get_accounts;

    FUNCTION get_account (
        p_user_id    IN NUMBER,
        p_account_id IN NUMBER
    ) RETURN SYS_REFCURSOR IS
        v_rc SYS_REFCURSOR;
    BEGIN
        OPEN v_rc FOR
            SELECT account_id,
                   account_name,
                   account_type,
                   currency_code,
                   balance,
                   credit_limit,
                   balance + NVL(credit_limit, 0) AS available_balance,
                   is_active,
                   created_at
              FROM accounts
             WHERE user_id    = p_user_id
               AND account_id = p_account_id;
        RETURN v_rc;
    END get_account;

END pkg_account;
/
