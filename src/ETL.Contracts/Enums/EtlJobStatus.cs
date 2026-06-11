namespace ETL.Contracts.Enums;

public enum EtlJobStatus
{
    Queued,
    Extracting,
    Transforming,
    Loading,
    Completed,
    Failed,
    PartiallyFailed
}
