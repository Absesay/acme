create unique index ux_payments_reference
    on payments(reference);

create index ix_payments_debtor_account_id
    on payments(debtor_account_id);

create index ix_payments_creditor_account_id
    on payments(creditor_account_id);

create index ix_payments_created_at_utc
    on payments(created_at_utc);

create index ix_ledger_entries_ledger_transaction_id
    on ledger_entries(ledger_transaction_id);

create index ix_ledger_entries_account_id_effective_at_utc
    on ledger_entries(account_id, effective_at_utc);

create index ix_outbox_messages_status_available_at_utc
    on outbox_messages(status, available_at_utc);

create index ix_audit_log_entity_type_entity_id_created_at_utc
    on audit_log(entity_type, entity_id, created_at_utc);