-- ============================================================
-- install.sql
-- Creates the whole schema, compiles all packages and loads demo data.
--
-- Run inside the container (the database folder is mounted at /database):
--   docker exec -it pfm-oracle sqlplus FINANCE_APP/<password>@FREEPDB1 @/database/install.sql
--
-- To start over, run 99_drop_all.sql first.
-- ============================================================

SET ECHO OFF
SET FEEDBACK ON
SET SERVEROUTPUT ON SIZE UNLIMITED
SET DEFINE OFF
WHENEVER SQLERROR EXIT SQL.SQLCODE ROLLBACK

PROMPT ===== [1/4] Tables =====
@@01_tables.sql

PROMPT ===== [2/4] Audit triggers =====
@@02_audit.sql

PROMPT ===== [3/4] PL/SQL packages =====
@@03_pkg_errors.sql
@@04_pkg_category.sql
@@05_pkg_account.sql
@@06_pkg_transaction.sql
@@07_pkg_budget.sql
@@08_pkg_savings_goal.sql
@@09_pkg_report.sql
@@10_pkg_user.sql

-- "Created with compilation errors" is only a warning in SQL*Plus,
-- so stop explicitly if anything is invalid.
DECLARE
    v_errors PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_errors FROM user_errors WHERE attribute = 'ERROR';

    IF v_errors > 0 THEN
        FOR r IN (SELECT name, type, line, position, text
                    FROM user_errors
                   WHERE attribute = 'ERROR'
                   ORDER BY name, type, sequence)
        LOOP
            DBMS_OUTPUT.PUT_LINE(r.type || ' ' || r.name || ' [' || r.line || ':'
                                 || r.position || '] ' || r.text);
        END LOOP;
        RAISE_APPLICATION_ERROR(-20999, 'Compilation errors found. See output above.');
    END IF;

    DBMS_OUTPUT.PUT_LINE('All objects compiled successfully.');
END;
/

PROMPT ===== [4/4] Seed data =====
@@11_seed.sql

PROMPT
PROMPT ===== Installation completed =====
SELECT object_type, COUNT(*) AS object_count
  FROM user_objects
 GROUP BY object_type
 ORDER BY object_type;

EXIT
