using System.ComponentModel.DataAnnotations;

namespace ETL.Api.Options;

public class RabbitMqOptions
{
    [Required] public string HostName { get; set; } = string.Empty;
    [Range(1, 65535)] public int Port { get; set; }
    [Required] public string UserName { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class PostgresOptions
{
    [Required] public string ConnectionString { get; set; } = string.Empty;
}
