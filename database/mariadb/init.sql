-- MariaDB initialization for medical devices
USE example_db;

CREATE TABLE IF NOT EXISTS devices (
    id INT AUTO_INCREMENT PRIMARY KEY,
    device_id VARCHAR(20) NOT NULL UNIQUE,
    patient_name VARCHAR(200) NOT NULL,
    serial_number VARCHAR(50) NOT NULL UNIQUE,
    firmware_version VARCHAR(20) NOT NULL,
    last_battery_level INT,
    last_signal_strength INT,
    is_active BOOLEAN DEFAULT true,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NULL ON UPDATE CURRENT_TIMESTAMP,
    INDEX idx_devices_device_id (device_id),
    INDEX idx_devices_active (is_active)
);

CREATE TABLE IF NOT EXISTS device_telemetry (
    id INT AUTO_INCREMENT PRIMARY KEY,
    device_id VARCHAR(20) NOT NULL,
    timestamp TIMESTAMP NOT NULL,
    breathing_rate INT NOT NULL,
    breathing_depth INT NOT NULL,
    pattern_type INT DEFAULT 1,
    battery_level INT,
    signal_strength INT,
    temperature DECIMAL(5, 2),
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP NULL ON UPDATE CURRENT_TIMESTAMP,
    INDEX idx_telemetry_device_timestamp (device_id, timestamp DESC)
);

-- Insert sample data
INSERT IGNORE INTO devices (device_id, patient_name, serial_number, firmware_version, last_battery_level, last_signal_strength, is_active) VALUES
    ('DEV-BR-001-A7F3', 'John Smith', 'SN-100001', '2.1.0', 87, -78, true),
    ('DEV-BR-002-B8G4', 'Jane Doe', 'SN-100002', '2.1.0', 92, -65, true),
    ('DEV-BR-003-C9H5', 'Bob Johnson', 'SN-100003', '2.0.9', 45, -82, false);

INSERT IGNORE INTO device_telemetry (device_id, timestamp, breathing_rate, breathing_depth, pattern_type, battery_level, signal_strength, temperature) VALUES
    ('DEV-BR-001-A7F3', NOW() - INTERVAL 1 HOUR, 18, 85, 1, 87, -78, 23.5),
    ('DEV-BR-001-A7F3', NOW() - INTERVAL 30 MINUTE, 19, 82, 1, 87, -78, 23.4),
    ('DEV-BR-002-B8G4', NOW() - INTERVAL 2 HOUR, 16, 78, 1, 92, -65, 22.8);
