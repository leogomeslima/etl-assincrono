using ETL.Contracts.Enums;

namespace ETL.Contracts.Events;

public record EtlProgressEvent(
    Guid JobId,
    EtlJobStatus Status,
    decimal ProgressPercent,
    int ProcessedRecords,
    int TotalRecords,
    int CurrentBatch,
    int TotalBatches,
    long ElapsedMs,
    long? EstimatedRemainingMs,
    string? ErrorMessage
);
