using System.ComponentModel.DataAnnotations.Schema;
using DataAccess.Core.Entities;

namespace DataAccess.Example.Api.Models;

public class BenchmarkResult
{
    public string DatabaseProvider { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public int RecordCount { get; set; }
    public long ElapsedMilliseconds { get; set; }
    public double AverageMillisecondsPerRecord { get; set; }
    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}

public class BenchmarkSession
{
    public Guid SessionId { get; set; } = Guid.NewGuid();
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public List<BenchmarkResult> Results { get; set; } = new();
    public bool IsComplete { get; set; }
}

[Table("benchmark_devices")]
public class BenchmarkDevice : BaseEntity  // Changed to inherit from BaseEntity
{
    [Column("device_id")]
    public string DeviceId { get; set; } = string.Empty;

    [Column("patient_name")]
    public string PatientName { get; set; } = string.Empty;

    [Column("serial_number")]
    public string SerialNumber { get; set; } = string.Empty;

    [Column("battery_level")]
    public int BatteryLevel { get; set; }

    [Column("signal_strength")]
    public int SignalStrength { get; set; }

    [Column("temperature")]
    public decimal Temperature { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; }
}
