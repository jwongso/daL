using DataAccess.Core.Specifications;
using DataAccess.Example.Api.Models;

namespace DataAccess.Example.Api.Specifications;

public class DeviceByIdSpecification : BaseSpecification<Device>
{
    private readonly string _deviceId;

    public DeviceByIdSpecification(string deviceId)
    {
        _deviceId = deviceId;
    }

    public override string ToSql(string? tableAlias = null)
    {
        var alias = string.IsNullOrEmpty(tableAlias) ? "" : $"{tableAlias}.";
        var paramName = AddParameter(_deviceId);
        return $"{alias}device_id = {paramName}";
    }
}

public class ActiveDevicesSpecification : BaseSpecification<Device>
{
    public override string ToSql(string? tableAlias = null)
    {
        var alias = string.IsNullOrEmpty(tableAlias) ? "" : $"{tableAlias}.";
        return $"{alias}is_active = true";
    }
}

public class DeviceTelemetrySpecification : BaseSpecification<DeviceTelemetry>
{
    private readonly string _deviceId;
    private readonly DateTime _fromTime;

    public DeviceTelemetrySpecification(string deviceId, int lastHours)
    {
        _deviceId = deviceId;
        _fromTime = DateTime.UtcNow.AddHours(-lastHours);
    }

    public override string ToSql(string? tableAlias = null)
    {
        var alias = string.IsNullOrEmpty(tableAlias) ? "" : $"{tableAlias}.";
        var deviceParam = AddParameter(_deviceId);
        var timeParam = AddParameter(_fromTime);

        return $"{alias}device_id = {deviceParam} AND {alias}timestamp >= {timeParam}";
    }
}

// Add this new specification for telemetry by device ID only
public class DeviceTelemetryByDeviceIdSpecification : BaseSpecification<DeviceTelemetry>
{
    private readonly string _deviceId;

    public DeviceTelemetryByDeviceIdSpecification(string deviceId)
    {
        _deviceId = deviceId;
    }

    public override string ToSql(string? tableAlias = null)
    {
        var alias = string.IsNullOrEmpty(tableAlias) ? "" : $"{tableAlias}.";
        var paramName = AddParameter(_deviceId);
        return $"{alias}device_id = {paramName}";
    }
}
