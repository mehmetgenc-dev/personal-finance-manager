-- ============================================================
-- 99_drop_all.sql
-- Drops every object created by install.sql (ALL DATA IS LOST).
--   docker exec -it pfm-oracle sqlplus FINANCE_APP/<password>@FREEPDB1 @/database/99_drop_all.sql
-- ============================================================

SET SERVEROUTPUT ON

DECLARE
    PROCEDURE drop_object (p_sql IN VARCHAR2) IS
    BEGIN
        EXECUTE IMMEDIATE p_sql;
        DBMS_OUTPUT.PUT_LINE('OK   ' || p_sql);
    EXCEPTION
        WHEN OTHERS THEN
            -- ORA-00942 table does not exist, ORA-04043 object does not exist,
            -- ORA-02289 sequence does not exist
            IF SQLCODE IN (-942, -4043, -2289) THEN
                DBMS_OUTPUT.PUT_LINE('SKIP ' || p_sql);
            ELSE
                RAISE;
            END IF;
    END drop_object;
BEGIN
    FOR p IN (SELECT column_value AS name
                FROM TABLE(sys.odcivarchar2list(
                     'PKG_USER', 'PKG_REPORT', 'PKG_SAVINGS_GOAL', 'PKG_BUDGET', 'PKG_TRANSACTION',
                     'PKG_ACCOUNT', 'PKG_CATEGORY', 'PKG_ERRORS')))
    LOOP
        drop_object('DROP PACKAGE ' || p.name);
    END LOOP;

    FOR t IN (SELECT column_value AS name
                FROM TABLE(sys.odcivarchar2list(
                     'AUDIT_LOG', 'SAVINGS_GOALS', 'BUDGETS', 'TRANSACTIONS',
                     'CATEGORIES', 'ACCOUNTS', 'USERS')))
    LOOP
        drop_object('DROP TABLE ' || t.name || ' CASCADE CONSTRAINTS PURGE');
    END LOOP;

    drop_object('DROP SEQUENCE SEQ_TRANSFER_REF');
END;
/

EXIT
