-- ============================================================
-- 04_pkg_category.sql
-- Income / expense categories.
-- System categories (user_id IS NULL) are shared by all users.
-- ============================================================

CREATE OR REPLACE PACKAGE pkg_category AS

    -- Raises c_invalid_category unless the category exists, is active,
    -- is visible to the user and has the expected type.
    PROCEDURE validate_category (
        p_user_id       IN NUMBER,
        p_category_id   IN NUMBER,
        p_expected_type IN VARCHAR2
    );

    PROCEDURE create_category (
        p_user_id        IN  NUMBER,
        p_category_name  IN  VARCHAR2,
        p_category_type  IN  VARCHAR2,
        o_category_id    OUT NUMBER
    );

    -- Only user-defined categories can be deactivated.
    PROCEDURE deactivate_category (
        p_user_id      IN NUMBER,
        p_category_id  IN NUMBER
    );

    -- Active system + user categories. p_category_type NULL = all.
    FUNCTION get_categories (
        p_user_id        IN NUMBER,
        p_category_type  IN VARCHAR2 DEFAULT NULL
    ) RETURN SYS_REFCURSOR;

END pkg_category;
/

CREATE OR REPLACE PACKAGE BODY pkg_category AS

    PROCEDURE validate_category (
        p_user_id       IN NUMBER,
        p_category_id   IN NUMBER,
        p_expected_type IN VARCHAR2
    ) IS
        v_type   categories.category_type%TYPE;
        v_active categories.is_active%TYPE;
    BEGIN
        SELECT category_type, is_active
          INTO v_type, v_active
          FROM categories
         WHERE category_id = p_category_id
           AND (user_id IS NULL OR user_id = p_user_id);

        IF v_active = 'N' THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_category,
                'Category ' || p_category_id || ' is inactive.');
        END IF;

        IF v_type <> p_expected_type THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_category,
                'Category ' || p_category_id || ' is an ' || v_type
                || ' category, expected ' || p_expected_type || '.');
        END IF;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_category,
                'Category ' || p_category_id || ' was not found.');
    END validate_category;

    PROCEDURE create_category (
        p_user_id        IN  NUMBER,
        p_category_name  IN  VARCHAR2,
        p_category_type  IN  VARCHAR2,
        o_category_id    OUT NUMBER
    ) IS
        v_name  categories.category_name%TYPE := TRIM(p_category_name);
        v_count PLS_INTEGER;
    BEGIN
        IF v_name IS NULL THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument, 'Category name is required.');
        END IF;

        IF p_category_type IS NULL OR p_category_type NOT IN ('INCOME', 'EXPENSE') THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_argument,
                'Category type must be INCOME or EXPENSE.');
        END IF;

        -- Unique constraint does not cover clashes with system categories (user_id NULL)
        SELECT COUNT(*)
          INTO v_count
          FROM categories
         WHERE (user_id IS NULL OR user_id = p_user_id)
           AND UPPER(category_name) = UPPER(v_name)
           AND category_type = p_category_type;

        IF v_count > 0 THEN
            pkg_errors.raise_error(pkg_errors.c_duplicate_name,
                'A category named "' || v_name || '" already exists.');
        END IF;

        INSERT INTO categories (user_id, category_name, category_type)
        VALUES (p_user_id, v_name, p_category_type)
        RETURNING category_id INTO o_category_id;
    END create_category;

    PROCEDURE deactivate_category (
        p_user_id      IN NUMBER,
        p_category_id  IN NUMBER
    ) IS
    BEGIN
        UPDATE categories
           SET is_active = 'N'
         WHERE category_id = p_category_id
           AND user_id     = p_user_id;

        IF SQL%ROWCOUNT = 0 THEN
            pkg_errors.raise_error(pkg_errors.c_invalid_category,
                'Category ' || p_category_id || ' was not found or is a system category.');
        END IF;
    END deactivate_category;

    FUNCTION get_categories (
        p_user_id        IN NUMBER,
        p_category_type  IN VARCHAR2 DEFAULT NULL
    ) RETURN SYS_REFCURSOR IS
        v_rc SYS_REFCURSOR;
    BEGIN
        OPEN v_rc FOR
            SELECT category_id,
                   category_name,
                   category_type,
                   CASE WHEN user_id IS NULL THEN 'Y' ELSE 'N' END AS is_system
              FROM categories
             WHERE (user_id IS NULL OR user_id = p_user_id)
               AND is_active = 'Y'
               AND (p_category_type IS NULL OR category_type = p_category_type)
             ORDER BY category_type, category_name;
        RETURN v_rc;
    END get_categories;

END pkg_category;
/
