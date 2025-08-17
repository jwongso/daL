using System.ComponentModel.DataAnnotations.Schema;
using DataAccess.Core.Entities;

namespace DataAccess.Example.Api.Models;

[Table("devices")]
public class Device : BaseEntity
{
    [Column("device_id")]
    public string DeviceId { get; set; } = string.Empty;

    [Column("patient_name")]
    public string PatientName { get; set; } = string.Empty;

    [Column("serial_number")]
    public string SerialNumber { get; set; } = string.Empty;

    [Column("firmware_version")]
    public string FirmwareVersion { get; set; } = string.Empty;

    [Column("last_battery_level")]
    public int? LastBatteryLevel { get; set; }

    [Column("last_signal_strength")]
    public int? LastSignalStrength { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;
}

[Table("device_telemetry")]
public class DeviceTelemetry : BaseEntity
{
    [Column("device_id")]
    public string DeviceId { get; set; } = string.Empty;

    [Column("timestamp")]
    public DateTime Timestamp { get; set; }

    [Column("breathing_rate")]
    public int BreathingRate { get; set; }

    [Column("breathing_depth")]
    public int BreathingDepth { get; set; }

    [Column("pattern_type")]
    public int PatternType { get; set; } = 1;

    [Column("battery_level")]
    public int? BatteryLevel { get; set; }

    [Column("signal_strength")]
    public int? SignalStrength { get; set; }

    [Column("temperature")]
    public decimal? Temperature { get; set; }
}
