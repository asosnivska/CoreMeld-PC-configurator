-- Application log (#52). Clients only insert into this table.
-- Length limits keep one client from filling the database with huge rows.
-- Safe to run more than once.

BEGIN;

CREATE TABLE IF NOT EXISTS app_logs (
    id UUID PRIMARY KEY,
    created_at TIMESTAMP WITH TIME ZONE NOT NULL,
    received_at TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    level VARCHAR(20) NOT NULL,
    source VARCHAR(200) NOT NULL,
    message VARCHAR(4000) NOT NULL,
    exception_type VARCHAR(300),
    stack_trace VARCHAR(20000),
    last_action VARCHAR(300),
    installation_id UUID NOT NULL,
    session_id UUID NOT NULL,
    app_version VARCHAR(50) NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_app_logs_created_at ON app_logs (created_at);

COMMIT;
