using System.ComponentModel.DataAnnotations;
using ETL.Contracts.Enums;

namespace ETL.Api.Models;

public record EtlJobStartRequest(
    [Required] [MaxLength(128)] string TargetDatabase,
    [Required] [Range(100, 1000000)] int RecordCount,
    [Required] [Range(10, 10000)] int BatchSize
);

public record EtlJobStatusResponse(
    Guid JobId,
    string TargetDatabase,
    int RecordCount,
    int BatchSize,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? CompletedAt
)
{
    public IEnumerable<EtlJobEventResponse> Events { get; init; } = Array.Empty<EtlJobEventResponse>();
}

public record EtlJobEventResponse(
    string Status,
    decimal ProgressPercent,
    int ProcessedRecords,
    long ElapsedMs,
    string? ErrorMessage,
    DateTime RecordedAt
);
