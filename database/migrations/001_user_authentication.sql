-- ============================================================
-- migrations/001_user_authentication.sql
-- Upgrades a database installed before login support was added:
--   * USERS.PASSWORD_HASH / LAST_LOGIN_AT and lower-case e-mails
--   * new error codes in PKG_ERRORS and the new PKG_USER package
--   * demo user password: Demo123!
-- Fresh installs (install.sql) already contain all of this.
--
--   docker exec -it pfm-oracle sqlplus FINANCE_APP/<password>@FREEPDB1 @/database/migrations/001_user_authentication.sql
-- ============================================================

SET SERVEROUTPUT ON
SET DEFINE OFF
WHENEVER SQLERROR EXIT SQL.SQLCODE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK

DECLARE
    v_count PLS_INTEGER;

    PROCEDURE run (p_sql IN VARCHAR2) IS
    BEGIN
        EXECUTE IMMEDIATE p_sql;
        DBMS_OUTPUT.PUT_LINE('OK   ' || p_sql);
    END run;
BEGIN
    SELECT COUNT(*) INTO v_count
      FROM user_tab_columns
     WHERE table_name = 'USERS' AND column_name = 'PASSWORD_HASH';

    IF v_count > 0 THEN
        DBMS_OUTPUT.PUT_LINE('SKIP columns already exist');
    ELSE
        run('ALTER TABLE users ADD (password_hash VARCHAR2(200), last_login_at TIMESTAMP)');

        run('UPDATE users SET email = LOWER(TRIM(email))');

        run(q'[UPDATE users
                  SET password_hash = 'PBKDF2-SHA256$210000$O/vrB3dNlbcCzacWfdiIMQ==$T8QyKv7MLZyKOyqLEEZ7qxVklcZlm1oBAvM8QjjX2DQ='
                WHERE email = 'demo@example.com']');

        -- Any other existing user gets an unusable hash and cannot log in until a reset
        run(q'[UPDATE users SET password_hash = 'LOCKED' WHERE password_hash IS NULL]');

        run('ALTER TABLE users MODIFY (password_hash NOT NULL)');
        run('ALTER TABLE users ADD CONSTRAINT ck_users_email_lc CHECK (email = LOWER(email))');
        COMMIT;
    END IF;
END;
/

-- Paths assume the database folder is mounted at /database (docker-compose.yml)
@/database/03_pkg_errors.sql
@/database/10_pkg_user.sql

-- Packages that depend on PKG_ERRORS were invalidated; recompile them now
BEGIN
    DBMS_UTILITY.COMPILE_SCHEMA(schema => USER, compile_all => FALSE);
END;
/

DECLARE
    v_invalid PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_invalid FROM user_objects WHERE status <> 'VALID';
    IF v_invalid > 0 THEN
        RAISE_APPLICATION_ERROR(-20999, v_invalid || ' invalid object(s) after migration. Check USER_ERRORS.');
    END IF;
END;
/

PROMPT ===== Migration 001 completed =====
EXIT
