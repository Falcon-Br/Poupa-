CREATE TABLE IF NOT EXISTS users (
    id uuid PRIMARY KEY,
    name text NOT NULL,
    email text NOT NULL UNIQUE,
    password_hash text NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS households (
    id uuid PRIMARY KEY,
    owner_user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    name text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS household_members (
    id uuid PRIMARY KEY,
    household_id uuid NOT NULL REFERENCES households(id) ON DELETE CASCADE,
    user_id uuid NULL REFERENCES users(id) ON DELETE SET NULL,
    name text NOT NULL,
    email text NOT NULL,
    role text NOT NULL CHECK (role IN ('owner', 'member')),
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS categories (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    household_id uuid NULL REFERENCES households(id) ON DELETE SET NULL,
    name text NOT NULL,
    color text NOT NULL
);

CREATE TABLE IF NOT EXISTS transactions (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    kind text NOT NULL CHECK (kind IN ('income', 'fixed_expense', 'variable_expense')),
    description text NOT NULL,
    amount numeric(14, 2) NOT NULL CHECK (amount > 0),
    category_id uuid NULL REFERENCES categories(id) ON DELETE SET NULL,
    occurred_at date NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS goals (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    household_id uuid NULL REFERENCES households(id) ON DELETE SET NULL,
    kind text NOT NULL CHECK (kind IN ('saving', 'debt')),
    name text NOT NULL,
    target_amount numeric(14, 2) NOT NULL CHECK (target_amount > 0),
    current_amount numeric(14, 2) NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS budgets (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    category_id uuid NOT NULL REFERENCES categories(id) ON DELETE CASCADE,
    name text NOT NULL,
    color text NOT NULL,
    budget_kind text NOT NULL DEFAULT 'expense' CHECK (budget_kind IN ('income', 'expense')),
    monthly_amount numeric(14, 2) NOT NULL DEFAULT 1 CHECK (monthly_amount > 0),
    limit_amount numeric(14, 2) NOT NULL CHECK (limit_amount > 0),
    allocation_mode text NOT NULL CHECK (allocation_mode IN ('percentage', 'fixed', 'preset')),
    allocation_value numeric(14, 2) NOT NULL CHECK (allocation_value > 0),
    preset text NOT NULL,
    is_automatic boolean NOT NULL DEFAULT true,
    period text NOT NULL DEFAULT 'monthly',
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS predictable_incomes (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    description text NOT NULL,
    amount numeric(14, 2) NOT NULL CHECK (amount > 0),
    frequency text NOT NULL CHECK (frequency = 'monthly')
);

CREATE TABLE IF NOT EXISTS password_reset_tokens (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token_hash text NOT NULL,
    expires_at timestamptz NOT NULL,
    used_at timestamptz NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS sync_queue (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    entity text NOT NULL,
    entity_id uuid NOT NULL,
    operation text NOT NULL CHECK (operation IN ('create', 'update', 'delete')),
    status text NOT NULL CHECK (status IN ('pending', 'synced', 'failed')),
    created_at timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE users ADD COLUMN IF NOT EXISTS password_hash text NULL;
ALTER TABLE household_members ADD COLUMN IF NOT EXISTS user_id uuid NULL;
ALTER TABLE categories ADD COLUMN IF NOT EXISTS household_id uuid NULL;
ALTER TABLE goals ADD COLUMN IF NOT EXISTS household_id uuid NULL;
ALTER TABLE budgets ADD COLUMN IF NOT EXISTS budget_kind text NOT NULL DEFAULT 'expense';
ALTER TABLE budgets ADD COLUMN IF NOT EXISTS monthly_amount numeric(14, 2) NOT NULL DEFAULT 1;
UPDATE budgets SET monthly_amount = limit_amount WHERE monthly_amount = 1 AND limit_amount > 1;

CREATE INDEX IF NOT EXISTS idx_households_owner ON households (owner_user_id);
CREATE INDEX IF NOT EXISTS idx_household_members_household ON household_members (household_id);
CREATE INDEX IF NOT EXISTS idx_transactions_user_month ON transactions (user_id, occurred_at);
CREATE INDEX IF NOT EXISTS idx_categories_user ON categories (user_id);
CREATE INDEX IF NOT EXISTS idx_categories_household ON categories (household_id);
CREATE INDEX IF NOT EXISTS idx_goals_user ON goals (user_id);
CREATE INDEX IF NOT EXISTS idx_goals_household ON goals (household_id);
CREATE INDEX IF NOT EXISTS idx_budgets_user ON budgets (user_id);
CREATE INDEX IF NOT EXISTS idx_budgets_category ON budgets (category_id);
CREATE INDEX IF NOT EXISTS idx_password_reset_tokens_user ON password_reset_tokens (user_id, expires_at);
CREATE INDEX IF NOT EXISTS idx_sync_queue_user_status ON sync_queue (user_id, status);
