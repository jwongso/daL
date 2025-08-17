using DataAccess.Core.Repositories;
using DataAccess.Example.Api.Models;

namespace DataAccess.Example.Api.Repositories;

public interface IDeviceRepository : IRepository<Device, int>
{
    Task<Device?> GetByDeviceIdAsync(string deviceId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Device>> GetActiveDevicesAsync(CancellationToken cancellationToken = default);
    Task<bool> DeviceExistsAsync(string deviceId, CancellationToken cancellationToken = default);
}

public interface IDeviceTelemetryRepository : IRepository<DeviceTelemetry, int>
{
    Task<IEnumerable<DeviceTelemetry>> GetByDeviceIdAsync(string deviceId, int lastHours = 24, CancellationToken cancellationToken = default);
    Task<DeviceTelemetry?> GetLatestReadingAsync(string deviceId, CancellationToken cancellationToken = default);
}
