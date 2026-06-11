using System.ComponentModel.DataAnnotations;

namespace ETL.Worker.Options;

public class WorkerOptions
{
    [Range(1, 1000)] public int DelayPerRecordMs { get; set; } = 10;
    [Range(0, 1)] public double FailureSimulationRate { get; set; } = 0.05;
}

public class RabbitMqOptions
{
    [Required] public string HostName { get; set; } = string.Empty;
    [Range(1, 65535)] public int Port { get; set; }
    [Required] public string UserName { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class RedisOptions
{
    [Required] public string ConnectionString { get; set; } = string.Empty;
}

public class PostgresOptions
{
    [Required] public string ConnectionString { get; set; } = string.Empty;
}
