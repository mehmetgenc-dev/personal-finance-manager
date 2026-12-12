-- ============================================================
-- 07_pkg_budget.sql
-- Monthly spending limits per expense category.
-- Note: budget usage sums expenses across all of the user's accounts
-- and assumes a single currency (multi-currency conversion is a
-- future enhancement).
-- ============================================================

CREATE OR REPLACE PACKAGE pkg_budget AS

    c_warning_ratio CONSTANT NUMBER := 0.8;   -- 80% used -> WARNING

    -- Creates the budget, or updates the limit if one already exists
    -- for the same category and month.
    PROCEDURE set_budget (
        p_user_id       IN  NUMBER,
        p_category_id   IN  NUMBER,
        p_period_month  IN  DATE,
        p_limit_amount  IN  NUMBER,
        o_budget_id     OUT NUMBER
    );

    PROCEDURE delete_budget (
        p_user_id   IN NUMBER,
        p_budget_id IN NUMBER
    );

    -- Limit vs. actual spending for the month (status: OK / WARNING / EXCEEDED)
    FUNCTION get_budget_status (
        p_user_id      IN NUMBER,
        p_period_month IN DATE DEFAULT SYSDATE
    ) RETURN SYS_REFCURSOR;

END pkg_budget;
/

CREATE OR REPLACE PACKAGE BODY pkg_budget AS

    PROCEDURE set_budget (
        p_user_id       IN  NUMBER,
        p_category_id   IN  NUMBER,
        p_period_month  IN  DATE,
        p_limit_amount  IN  NUMBER,
        o_budget_id     OUT NUMBER
    ) IS
        v_period DATE := TRUNC(p_period_month, 'MM');
    BEGIN
        IF v_period IS NULL THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'Budget month is required.');
        END IF;

        IF p_limit_amount IS NULL OR p_limit_amount <= 0
           OR p_limit_amount <> ROUND(p_limit_amount, 2) THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_amount,
                'Budget limit must be a positive amount with max. 2 decimals.');
        END IF;

        pkg_category.validate_category(p_user_id, p_category_id, 'EXPENSE');

        MERGE INTO budgets b
        USING (SELECT p_user_id     AS user_id,
                      p_category_id AS category_id,
                      v_period      AS period_month
                 FROM dual) s
           ON (    b.user_id      = s.user_id
               AND b.category_id  = s.category_id
               AND b.period_month = s.period_month)
         WHEN MATCHED THEN
            UPDATE SET b.limit_amount = p_limit_amount
         WHEN NOT MATCHED THEN
            INSERT (user_id, category_id, period_month, limit_amount)
            VALUES (s.user_id, s.category_id, s.period_month, p_limit_amount);

        SELECT budget_id
          INTO o_budget_id
          FROM budgets
         WHERE user_id      = p_user_id
           AND category_id  = p_category_id
           AND period_month = v_period;
    END set_budget;

    PROCEDURE delete_budget (
        p_user_id   IN NUMBER,
        p_budget_id IN NUMBER
    ) IS
    BEGIN
        DELETE FROM budgets
         WHERE budget_id = p_budget_id
           AND user_id   = p_user_id;

        IF SQL%ROWCOUNT = 0 THEN
            pkg_errors.raise_error(pkg_errors.c_budget_not_found,
                'Budget ' || p_budget_id || ' was not found.');
        END IF;
    END delete_budget;

    FUNCTION get_budget_status (
        p_user_id      IN NUMBER,
        p_period_month IN DATE DEFAULT SYSDATE
    ) RETURN SYS_REFCURSOR IS
        v_rc     SYS_REFCURSOR;
        v_period DATE := TRUNC(NVL(p_period_month, SYSDATE), 'MM');
    BEGIN
        OPEN v_rc FOR
            SELECT b.budget_id,
                   b.category_id,
                   c.category_name,
                   b.period_month,
                   b.limit_amount,
                   NVL(s.spent, 0)                                   AS spent_amount,
                   b.limit_amount - NVL(s.spent, 0)                  AS remaining_amount,
                   ROUND(NVL(s.spent, 0) / b.limit_amount * 100, 1)  AS usage_pct,
                   CASE
                       WHEN NVL(s.spent, 0) > b.limit_amount                    THEN 'EXCEEDED'
                       WHEN NVL(s.spent, 0) >= b.limit_amount * c_warning_ratio THEN 'WARNING'
                       ELSE 'OK'
                   END                                               AS budget_status
              FROM budgets b
              JOIN categories c ON c.category_id = b.category_id
              LEFT JOIN (SELECT t.category_id,
                                SUM(t.amount) AS spent
                           FROM transactions t
                           JOIN accounts a ON a.account_id = t.account_id
                          WHERE a.user_id   = p_user_id
                            AND t.txn_type  = 'EXPENSE'
                            AND t.status    = 'POSTED'
                            AND t.txn_date >= v_period
                            AND t.txn_date <  ADD_MONTHS(v_period, 1)
                          GROUP BY t.category_id) s
                ON s.category_id = b.category_id
             WHERE b.user_id      = p_user_id
               AND b.period_month = v_period
             ORDER BY usage_pct DESC;
        RETURN v_rc;
    END get_budget_status;

END pkg_budget;
/
