-- ============================================================
-- 03_pkg_errors.sql
-- Central list of application error codes.
-- The .NET DAL maps these codes to typed exceptions.
-- ============================================================

CREATE OR REPLACE PACKAGE pkg_errors AS

    c_account_not_found      CONSTANT PLS_INTEGER := -20001;
    c_account_inactive       CONSTANT PLS_INTEGER := -20002;
    c_insufficient_funds     CONSTANT PLS_INTEGER := -20003;
    c_invalid_amount         CONSTANT PLS_INTEGER := -20004;
    c_currency_mismatch      CONSTANT PLS_INTEGER := -20005;
    c_same_account_transfer  CONSTANT PLS_INTEGER := -20006;
    c_invalid_category       CONSTANT PLS_INTEGER := -20007;
    c_duplicate_name         CONSTANT PLS_INTEGER := -20008;
    c_transaction_not_found  CONSTANT PLS_INTEGER := -20009;
    c_already_reversed       CONSTANT PLS_INTEGER := -20010;
    c_balance_not_zero       CONSTANT PLS_INTEGER := -20011;
    c_invalid_argument       CONSTANT PLS_INTEGER := -20012;
    c_budget_not_found       CONSTANT PLS_INTEGER := -20013;
    c_goal_not_found         CONSTANT PLS_INTEGER := -20014;
    c_goal_not_active        CONSTANT PLS_INTEGER := -20015;
    c_email_registered       CONSTANT PLS_INTEGER := -20016;
    c_user_not_found         CONSTANT PLS_INTEGER := -20017;

    -- Raises an application error and keeps the original error stack.
    PROCEDURE raise_error (
        p_code    IN PLS_INTEGER,
        p_message IN VARCHAR2
    );

END pkg_errors;
/

CREATE OR REPLACE PACKAGE BODY pkg_errors AS

    PROCEDURE raise_error (
        p_code    IN PLS_INTEGER,
        p_message IN VARCHAR2
    ) IS
    BEGIN
        RAISE_APPLICATION_ERROR(p_code, p_message, TRUE);
    END raise_error;

END pkg_errors;
/
