DO $$
BEGIN
    IF EXISTS (
        SELECT lower(email)
        FROM users
        GROUP BY lower(email)
        HAVING count(*) > 1
    ) THEN
        RAISE EXCEPTION 'users contains duplicate normalized email addresses';
    END IF;

    IF EXISTS (
        SELECT owner_user_id
        FROM households
        GROUP BY owner_user_id
        HAVING count(*) > 1
    ) THEN
        RAISE EXCEPTION 'users own more than one household';
    END IF;

    IF EXISTS (
        SELECT household_id, user_id
        FROM household_members
        WHERE user_id IS NOT NULL
        GROUP BY household_id, user_id
        HAVING count(*) > 1
    ) THEN
        RAISE EXCEPTION 'households contain duplicate registered members';
    END IF;

    IF EXISTS (
        SELECT household_id, lower(email)
        FROM household_members
        GROUP BY household_id, lower(email)
        HAVING count(*) > 1
    ) THEN
        RAISE EXCEPTION 'households contain duplicate normalized member emails';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM transactions transaction_info
        INNER JOIN categories category_info ON category_info.id = transaction_info.category_id
        WHERE transaction_info.user_id <> category_info.user_id
    ) THEN
        RAISE EXCEPTION 'transactions reference categories owned by another user';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM budgets budget_info
        INNER JOIN categories category_info ON category_info.id = budget_info.category_id
        WHERE budget_info.user_id <> category_info.user_id
    ) THEN
        RAISE EXCEPTION 'budgets reference categories owned by another user';
    END IF;
END $$;

CREATE UNIQUE INDEX ux_users_normalized_email
    ON users (lower(email));
CREATE UNIQUE INDEX ux_households_owner_user
    ON households (owner_user_id);
CREATE UNIQUE INDEX ux_household_members_registered_user
    ON household_members (household_id, user_id)
    WHERE user_id IS NOT NULL;
CREATE UNIQUE INDEX ux_household_members_normalized_email
    ON household_members (household_id, lower(email));

ALTER TABLE categories
    ADD CONSTRAINT uq_categories_id_user UNIQUE (id, user_id);

ALTER TABLE transactions
    DROP CONSTRAINT transactions_category_id_fkey;
ALTER TABLE transactions
    ADD CONSTRAINT fk_transactions_category_owner
    FOREIGN KEY (category_id, user_id)
    REFERENCES categories (id, user_id)
    ON DELETE SET NULL (category_id);

ALTER TABLE budgets
    DROP CONSTRAINT budgets_category_id_fkey;
ALTER TABLE budgets
    ADD CONSTRAINT fk_budgets_category_owner
    FOREIGN KEY (category_id, user_id)
    REFERENCES categories (id, user_id)
    ON DELETE CASCADE;

CREATE INDEX idx_household_members_user_household
    ON household_members (user_id, household_id)
    WHERE user_id IS NOT NULL;
CREATE INDEX idx_transactions_category_owner
    ON transactions (category_id, user_id)
    WHERE category_id IS NOT NULL;
CREATE INDEX idx_budgets_category_owner
    ON budgets (category_id, user_id);
CREATE INDEX idx_predictable_incomes_user
    ON predictable_incomes (user_id, id);
CREATE INDEX idx_sync_queue_user_item
    ON sync_queue (user_id, id);
