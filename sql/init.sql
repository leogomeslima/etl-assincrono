-- Tabela principal de jobs
CREATE TABLE etl_jobs (
    id              UUID PRIMARY KEY,
    correlation_id  VARCHAR(64) NOT NULL,
    target_database VARCHAR(128) NOT NULL,
    record_count    INT NOT NULL,
    batch_size      INT NOT NULL,
    status          VARCHAR(32) NOT NULL DEFAULT 'Queued',
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    completed_at    TIMESTAMPTZ
);

-- Tabela de eventos de progresso (imutável, append-only)
CREATE TABLE job_progress_events (
    id                   BIGSERIAL PRIMARY KEY,
    job_id               UUID NOT NULL REFERENCES etl_jobs(id),
    status               VARCHAR(32) NOT NULL,
    progress_percent     NUMERIC(5,2) NOT NULL,
    processed_records    INT NOT NULL,
    current_batch        INT NOT NULL,
    total_batches        INT NOT NULL,
    elapsed_ms           BIGINT NOT NULL,
    error_message        TEXT,
    recorded_at          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_progress_events_job_id ON job_progress_events(job_id);
CREATE INDEX idx_etl_jobs_status ON etl_jobs(status);
