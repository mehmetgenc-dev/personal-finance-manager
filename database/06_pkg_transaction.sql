-- ============================================================
-- 06_pkg_transaction.sql
-- Posting income/expense, transfers between accounts and reversals.
--
-- Design notes
--   * Every balance change locks the account row first (SELECT ... FOR UPDATE).
--   * Transfers lock both accounts in account_id order to avoid deadlocks.
--   * Each public procedure uses a SAVEPOINT, so a failure leaves no partial work.
--   * COMMIT is the caller's responsibility (the .NET DAL controls the transaction).
--   * Transactions are immutable: corrections are made with reverse_transaction.
-- ============================================================

CREATE OR REPLACE PACKAGE pkg_transaction AS

    -- p_txn_type: 'INCOME' or 'EXPENSE'
    PROCEDURE post_transaction (
        p_user_id         IN  NUMBER,
        p_account_id      IN  NUMBER,
        p_category_id     IN  NUMBER,
        p_txn_type        IN  VARCHAR2,
        p_amount          IN  NUMBER,
        p_txn_date        IN  DATE,
        p_description     IN  VARCHAR2 DEFAULT NULL,
        o_transaction_id  OUT NUMBER
    );

    -- Moves money between two accounts of the same user and currency.
    PROCEDURE post_transfer (
        p_user_id          IN  NUMBER,
        p_from_account_id  IN  NUMBER,
        p_to_account_id    IN  NUMBER,
        p_amount           IN  NUMBER,
        p_txn_date         IN  DATE,
        p_description      IN  VARCHAR2 DEFAULT NULL,
        o_transfer_ref     OUT NUMBER
    );

    -- Reverses a transaction (both legs for a transfer) and restores balances.
    PROCEDURE reverse_transaction (
        p_user_id         IN NUMBER,
        p_transaction_id  IN NUMBER
    );

    FUNCTION get_transaction (
        p_user_id         IN NUMBER,
        p_transaction_id  IN NUMBER
    ) RETURN SYS_REFCURSOR;

    -- Filtered, paged list. Every row carries total_count for the pager.
    FUNCTION get_transactions (
        p_user_id      IN NUMBER,
        p_account_id   IN NUMBER   DEFAULT NULL,
        p_category_id  IN NUMBER   DEFAULT NULL,
        p_txn_type     IN VARCHAR2 DEFAULT NULL,
        p_status       IN VARCHAR2 DEFAULT 'POSTED',
        p_date_from    IN DATE     DEFAULT NULL,
        p_date_to      IN DATE     DEFAULT NULL,
        p_search       IN VARCHAR2 DEFAULT NULL,
        p_page         IN NUMBER   DEFAULT 1,
        p_page_size    IN NUMBER   DEFAULT 20
    ) RETURN SYS_REFCURSOR;

END pkg_transaction;
/

CREATE OR REPLACE PACKAGE BODY pkg_transaction AS

    -- ---------------------------------------------------------
    -- Private helpers
    -- ---------------------------------------------------------

    PROCEDURE validate_amount (p_amount IN NUMBER) IS
    BEGIN
        IF p_amount IS NULL OR p_amount <= 0 OR p_amount <> ROUND(p_amount, 2) THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_amount,
                'Amount must be a positive number with max. 2 decimals.');
        END IF;
    END validate_amount;

    PROCEDURE validate_date (p_txn_date IN DATE) IS
    BEGIN
        IF p_txn_date IS NULL THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'Transaction date is required.');
        END IF;

        IF TRUNC(p_txn_date) > TRUNC(SYSDATE) THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Transaction date cannot be in the future.');
        END IF;
    END validate_date;

    -- Balance effect of a transaction row: +amount for money in, -amount for money out.
    FUNCTION signed_amount (
        p_txn_type IN VARCHAR2,
        p_amount   IN NUMBER
    ) RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN p_txn_type IN ('OPENING', 'INCOME', 'TRANSFER_IN')
                    THEN p_amount
                    ELSE -p_amount END;
    END signed_amount;

    PROCEDURE apply_balance_change (
        p_account_id IN NUMBER,
        p_delta      IN NUMBER
    ) IS
    BEGIN
        UPDATE accounts
           SET balance    = balance + p_delta,
               updated_at = SYSTIMESTAMP
         WHERE account_id = p_account_id;
    END apply_balance_change;

    -- Reverses one row. The caller has already locked the transaction row.
    PROCEDURE reverse_row (
        p_user_id IN NUMBER,
        p_txn     IN transactions%ROWTYPE
    ) IS
        v_account accounts%ROWTYPE;
        v_delta   NUMBER;
    BEGIN
        v_account := pkg_account.lock_account(p_user_id, p_txn.account_id);
        v_delta   := -signed_amount(p_txn.txn_type, p_txn.amount);

        -- Undoing money-in takes money out: the account must still have it.
        IF v_delta < 0 THEN
            pkg_account.check_available_balance(v_account, -v_delta);
        END IF;

        apply_balance_change(p_txn.account_id, v_delta);

        UPDATE transactions
           SET status      = 'REVERSED',
               reversed_at = SYSTIMESTAMP
         WHERE transaction_id = p_txn.transaction_id;
    END reverse_row;

    -- ---------------------------------------------------------
    -- Public API
    -- ---------------------------------------------------------

    PROCEDURE post_transaction (
        p_user_id         IN  NUMBER,
        p_account_id      IN  NUMBER,
        p_category_id     IN  NUMBER,
        p_txn_type        IN  VARCHAR2,
        p_amount          IN  NUMBER,
        p_txn_date        IN  DATE,
        p_description     IN  VARCHAR2 DEFAULT NULL,
        o_transaction_id  OUT NUMBER
    ) IS
        v_account accounts%ROWTYPE;
    BEGIN
        SAVEPOINT sp_post_transaction;

        IF p_txn_type IS NULL OR p_txn_type NOT IN ('INCOME', 'EXPENSE') THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Transaction type must be INCOME or EXPENSE.');
        END IF;

        validate_amount(p_amount);
        validate_date(p_txn_date);

        IF p_category_id IS NOT NULL THEN
            pkg_category.validate_category(p_user_id, p_category_id, p_txn_type);
        END IF;

        v_account := pkg_account.lock_account(p_user_id, p_account_id);

        IF p_txn_type = 'EXPENSE' THEN
            pkg_account.check_available_balance(v_account, p_amount);
        END IF;

        INSERT INTO transactions (account_id, category_id, txn_type, amount, txn_date, description)
        VALUES (p_account_id, p_category_id, p_txn_type, p_amount,
                TRUNC(p_txn_date), SUBSTR(TRIM(p_description), 1, 250))
        RETURNING transaction_id INTO o_transaction_id;

        apply_balance_change(p_account_id, signed_amount(p_txn_type, p_amount));
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK TO sp_post_transaction;
            RAISE;
    END post_transaction;

    PROCEDURE post_transfer (
        p_user_id          IN  NUMBER,
        p_from_account_id  IN  NUMBER,
        p_to_account_id    IN  NUMBER,
        p_amount           IN  NUMBER,
        p_txn_date         IN  DATE,
        p_description      IN  VARCHAR2 DEFAULT NULL,
        o_transfer_ref     OUT NUMBER
    ) IS
        v_from accounts%ROWTYPE;
        v_to   accounts%ROWTYPE;
        v_desc transactions.description%TYPE := SUBSTR(TRIM(p_description), 1, 250);
    BEGIN
        SAVEPOINT sp_post_transfer;

        IF p_from_account_id = p_to_account_id THEN
            pkg_errors.raise_error(pkg_errors.c_same_account_transfer,
                'Source and target accounts must be different.');
        END IF;

        validate_amount(p_amount);
        validate_date(p_txn_date);

        -- Always lock in the same order to prevent deadlocks
        IF p_from_account_id < p_to_account_id THEN
            v_from := pkg_account.lock_account(p_user_id, p_from_account_id);
            v_to   := pkg_account.lock_account(p_user_id, p_to_account_id);
        ELSE
            v_to   := pkg_account.lock_account(p_user_id, p_to_account_id);
            v_from := pkg_account.lock_account(p_user_id, p_from_account_id);
        END IF;

        IF v_from.currency_code <> v_to.currency_code THEN
            pkg_errors.raise_error(pkg_errors.c_currency_mismatch,
                'Transfers between different currencies are not supported ('
                || v_from.currency_code || ' -> ' || v_to.currency_code || ').');
        END IF;

        pkg_account.check_available_balance(v_from, p_amount);

        o_transfer_ref := seq_transfer_ref.NEXTVAL;

        INSERT INTO transactions (account_id, txn_type, amount, txn_date, description, transfer_ref)
        VALUES (p_from_account_id, 'TRANSFER_OUT', p_amount, TRUNC(p_txn_date),
                NVL(v_desc, 'Transfer to ' || v_to.account_name), o_transfer_ref);

        INSERT INTO transactions (account_id, txn_type, amount, txn_date, description, transfer_ref)
        VALUES (p_to_account_id, 'TRANSFER_IN', p_amount, TRUNC(p_txn_date),
                NVL(v_desc, 'Transfer from ' || v_from.account_name), o_transfer_ref);

        apply_balance_change(p_from_account_id, -p_amount);
        apply_balance_change(p_to_account_id,    p_amount);
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK TO sp_post_transfer;
            RAISE;
    END post_transfer;

    PROCEDURE reverse_transaction (
        p_user_id         IN NUMBER,
        p_transaction_id  IN NUMBER
    ) IS
        v_txn transactions%ROWTYPE;
        v_leg transactions%ROWTYPE;
    BEGIN
        SAVEPOINT sp_reverse_transaction;

        BEGIN
            SELECT t.*
              INTO v_txn
              FROM transactions t
             WHERE t.transaction_id = p_transaction_id
               AND EXISTS (SELECT 1
                             FROM accounts a
                            WHERE a.account_id = t.account_id
                              AND a.user_id    = p_user_id)
               FOR UPDATE;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                pkg_errors.raise_error(pkg_errors.c_transaction_not_found,
                    'Transaction ' || p_transaction_id || ' was not found.');
        END;

        IF v_txn.status = 'REVERSED' THEN
            pkg_errors.raise_error(pkg_errors.c_already_reversed,
                'Transaction ' || p_transaction_id || ' is already reversed.');
        END IF;

        IF v_txn.transfer_ref IS NULL THEN
            reverse_row(p_user_id, v_txn);
        ELSE
            -- Reverse both legs; ordered by account_id to keep the lock order
            FOR r IN (SELECT transaction_id
                        FROM transactions
                       WHERE transfer_ref = v_txn.transfer_ref
                       ORDER BY account_id
                         FOR UPDATE)
            LOOP
                SELECT * INTO v_leg FROM transactions WHERE transaction_id = r.transaction_id;
                reverse_row(p_user_id, v_leg);
            END LOOP;
        END IF;
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK TO sp_reverse_transaction;
            RAISE;
    END reverse_transaction;

    FUNCTION get_transaction (
        p_user_id         IN NUMBER,
        p_transaction_id  IN NUMBER
    ) RETURN SYS_REFCURSOR IS
        v_rc SYS_REFCURSOR;
    BEGIN
        OPEN v_rc FOR
            SELECT t.transaction_id,
                   t.account_id,
                   a.account_name,
                   a.currency_code,
                   t.category_id,
                   c.category_name,
                   t.txn_type,
                   t.amount,
                   CASE WHEN t.txn_type IN ('OPENING', 'INCOME', 'TRANSFER_IN')
                        THEN t.amount ELSE -t.amount END AS signed_amount,
                   t.txn_date,
                   t.description,
                   t.transfer_ref,
                   t.status,
                   t.created_at,
                   1 AS total_count
              FROM transactions t
              JOIN accounts a        ON a.account_id  = t.account_id
              LEFT JOIN categories c ON c.category_id = t.category_id
             WHERE a.user_id        = p_user_id
               AND t.transaction_id = p_transaction_id;
        RETURN v_rc;
    END get_transaction;

    FUNCTION get_transactions (
        p_user_id      IN NUMBER,
        p_account_id   IN NUMBER   DEFAULT NULL,
        p_category_id  IN NUMBER   DEFAULT NULL,
        p_txn_type     IN VARCHAR2 DEFAULT NULL,
        p_status       IN VARCHAR2 DEFAULT 'POSTED',
        p_date_from    IN DATE     DEFAULT NULL,
        p_date_to      IN DATE     DEFAULT NULL,
        p_search       IN VARCHAR2 DEFAULT NULL,
        p_page         IN NUMBER   DEFAULT 1,
        p_page_size    IN NUMBER   DEFAULT 20
    ) RETURN SYS_REFCURSOR IS
        v_rc        SYS_REFCURSOR;
        v_page      PLS_INTEGER := GREATEST(NVL(p_page, 1), 1);
        v_page_size PLS_INTEGER := LEAST(GREATEST(NVL(p_page_size, 20), 1), 100);
    BEGIN
        OPEN v_rc FOR
            SELECT t.transaction_id,
                   t.account_id,
                   a.account_name,
                   a.currency_code,
                   t.category_id,
                   c.category_name,
                   t.txn_type,
                   t.amount,
                   CASE WHEN t.txn_type IN ('OPENING', 'INCOME', 'TRANSFER_IN')
                        THEN t.amount ELSE -t.amount END AS signed_amount,
                   t.txn_date,
                   t.description,
                   t.transfer_ref,
                   t.status,
                   t.created_at,
                   COUNT(*) OVER () AS total_count
              FROM transactions t
              JOIN accounts a        ON a.account_id  = t.account_id
              LEFT JOIN categories c ON c.category_id = t.category_id
             WHERE a.user_id = p_user_id
               AND (p_account_id  IS NULL OR t.account_id  = p_account_id)
               AND (p_category_id IS NULL OR t.category_id = p_category_id)
               AND (p_txn_type    IS NULL OR t.txn_type    = p_txn_type)
               AND (p_status      IS NULL OR t.status      = p_status)
               AND (p_date_from   IS NULL OR t.txn_date   >= TRUNC(p_date_from))
               AND (p_date_to     IS NULL OR t.txn_date   <= TRUNC(p_date_to))
               AND (p_search      IS NULL
                    OR UPPER(t.description) LIKE '%' || UPPER(p_search) || '%')
             ORDER BY t.txn_date DESC, t.transaction_id DESC
            OFFSET (v_page - 1) * v_page_size ROWS
             FETCH NEXT v_page_size ROWS ONLY;
        RETURN v_rc;
    END get_transactions;

END pkg_transaction;
/
