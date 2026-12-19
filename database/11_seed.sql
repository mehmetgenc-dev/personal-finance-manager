-- ============================================================
-- 11_seed.sql
-- System categories + a demo user with ~4 months of realistic data.
-- All money movements go through the packages, so balances stay
-- consistent with the transaction history.
-- Demo login (later phases): demo@example.com
-- ============================================================

SET SERVEROUTPUT ON
SET DEFINE OFF

-- ------------------------------------------------------------
-- System categories (user_id = NULL)
-- ------------------------------------------------------------
INSERT INTO categories (category_name, category_type)
SELECT column_value, 'INCOME'
  FROM TABLE(sys.odcivarchar2list(
       'Salary', 'Freelance', 'Interest & Dividends', 'Gifts', 'Other Income'));

INSERT INTO categories (category_name, category_type)
SELECT column_value, 'EXPENSE'
  FROM TABLE(sys.odcivarchar2list(
       'Rent', 'Groceries', 'Dining Out', 'Transportation', 'Utilities',
       'Health', 'Entertainment', 'Shopping', 'Education', 'Subscriptions',
       'Other Expense'));

-- ------------------------------------------------------------
-- Demo user and data
-- ------------------------------------------------------------
DECLARE
    v_user_id     NUMBER;
    v_cash        NUMBER;
    v_bank        NUMBER;
    v_card        NUMBER;
    v_savings     NUMBER;
    v_usd         NUMBER;
    v_id          NUMBER;
    v_start       DATE := ADD_MONTHS(TRUNC(SYSDATE, 'MM'), -3);
    v_today       DATE := TRUNC(SYSDATE);
    v_month       DATE;
    v_day         DATE;
    v_card_debt   NUMBER;

    FUNCTION cat (p_name IN VARCHAR2) RETURN NUMBER IS
        v_cat_id NUMBER;
    BEGIN
        SELECT category_id INTO v_cat_id
          FROM categories
         WHERE (user_id IS NULL OR user_id = v_user_id)   -- system or demo user's own
           AND category_name = p_name;
        RETURN v_cat_id;
    END cat;

    FUNCTION rnd (p_min IN NUMBER, p_max IN NUMBER) RETURN NUMBER IS
    BEGIN
        RETURN ROUND(DBMS_RANDOM.VALUE(p_min, p_max), 2);
    END rnd;

    -- Posts only if the date is not in the future; skips when funds are short.
    PROCEDURE expense (p_account IN NUMBER, p_cat IN VARCHAR2, p_amount IN NUMBER,
                       p_date IN DATE, p_desc IN VARCHAR2) IS
        v_txn NUMBER;
    BEGIN
        IF p_date <= v_today THEN
            pkg_transaction.post_transaction(v_user_id, p_account, cat(p_cat), 'EXPENSE',
                                             p_amount, p_date, p_desc, v_txn);
        END IF;
    EXCEPTION
        WHEN OTHERS THEN
            IF SQLCODE <> pkg_errors.c_insufficient_funds THEN RAISE; END IF;
    END expense;

    PROCEDURE income (p_account IN NUMBER, p_cat IN VARCHAR2, p_amount IN NUMBER,
                      p_date IN DATE, p_desc IN VARCHAR2) IS
        v_txn NUMBER;
    BEGIN
        IF p_date <= v_today THEN
            pkg_transaction.post_transaction(v_user_id, p_account, cat(p_cat), 'INCOME',
                                             p_amount, p_date, p_desc, v_txn);
        END IF;
    END income;

    PROCEDURE transfer (p_from IN NUMBER, p_to IN NUMBER, p_amount IN NUMBER,
                        p_date IN DATE, p_desc IN VARCHAR2) IS
        v_ref NUMBER;
    BEGIN
        IF p_date <= v_today AND p_amount > 0 THEN
            pkg_transaction.post_transfer(v_user_id, p_from, p_to, p_amount, p_date, p_desc, v_ref);
        END IF;
    EXCEPTION
        WHEN OTHERS THEN
            IF SQLCODE <> pkg_errors.c_insufficient_funds THEN RAISE; END IF;
    END transfer;
BEGIN
    DBMS_RANDOM.SEED(42);   -- reproducible demo data

    -- Demo login: demo@example.com / Demo123!  (fake data, documented in the README).
    -- The hash is what PasswordHasher in the business layer produces for that password.
    pkg_user.register_user(
        p_email         => 'demo@example.com',
        p_full_name     => 'Demo User',
        p_password_hash => 'PBKDF2-SHA256$210000$O/vrB3dNlbcCzacWfdiIMQ==$T8QyKv7MLZyKOyqLEEZ7qxVklcZlm1oBAvM8QjjX2DQ=',
        o_user_id       => v_user_id);

    -- Accounts (opening balances dated the day before the history starts)
    pkg_account.create_account(v_user_id, 'Cash Wallet',       'CASH',        'TRY',  1500, NULL,  v_start - 1, v_cash);
    pkg_account.create_account(v_user_id, 'Main Bank Account', 'BANK',        'TRY', 25000, NULL,  v_start - 1, v_bank);
    pkg_account.create_account(v_user_id, 'Credit Card',       'CREDIT_CARD', 'TRY',     0, 40000, v_start - 1, v_card);
    pkg_account.create_account(v_user_id, 'Savings Account',   'SAVINGS',     'TRY', 50000, NULL,  v_start - 1, v_savings);
    pkg_account.create_account(v_user_id, 'USD Account',       'BANK',        'USD',  1000, NULL,  v_start - 1, v_usd);

    -- A user-defined category
    pkg_category.create_category(v_user_id, 'Pets', 'EXPENSE', v_id);

    v_month := v_start;
    WHILE v_month <= v_today LOOP
        -- Pay last month's credit card statement on the 15th
        IF v_month > v_start AND v_month + 14 <= v_today THEN
            SELECT -balance INTO v_card_debt FROM accounts WHERE account_id = v_card;
            transfer(v_bank, v_card, v_card_debt, v_month + 14, 'Credit card payment');
        END IF;

        -- Fixed monthly items
        income  (v_bank, 'Salary',        45000,           v_month,      'Monthly salary');
        transfer(v_bank, v_savings,       5000,            v_month + 1,  'Monthly savings');
        expense (v_bank, 'Rent',          15000,           v_month + 2,  'Apartment rent');
        transfer(v_bank, v_cash,          2000,            v_month + 3,  'ATM withdrawal');
        expense (v_bank, 'Utilities',     rnd(1200, 1800), v_month + 4,  'Electricity, water, gas');
        expense (v_card, 'Subscriptions', 349.99,          v_month + 5,  'Streaming & music');
        expense (v_card, 'Subscriptions', 199.90,          v_month + 5,  'Mobile plan');
        income  (v_savings, 'Interest & Dividends', rnd(1400, 1900), v_month + 27, 'Monthly interest');

        -- Weekly groceries on the credit card
        v_day := v_month + 6;
        WHILE v_day < ADD_MONTHS(v_month, 1) LOOP
            expense(v_card, 'Groceries', rnd(900, 2100), v_day, 'Weekly groceries');
            v_day := v_day + 7;
        END LOOP;

        -- Variable spending
        FOR i IN 1 .. 4 LOOP
            expense(v_card, 'Dining Out',     rnd(250, 900),  v_month + TRUNC(rnd(0, 27)), 'Restaurant');
            expense(v_cash, 'Transportation', rnd(60, 180),   v_month + TRUNC(rnd(0, 27)), 'Taxi / public transport');
        END LOOP;
        expense(v_card, 'Entertainment', rnd(300, 1200), v_month + 12, 'Cinema & concerts');
        expense(v_card, 'Shopping',      rnd(800, 3500), v_month + 18, 'Clothing');
        expense(v_cash, 'Pets',          rnd(400, 700),  v_month + 9,  'Pet food');

        -- Freelance income every other month
        IF MOD(EXTRACT(MONTH FROM v_month), 2) = 0 THEN
            income(v_bank, 'Freelance', rnd(6000, 12000), v_month + 20, 'Freelance web project');
        END IF;

        v_month := ADD_MONTHS(v_month, 1);
    END LOOP;

    -- A USD expense
    expense(v_usd, 'Education', 49.00, v_start + 10, 'Online course');

    -- Budgets for the current month
    pkg_budget.set_budget(v_user_id, cat('Groceries'),      v_today, 6000, v_id);
    pkg_budget.set_budget(v_user_id, cat('Dining Out'),     v_today, 2500, v_id);
    pkg_budget.set_budget(v_user_id, cat('Entertainment'),  v_today, 1000, v_id);
    pkg_budget.set_budget(v_user_id, cat('Transportation'), v_today, 1500, v_id);
    pkg_budget.set_budget(v_user_id, cat('Shopping'),       v_today, 3000, v_id);

    -- Savings goals
    pkg_savings_goal.create_goal(v_user_id, 'Emergency Fund', 150000, ADD_MONTHS(v_today, 12), 50000, v_id);
    pkg_savings_goal.create_goal(v_user_id, 'New Laptop',      60000, ADD_MONTHS(v_today, 6),  15000, v_id);
    pkg_savings_goal.create_goal(v_user_id, 'Summer Holiday',  40000, ADD_MONTHS(v_today, 8),   5000, v_id);

    COMMIT;
    DBMS_OUTPUT.PUT_LINE('Seed completed. Demo user_id = ' || v_user_id);
END;
/
