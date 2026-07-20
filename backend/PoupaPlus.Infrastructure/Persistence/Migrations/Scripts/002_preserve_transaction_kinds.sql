DO $$
DECLARE
    count_before bigint;
    amount_before numeric;
    count_after bigint;
    amount_after numeric;
BEGIN
    IF EXISTS (
        SELECT 1
        FROM transactions
        WHERE kind NOT IN ('income', 'fixed_income', 'variable_income', 'fixed_expense', 'variable_expense')
    ) THEN
        RAISE EXCEPTION 'transactions contains unsupported kind values';
    END IF;

    SELECT count(*), COALESCE(sum(amount), 0)
    INTO count_before, amount_before
    FROM transactions;

    ALTER TABLE transactions DROP CONSTRAINT IF EXISTS transactions_kind_check;

    UPDATE transactions
    SET kind = 'fixed_income'
    WHERE kind = 'income';

    ALTER TABLE transactions
        ADD CONSTRAINT transactions_kind_check
        CHECK (kind IN ('fixed_income', 'variable_income', 'fixed_expense', 'variable_expense'));

    SELECT count(*), COALESCE(sum(amount), 0)
    INTO count_after, amount_after
    FROM transactions;

    IF count_before <> count_after OR amount_before <> amount_after THEN
        RAISE EXCEPTION 'transaction kind backfill changed financial counts or sums';
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS idx_transactions_user_kind_date
    ON transactions (user_id, kind, occurred_at DESC);
