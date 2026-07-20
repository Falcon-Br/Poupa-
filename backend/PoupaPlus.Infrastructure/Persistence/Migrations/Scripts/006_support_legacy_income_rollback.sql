CREATE OR REPLACE FUNCTION normalize_legacy_transaction_kind()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW.kind = 'income' THEN
        NEW.kind := 'fixed_income';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_normalize_legacy_transaction_kind ON transactions;
CREATE TRIGGER trg_normalize_legacy_transaction_kind
    BEFORE INSERT OR UPDATE OF kind ON transactions
    FOR EACH ROW
    EXECUTE FUNCTION normalize_legacy_transaction_kind();
