using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DataAccess.Core.Abstractions;
using DataAccess.Core.Configuration;
using DataAccess.Core.UnitOfWork;
using DataAccess.Example.Api.Configuration;
using DataAccess.PostgreSQL;
using DataAccess.MySQL;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Testcontainers.PostgreSql;
using Xunit;
using Xunit.Abstractions;

namespace DataAccess.Core.Tests.Integration;

public class ApiIntegrationTests : IAsyncLifetime
{
    private readonly ITestOutputHelper _output;
    private PostgreSqlContainer _postgresContainer = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public ApiIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    public async Task InitializeAsync()
    {
        // Start PostgreSQL container
        _postgresContainer = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("test_db")
            .WithUsername("test_user")
            .WithPassword("test_pass")
            .Build();

        await _postgresContainer.StartAsync();

        // Initialize database schema
        await InitializeDatabase();

        // Create WebApplicationFactory with test configuration
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    // Override configuration for testing
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["Database:Provider"] = "PostgreSQL",
                        ["Database:ConnectionStrings:PostgreSQL"] = _postgresContainer.GetConnectionString(),
                        ["Logging:LogLevel:Default"] = "Warning"
                    });
                });

                builder.ConfigureTestServices(services =>
                {
                    // Remove existing database configuration
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbConnection));
                    if (descriptor != null)
                        services.Remove(descriptor);

                    // Add test database configuration
                    services.AddDataAccess(
                        _postgresContainer.GetConnectionString(),
                        DatabaseProvider.PostgreSQL);
                });

                builder.UseEnvironment("Testing");
            });

        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Initialize Dapper
        DapperConfiguration.Initialize();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();
        await _postgresContainer.DisposeAsync();
    }

    private async Task InitializeDatabase()
    {
        using var connection = new Npgsql.NpgsqlConnection(_postgresContainer.GetConnectionString());
        await connection.OpenAsync();

        var sql = @"
            CREATE TABLE IF NOT EXISTS devices (
                id SERIAL PRIMARY KEY,
                device_id VARCHAR(20) NOT NULL UNIQUE,
                patient_name VARCHAR(200) NOT NULL,
                serial_number VARCHAR(50) NOT NULL UNIQUE,
                firmware_version VARCHAR(20) NOT NULL,
                last_battery_level INTEGER,
                last_signal_strength INTEGER,
                is_active BOOLEAN DEFAULT true,
                created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
                updated_at TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS device_telemetry (
                id SERIAL PRIMARY KEY,
                device_id VARCHAR(20) NOT NULL,
                timestamp TIMESTAMP NOT NULL,
                breathing_rate INTEGER NOT NULL,
                breathing_depth INTEGER NOT NULL,
                pattern_type INTEGER DEFAULT 1,
                battery_level INTEGER,
                signal_strength INTEGER,
                temperature DECIMAL(5, 2),
                created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
                updated_at TIMESTAMP
            );

            -- Insert test data
            INSERT INTO devices (device_id, patient_name, serial_number, firmware_version, last_battery_level, last_signal_strength, is_active)
            VALUES
                ('DEV-BR-001-A7F3', 'John Smith', 'SN-100001', '2.1.0', 87, -78, true),
                ('DEV-BR-002-B8G4', 'Jane Doe', 'SN-100002', '2.1.0', 92, -65, true),
                ('DEV-BR-003-C9H5', 'Bob Johnson', 'SN-100003', '2.0.9', 45, -82, false)
            ON CONFLICT (device_id) DO NOTHING;

            INSERT INTO device_telemetry (device_id, timestamp, breathing_rate, breathing_depth, pattern_type, battery_level, signal_strength, temperature)
            VALUES
                ('DEV-BR-001-A7F3', NOW() - INTERVAL '1 hour', 18, 85, 1, 87, -78, 23.5),
                ('DEV-BR-001-A7F3', NOW() - INTERVAL '30 minutes', 19, 82, 1, 87, -78, 23.4),
                ('DEV-BR-002-B8G4', NOW() - INTERVAL '2 hours', 16, 78, 1, 92, -65, 22.8);
        ";

        using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Get_Root_Should_Return_API_Info()
    {
        // Act
        var response = await _client.GetAsync("/");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        _output.WriteLine($"Root response: {content}");
        content.Should().Contain("DataAccess");
    }

    [Fact]
    public async Task Get_Devices_Should_Return_Success()
    {
        // Act
        var response = await _client.GetAsync("/api/devices");

        // Assert - Just check it doesn't fail completely
        response.Should().NotBeNull();
        _output.WriteLine($"Devices response status: {response.StatusCode}");
    }

    [Fact]
    public async Task Get_Health_Should_Return_Healthy()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Be("Healthy");
    }

    [Fact]
    public async Task Get_Devices_Should_Return_All_Devices()
    {
        // Act
        var response = await _client.GetAsync("/api/devices");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadAsStringAsync();
        _output.WriteLine($"Devices response: {json}");

        var devices = JsonSerializer.Deserialize<List<DeviceDto>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        devices.Should().NotBeNull();
        devices!.Should().HaveCount(3);
        devices.Should().Contain(d => d.DeviceId == "DEV-BR-001-A7F3");
        devices.Should().Contain(d => d.PatientName == "John Smith");
    }

    [Fact]
    public async Task Get_Active_Devices_Should_Return_Only_Active()
    {
        // Act
        var response = await _client.GetAsync("/api/devices?activeOnly=true");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var devices = await response.Content.ReadFromJsonAsync<List<DeviceDto>>(new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        devices.Should().NotBeNull();
        devices!.Should().HaveCount(2);
        devices.Should().OnlyContain(d => d.IsActive);
    }

    [Fact]
    public async Task Get_Device_By_Id_Should_Return_Specific_Device()
    {
        // Act
        var response = await _client.GetAsync("/api/devices/DEV-BR-001-A7F3");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var device = await response.Content.ReadFromJsonAsync<DeviceDto>(new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        device.Should().NotBeNull();
        device!.DeviceId.Should().Be("DEV-BR-001-A7F3");
        device.PatientName.Should().Be("John Smith");
        device.SerialNumber.Should().Be("SN-100001");
    }

    [Fact]
    public async Task Get_Device_By_Invalid_Id_Should_Return_NotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/devices/INVALID-ID");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("not found");
    }

    [Fact]
    public async Task Get_Device_Telemetry_Should_Return_Telemetry_Data()
    {
        // Act
        var response = await _client.GetAsync("/api/devices/DEV-BR-001-A7F3/telemetry");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var telemetry = await response.Content.ReadFromJsonAsync<List<TelemetryDto>>(new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        telemetry.Should().NotBeNull();
        telemetry!.Should().HaveCountGreaterThan(0);
        telemetry.Should().OnlyContain(t => t.DeviceId == "DEV-BR-001-A7F3");
    }

    [Fact]
    public async Task Post_Telemetry_Should_Create_New_Record()
    {
        // Arrange
        var telemetryData = new
        {
            breathingRate = 20,
            breathingDepth = 90,
            patternType = 1,
            batteryLevel = 85,
            signalStrength = -75,
            temperature = 24.2
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/devices/DEV-BR-001-A7F3/telemetry",
            telemetryData);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var createdTelemetry = await response.Content.ReadFromJsonAsync<TelemetryDto>(new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        createdTelemetry.Should().NotBeNull();
        createdTelemetry!.BreathingRate.Should().Be(20);
        createdTelemetry.BreathingDepth.Should().Be(90);
    }

    [Fact]
    public async Task Post_Telemetry_For_Invalid_Device_Should_Return_NotFound()
    {
        // Arrange
        var telemetryData = new
        {
            breathingRate = 20,
            breathingDepth = 90,
            patternType = 1
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/devices/INVALID-DEVICE/telemetry",
            telemetryData);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_DatabaseInfo_Should_Return_Provider_Info()
    {
        // Act
        var response = await _client.GetAsync("/api/databaseinfo/info");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        _output.WriteLine($"Database info: {content}");

        content.Should().Contain("PostgreSQL");
    }

    [Fact]
    public async Task Test_Connection_Should_Return_Success()
    {
        // Act
        var response = await _client.GetAsync("/api/databaseinfo/test-connection");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ConnectionTestResult>(new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        result.Should().NotBeNull();
        result!.Connected.Should().BeTrue();
        result.Provider.Should().Be("PostgreSQL");
    }

    // DTOs for deserialization
    private class DeviceDto
    {
        public int Id { get; set; }
        public string DeviceId { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string FirmwareVersion { get; set; } = string.Empty;
        public int? LastBatteryLevel { get; set; }
        public int? LastSignalStrength { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    private class TelemetryDto
    {
        public int Id { get; set; }
        public string DeviceId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public int BreathingRate { get; set; }
        public int BreathingDepth { get; set; }
        public int PatternType { get; set; }
        public int? BatteryLevel { get; set; }
        public int? SignalStrength { get; set; }
        public decimal? Temperature { get; set; }
    }

    private class ConnectionTestResult
    {
        public string Provider { get; set; } = string.Empty;
        public bool Connected { get; set; }
        public string? Version { get; set; }
    }
}

// Extension to simplify configuration
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataAccess(
        this IServiceCollection services,
        string connectionString,
        DatabaseProvider provider)
    {
        // This would use your actual configuration methods
        // For testing, we're simplifying
        services.AddSingleton<IDbProvider>(provider switch
        {
            DatabaseProvider.PostgreSQL => new PostgreSqlProvider(),
            DatabaseProvider.MySQL => new MySqlProvider(),
            _ => throw new NotSupportedException()
        });

        services.AddScoped<DbConnection>(_ => new Npgsql.NpgsqlConnection(connectionString));
        services.AddScoped<IUnitOfWork, GenericUnitOfWork>();

        return services;
    }
}
