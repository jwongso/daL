using System.Data.Common;
using Dapper;
using DataAccess.Core.Abstractions;
using DataAccess.Core.Repositories;
using DataAccess.Example.Api.Models;
using DataAccess.Example.Api.Specifications;
using Microsoft.Extensions.Logging;

namespace DataAccess.Example.Api.Repositories;

public class DeviceRepository : GenericRepository<Device, int>, IDeviceRepository
{
    public DeviceRepository(
        DbConnection connection,
        DbTransaction? transaction,
        IDbProvider dbProvider,
        ILogger<DeviceRepository> logger)
        : base(connection, transaction, dbProvider, logger)
    {
    }

    public async Task<Device?> GetByDeviceIdAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        var specification = new DeviceByIdSpecification(deviceId);
        return await FindSingleAsync(specification, cancellationToken);
    }

    public async Task<IEnumerable<Device>> GetActiveDevicesAsync(CancellationToken cancellationToken = default)
    {
        var specification = new ActiveDevicesSpecification();
        return await FindAsync(specification, cancellationToken);
    }

    public async Task<bool> DeviceExistsAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        var specification = new DeviceByIdSpecification(deviceId);
        var count = await CountAsync(specification, cancellationToken);
        return count > 0;
    }
}

public class DeviceTelemetryRepository : GenericRepository<DeviceTelemetry, int>, IDeviceTelemetryRepository
{
    public DeviceTelemetryRepository(
        DbConnection connection,
        DbTransaction? transaction,
        IDbProvider dbProvider,
        ILogger<DeviceTelemetryRepository> logger)
        : base(connection, transaction, dbProvider, logger)
    {
    }

    public async Task<IEnumerable<DeviceTelemetry>> GetByDeviceIdAsync(string deviceId, int lastHours = 24, CancellationToken cancellationToken = default)
    {
        var specification = new DeviceTelemetrySpecification(deviceId, lastHours);
        return await FindAsync(specification, cancellationToken);
    }

    public async Task<DeviceTelemetry?> GetLatestReadingAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        // Use the correct specification for telemetry
        var specification = new DeviceTelemetryByDeviceIdSpecification(deviceId);
        var results = await FindAsync(specification, cancellationToken);
        return results.OrderByDescending(t => t.Timestamp).FirstOrDefault();
    }
}
