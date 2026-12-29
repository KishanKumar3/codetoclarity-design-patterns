CREATE TABLE IF NOT EXISTS orders (
    id UUID PRIMARY KEY,
    customer_id UUID NOT NULL,
    total_amount NUMERIC(18, 2) NOT NULL CHECK (total_amount > 0),
    status VARCHAR(32) NOT NULL,
    created_on_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS outbox_messages (
    id UUID PRIMARY KEY,
    occurred_on_utc TIMESTAMPTZ NOT NULL,
    type VARCHAR(255) NOT NULL,
    payload JSONB NOT NULL,
    processed_on_utc TIMESTAMPTZ NULL,
    retry_count INT NOT NULL DEFAULT 0,
    error TEXT NULL,
    trace_id VARCHAR(128) NULL
);

CREATE INDEX IF NOT EXISTS idx_outbox_unprocessed
ON outbox_messages (occurred_on_utc ASC)
WHERE processed_on_utc IS NULL;

CREATE TABLE IF NOT EXISTS inbox_messages (
    id UUID NOT NULL,
    consumer_name VARCHAR(200) NOT NULL,
    received_on_utc TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (id, consumer_name)
);

CREATE TABLE IF NOT EXISTS billing_invoices (
    id UUID PRIMARY KEY,
    order_id UUID NOT NULL UNIQUE,
    amount NUMERIC(18, 2) NOT NULL,
    billed_on_utc TIMESTAMPTZ NOT NULL
);
