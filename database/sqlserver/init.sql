-- SQL Server initialization for medical devices
USE example_db;
GO

-- Drop existing tables
IF OBJECT_ID('device_telemetry', 'U') IS NOT NULL DROP TABLE device_telemetry;
IF OBJECT_ID('devices', 'U') IS NOT NULL DROP TABLE devices;
GO

-- Devices table
CREATE TABLE devices (
    id INT IDENTITY(1,1) PRIMARY KEY,
    device_id NVARCHAR(20) NOT NULL UNIQUE,
    patient_name NVARCHAR(200) NOT NULL,
    serial_number NVARCHAR(50) NOT NULL UNIQUE,
    firmware_version NVARCHAR(20) NOT NULL,
    last_battery_level INT,
    last_signal_strength INT,
    is_active BIT DEFAULT 1,
    created_at DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    updated_at DATETIME2 NULL
);

-- Device telemetry table
CREATE TABLE device_telemetry (
    id INT IDENTITY(1,1) PRIMARY KEY,
    device_id NVARCHAR(20) NOT NULL,
    timestamp DATETIME2 NOT NULL,
    breathing_rate INT NOT NULL,
    breathing_depth INT NOT NULL,
    pattern_type INT DEFAULT 1,
    battery_level INT,
    signal_strength INT,
    temperature DECIMAL(5, 2),
    created_at DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    updated_at DATETIME2 NULL
);

-- Create indexes
CREATE INDEX idx_devices_device_id ON devices(device_id);
CREATE INDEX idx_devices_active ON devices(is_active) WHERE is_active = 1;
CREATE INDEX idx_telemetry_device_timestamp ON device_telemetry(device_id, timestamp DESC);
GO

-- Insert sample devices
INSERT INTO devices (device_id, patient_name, serial_number, firmware_version, last_battery_level, last_signal_strength, is_active) VALUES
    ('DEV-BR-001-A7F3', 'John Smith', 'SN-100001', '2.1.0', 87, -78, 1),
    ('DEV-BR-002-B8G4', 'Jane Doe', 'SN-100002', '2.1.0', 92, -65, 1),
    ('DEV-BR-003-C9H5', 'Bob Johnson', 'SN-100003', '2.0.9', 45, -82, 0);

-- Insert sample telemetry
INSERT INTO device_telemetry (device_id, timestamp, breathing_rate, breathing_depth, pattern_type, battery_level, signal_strength, temperature) VALUES
    ('DEV-BR-001-A7F3', DATEADD(HOUR, -1, GETUTCDATE()), 18, 85, 1, 87, -78, 23.5),
    ('DEV-BR-001-A7F3', DATEADD(MINUTE, -30, GETUTCDATE()), 19, 82, 1, 87, -78, 23.4),
    ('DEV-BR-002-B8G4', DATEADD(HOUR, -2, GETUTCDATE()), 16, 78, 1, 92, -65, 22.8);
GO
