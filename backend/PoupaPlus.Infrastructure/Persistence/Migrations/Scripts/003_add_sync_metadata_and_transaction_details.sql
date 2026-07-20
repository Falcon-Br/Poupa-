ALTER TABLE transactions ADD COLUMN IF NOT EXISTS details text NULL;

ALTER TABLE households ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 1 CHECK (version > 0);
ALTER TABLE households ADD COLUMN IF NOT EXISTS updated_at timestamptz NOT NULL DEFAULT now();
ALTER TABLE households ADD COLUMN IF NOT EXISTS deleted_at timestamptz NULL;

ALTER TABLE household_members ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 1 CHECK (version > 0);
ALTER TABLE household_members ADD COLUMN IF NOT EXISTS updated_at timestamptz NOT NULL DEFAULT now();
ALTER TABLE household_members ADD COLUMN IF NOT EXISTS deleted_at timestamptz NULL;

ALTER TABLE categories ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 1 CHECK (version > 0);
ALTER TABLE categories ADD COLUMN IF NOT EXISTS updated_at timestamptz NOT NULL DEFAULT now();
ALTER TABLE categories ADD COLUMN IF NOT EXISTS deleted_at timestamptz NULL;

ALTER TABLE transactions ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 1 CHECK (version > 0);
ALTER TABLE transactions ADD COLUMN IF NOT EXISTS updated_at timestamptz NOT NULL DEFAULT now();
ALTER TABLE transactions ADD COLUMN IF NOT EXISTS deleted_at timestamptz NULL;

ALTER TABLE goals ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 1 CHECK (version > 0);
ALTER TABLE goals ADD COLUMN IF NOT EXISTS updated_at timestamptz NOT NULL DEFAULT now();
ALTER TABLE goals ADD COLUMN IF NOT EXISTS deleted_at timestamptz NULL;

ALTER TABLE budgets ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 1 CHECK (version > 0);
ALTER TABLE budgets ADD COLUMN IF NOT EXISTS updated_at timestamptz NOT NULL DEFAULT now();
ALTER TABLE budgets ADD COLUMN IF NOT EXISTS deleted_at timestamptz NULL;

ALTER TABLE predictable_incomes ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 1 CHECK (version > 0);
ALTER TABLE predictable_incomes ADD COLUMN IF NOT EXISTS updated_at timestamptz NOT NULL DEFAULT now();
ALTER TABLE predictable_incomes ADD COLUMN IF NOT EXISTS deleted_at timestamptz NULL;

ALTER TABLE sync_queue ADD COLUMN IF NOT EXISTS base_version bigint NULL;
ALTER TABLE sync_queue ADD COLUMN IF NOT EXISTS result_version bigint NULL;
ALTER TABLE sync_queue ADD COLUMN IF NOT EXISTS payload_hash text NULL;
ALTER TABLE sync_queue ADD COLUMN IF NOT EXISTS error_code text NULL;
ALTER TABLE sync_queue ADD COLUMN IF NOT EXISTS message text NULL;
ALTER TABLE sync_queue ADD COLUMN IF NOT EXISTS completed_at timestamptz NULL;

CREATE TABLE IF NOT EXISTS sync_changes (
    sequence_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    entity text NOT NULL,
    entity_id uuid NOT NULL,
    entity_version bigint NOT NULL CHECK (entity_version > 0),
    operation text NOT NULL CHECK (operation IN ('upsert', 'delete')),
    changed_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_sync_changes_user_cursor
    ON sync_changes (user_id, sequence_id);
CREATE INDEX IF NOT EXISTS idx_transactions_user_updated
    ON transactions (user_id, updated_at, id);
CREATE INDEX IF NOT EXISTS idx_transactions_user_deleted
    ON transactions (user_id, deleted_at)
    WHERE deleted_at IS NOT NULL;
