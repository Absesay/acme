create table accounts (
    account_id uuid primary key,
    account_number text not null unique,
    account_name text not null,
    currency char(3) not null,
    created_at timestamptz not null default now()
);

create table payments (
    payment_id uuid primary key,
    debtor_account_id uuid not null references accounts(account_id),
    creditor_account_id uuid not null references accounts(account_id),
    amount numeric(18,2) not null check (amount > 0),
    currency char(3) not null,
    reference text not null,
    status text not null check (status in ('Pending', 'Posted', 'Settled', 'Failed', 'Reversed')),
    created_at_utc timestamptz not null,
    posted_at_utc timestamptz null,
    check (debtor_account_id <> creditor_account_id)
);

create table ledger_transactions (
     ledger_transaction_id uuid primary key,
     source_type text not null,
     source_id uuid not null,
     created_at_utc timestamptz not null
);

create table ledger_entries (
    entry_id uuid primary key,
    ledger_transaction_id uuid not null references ledger_transactions(ledger_transaction_id),
    account_id uuid not null references accounts(account_id),
    direction text not null check (direction in ('debit', 'credit')),
    amount numeric(18,2) not null check (amount > 0),
    currency char(3) not null,
    effective_at_utc timestamptz not null,
    memo text not null
);

create table idempotency_keys (
    idempotency_key text primary key,
    resource_type text not null,
    resource_id text not null,
    created_at_utc timestamptz not null default now()
);

create table outbox_messages (
    outbox_message_id uuid primary key,
    event_type text not null,
    aggregate_id text not null,
    payload_json jsonb not null,
    status text not null default 'pending' check (status in ('pending', 'processing', 'sent', 'failed')),
    attempts integer not null default 0,
    available_at_utc timestamptz not null default now(),
    created_at_utc timestamptz not null default now(),
    sent_at_utc timestamptz null,
    last_error text null
);

create table audit_log (
    audit_log_id uuid primary key,
    action text not null,
    entity_type text not null,
    entity_id text not null,
    payload_json jsonb not null,
    created_at_utc timestamptz not null default now()
);