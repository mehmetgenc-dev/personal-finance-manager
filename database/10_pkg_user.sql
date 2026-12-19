-- ============================================================
-- 10_pkg_user.sql
-- Users and login data.
-- Passwords are hashed in the .NET business layer (PBKDF2 with a
-- random salt); the database only stores and returns the hash.
-- ============================================================

CREATE OR REPLACE PACKAGE pkg_user AS

    -- E-mail is trimmed and stored in lower case.
    -- Raises c_email_registered if the address is already used.
    PROCEDURE register_user (
        p_email          IN  VARCHAR2,
        p_full_name      IN  VARCHAR2,
        p_password_hash  IN  VARCHAR2,
        o_user_id        OUT NUMBER
    );

    -- Login data for one e-mail address (case-insensitive).
    -- Returns no row when the address is unknown, so the caller can answer
    -- "invalid e-mail or password" without telling which part was wrong.
    FUNCTION get_credentials (
        p_email IN VARCHAR2
    ) RETURN SYS_REFCURSOR;

    -- Stamps a successful login.
    PROCEDURE record_login (
        p_user_id IN NUMBER
    );

    -- Public profile (no password hash).
    FUNCTION get_user (
        p_user_id IN NUMBER
    ) RETURN SYS_REFCURSOR;

END pkg_user;
/

CREATE OR REPLACE PACKAGE BODY pkg_user AS

    FUNCTION normalize_email (p_email IN VARCHAR2) RETURN VARCHAR2 IS
    BEGIN
        RETURN LOWER(TRIM(p_email));
    END normalize_email;

    PROCEDURE register_user (
        p_email          IN  VARCHAR2,
        p_full_name      IN  VARCHAR2,
        p_password_hash  IN  VARCHAR2,
        o_user_id        OUT NUMBER
    ) IS
        v_email users.email%TYPE;
        v_name  users.full_name%TYPE := TRIM(p_full_name);
        v_count PLS_INTEGER;
    BEGIN
        IF LENGTH(TRIM(p_email)) > 150 THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'E-mail cannot be longer than 150 characters.');
        END IF;

        v_email := normalize_email(p_email);

        IF v_email IS NULL
           OR NOT REGEXP_LIKE(v_email, '^[^@[:space:]]+@[^@[:space:]]+\.[^@[:space:]]+$') THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'A valid e-mail address is required.');
        END IF;

        IF v_name IS NULL THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'Full name is required.');
        END IF;

        IF p_password_hash IS NULL THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'Password hash is required.');
        END IF;

        SELECT COUNT(*) INTO v_count FROM users WHERE email = v_email;

        IF v_count > 0 THEN
            pkg_errors.raise_error(pkg_errors.c_email_registered,
                'The e-mail address ' || v_email || ' is already registered.');
        END IF;

        INSERT INTO users (email, full_name, password_hash)
        VALUES (v_email, v_name, p_password_hash)
        RETURNING user_id INTO o_user_id;
    EXCEPTION
        WHEN DUP_VAL_ON_INDEX THEN
            -- Two registrations with the same address at the same time
            pkg_errors.raise_error(pkg_errors.c_email_registered,
                'The e-mail address ' || v_email || ' is already registered.');
    END register_user;

    FUNCTION get_credentials (
        p_email IN VARCHAR2
    ) RETURN SYS_REFCURSOR IS
        v_rc    SYS_REFCURSOR;
        v_email users.email%TYPE := SUBSTR(normalize_email(p_email), 1, 150);
    BEGIN
        OPEN v_rc FOR
            SELECT user_id,
                   email,
                   full_name,
                   password_hash
              FROM users
             WHERE email = v_email;
        RETURN v_rc;
    END get_credentials;

    PROCEDURE record_login (
        p_user_id IN NUMBER
    ) IS
    BEGIN
        UPDATE users
           SET last_login_at = SYSTIMESTAMP
         WHERE user_id = p_user_id;

        IF SQL%ROWCOUNT = 0 THEN
            pkg_errors.raise_error(pkg_errors.c_user_not_found,
                'User ' || p_user_id || ' was not found.');
        END IF;
    END record_login;

    FUNCTION get_user (
        p_user_id IN NUMBER
    ) RETURN SYS_REFCURSOR IS
        v_rc SYS_REFCURSOR;
    BEGIN
        OPEN v_rc FOR
            SELECT user_id,
                   email,
                   full_name,
                   created_at,
                   last_login_at
              FROM users
             WHERE user_id = p_user_id;
        RETURN v_rc;
    END get_user;

END pkg_user;
/
