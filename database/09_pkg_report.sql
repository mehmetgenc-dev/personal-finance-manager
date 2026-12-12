-- ============================================================
-- 09_pkg_report.sql
-- Read-only reporting queries for the dashboard and reports page.
-- Only POSTED rows are included; transfers and opening balances are
-- not counted as income or expense.
-- ============================================================

CREATE OR REPLACE PACKAGE pkg_report AS

    -- Per currency: assets, debt, net worth, and this month's income/expense.
    FUNCTION get_dashboard (
        p_user_id IN NUMBER
    ) RETURN SYS_REFCURSOR;

    -- 12 rows (one per month) with income, expense, net and savings rate.
    FUNCTION get_monthly_summary (
        p_user_id       IN NUMBER,
        p_year          IN NUMBER   DEFAULT EXTRACT(YEAR FROM SYSDATE),
        p_currency_code IN VARCHAR2 DEFAULT 'TRY'
    ) RETURN SYS_REFCURSOR;

    -- Totals per category with share of the grand total.
    FUNCTION get_category_breakdown (
        p_user_id       IN NUMBER,
        p_date_from     IN DATE,
        p_date_to       IN DATE,
        p_txn_type      IN VARCHAR2 DEFAULT 'EXPENSE',
        p_currency_code IN VARCHAR2 DEFAULT 'TRY'
    ) RETURN SYS_REFCURSOR;

    -- Account statement: opening balance (OUT) and lines with a running balance.
    -- A procedure, so the opening balance is returned even when there are no lines.
    PROCEDURE get_account_statement (
        p_user_id          IN  NUMBER,
        p_account_id       IN  NUMBER,
        p_date_from        IN  DATE,
        p_date_to          IN  DATE,
        o_opening_balance  OUT NUMBER,
        o_lines            OUT SYS_REFCURSOR
    );

END pkg_report;
/

CREATE OR REPLACE PACKAGE BODY pkg_report AS

    FUNCTION get_dashboard (
        p_user_id IN NUMBER
    ) RETURN SYS_REFCURSOR IS
        v_rc          SYS_REFCURSOR;
        v_month_start DATE := TRUNC(SYSDATE, 'MM');
    BEGIN
        OPEN v_rc FOR
            SELECT a.currency_code,
                   COUNT(*)                                             AS account_count,
                   SUM(CASE WHEN a.balance > 0 THEN a.balance ELSE 0 END)  AS total_assets,
                   SUM(CASE WHEN a.balance < 0 THEN -a.balance ELSE 0 END) AS total_debt,
                   SUM(a.balance)                                       AS net_worth,
                   NVL(MAX(m.month_income), 0)                          AS month_income,
                   NVL(MAX(m.month_expense), 0)                         AS month_expense
              FROM accounts a
              LEFT JOIN (SELECT a2.currency_code,
                                SUM(CASE WHEN t.txn_type = 'INCOME'  THEN t.amount END) AS month_income,
                                SUM(CASE WHEN t.txn_type = 'EXPENSE' THEN t.amount END) AS month_expense
                           FROM transactions t
                           JOIN accounts a2 ON a2.account_id = t.account_id
                          WHERE a2.user_id  = p_user_id
                            AND t.status    = 'POSTED'
                            AND t.txn_date >= v_month_start
                          GROUP BY a2.currency_code) m
                ON m.currency_code = a.currency_code
             WHERE a.user_id   = p_user_id
               AND a.is_active = 'Y'
             GROUP BY a.currency_code
             ORDER BY net_worth DESC;
        RETURN v_rc;
    END get_dashboard;

    FUNCTION get_monthly_summary (
        p_user_id       IN NUMBER,
        p_year          IN NUMBER   DEFAULT EXTRACT(YEAR FROM SYSDATE),
        p_currency_code IN VARCHAR2 DEFAULT 'TRY'
    ) RETURN SYS_REFCURSOR IS
        v_rc         SYS_REFCURSOR;
        v_year_start DATE := TO_DATE(TO_CHAR(p_year) || '-01-01', 'YYYY-MM-DD');
    BEGIN
        OPEN v_rc FOR
            WITH months AS (
                SELECT ADD_MONTHS(v_year_start, LEVEL - 1) AS month_start
                  FROM dual
               CONNECT BY LEVEL <= 12
            ),
            totals AS (
                SELECT TRUNC(t.txn_date, 'MM') AS month_start,
                       SUM(CASE WHEN t.txn_type = 'INCOME'  THEN t.amount ELSE 0 END) AS income,
                       SUM(CASE WHEN t.txn_type = 'EXPENSE' THEN t.amount ELSE 0 END) AS expense
                  FROM transactions t
                  JOIN accounts a ON a.account_id = t.account_id
                 WHERE a.user_id       = p_user_id
                   AND a.currency_code = p_currency_code
                   AND t.status        = 'POSTED'
                   AND t.txn_type IN ('INCOME', 'EXPENSE')
                   AND t.txn_date >= v_year_start
                   AND t.txn_date <  ADD_MONTHS(v_year_start, 12)
                 GROUP BY TRUNC(t.txn_date, 'MM')
            )
            SELECT m.month_start,
                   TO_CHAR(m.month_start, 'YYYY-MM')               AS month_label,
                   NVL(t.income, 0)                                AS income,
                   NVL(t.expense, 0)                               AS expense,
                   NVL(t.income, 0) - NVL(t.expense, 0)            AS net,
                   CASE WHEN NVL(t.income, 0) > 0
                        THEN ROUND((t.income - NVL(t.expense, 0)) / t.income * 100, 1)
                   END                                             AS savings_rate_pct
              FROM months m
              LEFT JOIN totals t ON t.month_start = m.month_start
             ORDER BY m.month_start;
        RETURN v_rc;
    END get_monthly_summary;

    FUNCTION get_category_breakdown (
        p_user_id       IN NUMBER,
        p_date_from     IN DATE,
        p_date_to       IN DATE,
        p_txn_type      IN VARCHAR2 DEFAULT 'EXPENSE',
        p_currency_code IN VARCHAR2 DEFAULT 'TRY'
    ) RETURN SYS_REFCURSOR IS
        v_rc SYS_REFCURSOR;
    BEGIN
        IF p_txn_type NOT IN ('INCOME', 'EXPENSE') THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Transaction type must be INCOME or EXPENSE.');
        END IF;

        OPEN v_rc FOR
            SELECT t.category_id,
                   NVL(c.category_name, 'Uncategorized')               AS category_name,
                   COUNT(*)                                            AS txn_count,
                   SUM(t.amount)                                       AS total_amount,
                   ROUND(RATIO_TO_REPORT(SUM(t.amount)) OVER () * 100, 2) AS share_pct
              FROM transactions t
              JOIN accounts a        ON a.account_id  = t.account_id
              LEFT JOIN categories c ON c.category_id = t.category_id
             WHERE a.user_id       = p_user_id
               AND a.currency_code = p_currency_code
               AND t.status        = 'POSTED'
               AND t.txn_type      = p_txn_type
               AND t.txn_date BETWEEN TRUNC(p_date_from) AND TRUNC(p_date_to)
             GROUP BY t.category_id, c.category_name
             ORDER BY total_amount DESC;
        RETURN v_rc;
    END get_category_breakdown;

    PROCEDURE get_account_statement (
        p_user_id          IN  NUMBER,
        p_account_id       IN  NUMBER,
        p_date_from        IN  DATE,
        p_date_to          IN  DATE,
        o_opening_balance  OUT NUMBER,
        o_lines            OUT SYS_REFCURSOR
    ) IS
        v_balance accounts.balance%TYPE;
        v_moves   NUMBER;
    BEGIN
        IF p_date_from IS NULL OR p_date_to IS NULL OR p_date_from > p_date_to THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'A valid date range is required.');
        END IF;

        BEGIN
            SELECT balance
              INTO v_balance
              FROM accounts
             WHERE account_id = p_account_id
               AND user_id    = p_user_id;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                pkg_errors.raise_error(pkg_errors.c_account_not_found,
                    'Account ' || p_account_id || ' was not found.');
        END;

        -- Opening balance = current balance minus everything posted since p_date_from
        SELECT NVL(SUM(CASE WHEN txn_type IN ('OPENING', 'INCOME', 'TRANSFER_IN')
                            THEN amount ELSE -amount END), 0)
          INTO v_moves
          FROM transactions
         WHERE account_id = p_account_id
           AND status     = 'POSTED'
           AND txn_date  >= TRUNC(p_date_from);

        o_opening_balance := v_balance - v_moves;

        OPEN o_lines FOR
            SELECT x.transaction_id,
                   x.txn_date,
                   x.txn_type,
                   x.category_name,
                   x.description,
                   x.signed_amount,
                   o_opening_balance + SUM(x.signed_amount)
                                 OVER (ORDER BY x.txn_date, x.transaction_id
                                       ROWS UNBOUNDED PRECEDING) AS running_balance
              FROM (SELECT t.transaction_id,
                           t.txn_date,
                           t.txn_type,
                           c.category_name,
                           t.description,
                           CASE WHEN t.txn_type IN ('OPENING', 'INCOME', 'TRANSFER_IN')
                                THEN t.amount ELSE -t.amount END AS signed_amount
                      FROM transactions t
                      LEFT JOIN categories c ON c.category_id = t.category_id
                     WHERE t.account_id = p_account_id
                       AND t.status     = 'POSTED'
                       AND t.txn_date BETWEEN TRUNC(p_date_from) AND TRUNC(p_date_to)) x
             ORDER BY x.txn_date, x.transaction_id;
    END get_account_statement;

END pkg_report;
/
