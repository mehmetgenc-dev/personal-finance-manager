-- ============================================================
-- 02_audit.sql
-- Row-level audit triggers. Old/new values are stored as JSON.
-- ============================================================

CREATE OR REPLACE TRIGGER trg_accounts_audit
    AFTER INSERT OR UPDATE OR DELETE ON accounts
    FOR EACH ROW
DECLARE
    v_action CHAR(1);
    v_old    CLOB;
    v_new    CLOB;
BEGIN
    v_action := CASE WHEN INSERTING THEN 'I' WHEN UPDATING THEN 'U' ELSE 'D' END;

    IF NOT INSERTING THEN
        SELECT JSON_OBJECT(
                   'account_name' VALUE :OLD.account_name,
                   'balance'      VALUE :OLD.balance,
                   'credit_limit' VALUE :OLD.credit_limit,
                   'is_active'    VALUE :OLD.is_active
                   RETURNING CLOB)
          INTO v_old
          FROM dual;
    END IF;

    IF NOT DELETING THEN
        SELECT JSON_OBJECT(
                   'account_name' VALUE :NEW.account_name,
                   'balance'      VALUE :NEW.balance,
                   'credit_limit' VALUE :NEW.credit_limit,
                   'is_active'    VALUE :NEW.is_active
                   RETURNING CLOB)
          INTO v_new
          FROM dual;
    END IF;

    INSERT INTO audit_log (table_name, record_id, action, old_values, new_values)
    VALUES ('ACCOUNTS', NVL(:NEW.account_id, :OLD.account_id), v_action, v_old, v_new);
END trg_accounts_audit;
/

CREATE OR REPLACE TRIGGER trg_transactions_audit
    AFTER INSERT OR UPDATE OR DELETE ON transactions
    FOR EACH ROW
DECLARE
    v_action CHAR(1);
    v_old    CLOB;
    v_new    CLOB;
BEGIN
    v_action := CASE WHEN INSERTING THEN 'I' WHEN UPDATING THEN 'U' ELSE 'D' END;

    IF NOT INSERTING THEN
        SELECT JSON_OBJECT(
                   'account_id' VALUE :OLD.account_id,
                   'txn_type'   VALUE :OLD.txn_type,
                   'amount'     VALUE :OLD.amount,
                   'txn_date'   VALUE TO_CHAR(:OLD.txn_date, 'YYYY-MM-DD'),
                   'status'     VALUE :OLD.status
                   RETURNING CLOB)
          INTO v_old
          FROM dual;
    END IF;

    IF NOT DELETING THEN
        SELECT JSON_OBJECT(
                   'account_id' VALUE :NEW.account_id,
                   'txn_type'   VALUE :NEW.txn_type,
                   'amount'     VALUE :NEW.amount,
                   'txn_date'   VALUE TO_CHAR(:NEW.txn_date, 'YYYY-MM-DD'),
                   'status'     VALUE :NEW.status
                   RETURNING CLOB)
          INTO v_new
          FROM dual;
    END IF;

    INSERT INTO audit_log (table_name, record_id, action, old_values, new_values)
    VALUES ('TRANSACTIONS', NVL(:NEW.transaction_id, :OLD.transaction_id), v_action, v_old, v_new);
END trg_transactions_audit;
/
