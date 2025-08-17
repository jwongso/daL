using DataAccess.Core.UnitOfWork;
using DataAccess.Example.Api.Models;
using DataAccess.Example.Api.Repositories;
using DataAccess.Example.Api.Specifications;
using Microsoft.AspNetCore.Mvc;

namespace DataAccess.Example.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DevicesController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DevicesController> _logger;

    public DevicesController(IUnitOfWork unitOfWork, ILogger<DevicesController> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Device>>> GetDevices([FromQuery] bool? activeOnly = null)
    {
        var deviceRepository = _unitOfWork.GetRepository<IDeviceRepository>();

        if (activeOnly.HasValue && activeOnly.Value)
        {
            var devices = await deviceRepository.GetActiveDevicesAsync();
            return Ok(devices);
        }

        var allDevices = await deviceRepository.GetAllAsync();
        return Ok(allDevices);
    }

    [HttpGet("{deviceId}")]
    public async Task<ActionResult<Device>> GetDevice(string deviceId)
    {
        var deviceRepository = _unitOfWork.GetRepository<IDeviceRepository>();
        var device = await deviceRepository.GetByDeviceIdAsync(deviceId);

        if (device == null)
            return NotFound(new { message = $"Device {deviceId} not found" });

        return Ok(device);
    }

    [HttpGet("{deviceId}/telemetry")]
    public async Task<ActionResult<IEnumerable<DeviceTelemetry>>> GetDeviceTelemetry(
        string deviceId,
        [FromQuery] int hours = 24)
    {
        var telemetryRepository = _unitOfWork.GetRepository<IDeviceTelemetryRepository>();
        var telemetry = await telemetryRepository.GetByDeviceIdAsync(deviceId, hours);
        return Ok(telemetry);
    }

    [HttpPost("{deviceId}/telemetry")]
    public async Task<ActionResult<DeviceTelemetry>> AddTelemetry(string deviceId, DeviceTelemetry telemetry)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync();

            var deviceRepository = _unitOfWork.GetRepository<IDeviceRepository>();
            var telemetryRepository = _unitOfWork.GetRepository<IDeviceTelemetryRepository>();

            // Verify device exists
            if (!await deviceRepository.DeviceExistsAsync(deviceId))
            {
                return NotFound(new { message = $"Device {deviceId} not found" });
            }

            // Add telemetry
            telemetry.DeviceId = deviceId;
            telemetry.Timestamp = DateTime.UtcNow;
            var created = await telemetryRepository.AddAsync(telemetry);

            // Update device last readings
            var device = await deviceRepository.GetByDeviceIdAsync(deviceId);
            if (device != null)
            {
                device.LastBatteryLevel = telemetry.BatteryLevel;
                device.LastSignalStrength = telemetry.SignalStrength;
                await deviceRepository.UpdateAsync(device);
            }

            await _unitOfWork.CommitTransactionAsync();

            return CreatedAtAction(nameof(GetDeviceTelemetry), new { deviceId }, created);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding telemetry for device {DeviceId}", deviceId);
            await _unitOfWork.RollbackTransactionAsync();
            return StatusCode(500, new { message = "An error occurred while adding telemetry" });
        }
    }
}
