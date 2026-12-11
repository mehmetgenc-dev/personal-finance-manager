-- ------------------------------------------------------------
-- 00_smoke_test.sql
-- Verifies the connection and that PL/SQL runs in the app schema.
-- Run as the application user (FINANCE_APP) on FREEPDB1.
-- ------------------------------------------------------------
SET SERVEROUTPUT ON

SELECT USER                                 AS connected_as,
       SYS_CONTEXT('USERENV', 'CON_NAME')   AS container,
       (SELECT banner_full FROM v$version WHERE ROWNUM = 1) AS db_version
  FROM dual;

BEGIN
    DBMS_OUTPUT.PUT_LINE('PL/SQL is working. Server time: '
                         || TO_CHAR(SYSTIMESTAMP, 'YYYY-MM-DD HH24:MI:SS'));
END;
/

EXIT
