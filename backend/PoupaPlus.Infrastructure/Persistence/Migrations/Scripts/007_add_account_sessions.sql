CREATE TABLE account_sessions (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    created_at timestamptz NOT NULL,
    expires_at timestamptz NOT NULL,
    revoked_at timestamptz NULL,
    CONSTRAINT ck_account_sessions_expiration CHECK (expires_at > created_at)
);

CREATE INDEX idx_account_sessions_user_active
    ON account_sessions (user_id, expires_at DESC)
    WHERE revoked_at IS NULL;
