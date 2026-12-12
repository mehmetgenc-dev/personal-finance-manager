-- ============================================================
-- 08_pkg_savings_goal.sql
-- Savings goals with progress tracking.
-- ============================================================

CREATE OR REPLACE PACKAGE pkg_savings_goal AS

    PROCEDURE create_goal (
        p_user_id         IN  NUMBER,
        p_goal_name       IN  VARCHAR2,
        p_target_amount   IN  NUMBER,
        p_target_date     IN  DATE     DEFAULT NULL,
        p_initial_amount  IN  NUMBER   DEFAULT 0,
        o_goal_id         OUT NUMBER
    );

    -- Adds money to the goal. Status becomes COMPLETED when the target is reached.
    PROCEDURE add_contribution (
        p_user_id  IN NUMBER,
        p_goal_id  IN NUMBER,
        p_amount   IN NUMBER
    );

    PROCEDURE cancel_goal (
        p_user_id  IN NUMBER,
        p_goal_id  IN NUMBER
    );

    -- Progress, remaining amount and the monthly saving needed to hit the date.
    FUNCTION get_goals (
        p_user_id IN NUMBER,
        p_status  IN VARCHAR2 DEFAULT NULL
    ) RETURN SYS_REFCURSOR;

END pkg_savings_goal;
/

CREATE OR REPLACE PACKAGE BODY pkg_savings_goal AS

    PROCEDURE create_goal (
        p_user_id         IN  NUMBER,
        p_goal_name       IN  VARCHAR2,
        p_target_amount   IN  NUMBER,
        p_target_date     IN  DATE     DEFAULT NULL,
        p_initial_amount  IN  NUMBER   DEFAULT 0,
        o_goal_id         OUT NUMBER
    ) IS
        v_name    savings_goals.goal_name%TYPE := TRIM(p_goal_name);
        v_initial NUMBER := NVL(p_initial_amount, 0);
    BEGIN
        IF v_name IS NULL THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'Goal name is required.');
        END IF;

        IF p_target_amount IS NULL OR p_target_amount <= 0 THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_amount, 'Target amount must be positive.');
        END IF;

        IF v_initial < 0 THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_amount, 'Initial amount cannot be negative.');
        END IF;

        IF p_target_date IS NOT NULL AND TRUNC(p_target_date) <= TRUNC(SYSDATE) THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Target date must be in the future.');
        END IF;

        INSERT INTO savings_goals (user_id, goal_name, target_amount, current_amount, target_date, status)
        VALUES (p_user_id, v_name, p_target_amount, v_initial, TRUNC(p_target_date),
                CASE WHEN v_initial >= p_target_amount THEN 'COMPLETED' ELSE 'ACTIVE' END)
        RETURNING goal_id INTO o_goal_id;
    END create_goal;

    PROCEDURE add_contribution (
        p_user_id  IN NUMBER,
        p_goal_id  IN NUMBER,
        p_amount   IN NUMBER
    ) IS
        v_goal savings_goals%ROWTYPE;
    BEGIN
        IF p_amount IS NULL OR p_amount <= 0 OR p_amount <> ROUND(p_amount, 2) THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_amount,
                'Contribution must be a positive amount with max. 2 decimals.');
        END IF;

        BEGIN
            SELECT *
              INTO v_goal
              FROM savings_goals
             WHERE goal_id = p_goal_id
               AND user_id = p_user_id
               FOR UPDATE;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                pkg_errors.raise_error(pkg_errors.c_goal_not_found,
                    'Savings goal ' || p_goal_id || ' was not found.');
        END;

        IF v_goal.status <> 'ACTIVE' THEN
            pkg_errors.raise_error(pkg_errors.c_goal_not_active,
                'Savings goal ' || p_goal_id || ' is ' || v_goal.status || '.');
        END IF;

        UPDATE savings_goals
           SET current_amount = current_amount + p_amount,
               status         = CASE WHEN current_amount + p_amount >= target_amount
                                     THEN 'COMPLETED' ELSE 'ACTIVE' END
         WHERE goal_id = p_goal_id;
    END add_contribution;

    PROCEDURE cancel_goal (
        p_user_id  IN NUMBER,
        p_goal_id  IN NUMBER
    ) IS
    BEGIN
        UPDATE savings_goals
           SET status = 'CANCELLED'
         WHERE goal_id = p_goal_id
           AND user_id = p_user_id
           AND status  = 'ACTIVE';

        IF SQL%ROWCOUNT = 0 THEN
            pkg_errors.raise_error(pkg_errors.c_goal_not_found,
                'Active savings goal ' || p_goal_id || ' was not found.');
        END IF;
    END cancel_goal;

    FUNCTION get_goals (
        p_user_id IN NUMBER,
        p_status  IN VARCHAR2 DEFAULT NULL
    ) RETURN SYS_REFCURSOR IS
        v_rc SYS_REFCURSOR;
    BEGIN
        OPEN v_rc FOR
            SELECT goal_id,
                   goal_name,
                   target_amount,
                   current_amount,
                   GREATEST(target_amount - current_amount, 0)          AS remaining_amount,
                   LEAST(ROUND(current_amount / target_amount * 100, 1), 100) AS progress_pct,
                   target_date,
                   CASE WHEN target_date IS NOT NULL
                        THEN GREATEST(CEIL(MONTHS_BETWEEN(target_date, TRUNC(SYSDATE))), 0)
                   END                                                  AS months_left,
                   CASE WHEN target_date IS NOT NULL AND status = 'ACTIVE'
                        THEN ROUND(GREATEST(target_amount - current_amount, 0)
                                   / GREATEST(CEIL(MONTHS_BETWEEN(target_date, TRUNC(SYSDATE))), 1), 2)
                   END                                                  AS monthly_needed,
                   status,
                   created_at
              FROM savings_goals
             WHERE user_id = p_user_id
               AND (p_status IS NULL OR status = p_status)
             ORDER BY CASE status WHEN 'ACTIVE' THEN 1 WHEN 'COMPLETED' THEN 2 ELSE 3 END,
                      target_date NULLS LAST;
        RETURN v_rc;
    END get_goals;

END pkg_savings_goal;
/
