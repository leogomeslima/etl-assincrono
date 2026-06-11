using System.ComponentModel.DataAnnotations;

namespace ETL.Contracts.Events;

public record EtlJobRequestedEvent(
    [Required] Guid JobId,
    [Required] DateTimeOffset RequestedAt,
    [Required] [MaxLength(128)] string TargetDatabase,
    [Required] [Range(100, 1000000)] int RecordCount,
    [Required] [Range(10, 10000)] int BatchSize,
    [Required] [MaxLength(64)] string CorrelationId,
    [Required] [MaxLength(256)] string SourceFilePath
);
