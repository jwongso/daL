#!/bin/bash

DB_FILE="DataAccess.Example.Api/example.db"

# Remove existing database if it exists
if [ -f "$DB_FILE" ]; then
    echo "Removing existing SQLite database..."
    rm "$DB_FILE"
fi

echo "Creating SQLite database..."
sqlite3 "$DB_FILE" <<EOF
-- SQLite initialization for medical devices
CREATE TABLE IF NOT EXISTS devices (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id TEXT NOT NULL UNIQUE,
    patient_name TEXT NOT NULL,
    serial_number TEXT NOT NULL UNIQUE,
    firmware_version TEXT NOT NULL,
    last_battery_level INTEGER,
    last_signal_strength INTEGER,
    is_active INTEGER DEFAULT 1,
    created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TEXT
);

CREATE TABLE IF NOT EXISTS device_telemetry (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id TEXT NOT NULL,
    timestamp TEXT NOT NULL,
    breathing_rate INTEGER NOT NULL,
    breathing_depth INTEGER NOT NULL,
    pattern_type INTEGER DEFAULT 1,
    battery_level INTEGER,
    signal_strength INTEGER,
    temperature REAL,
    created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TEXT
);

-- Create indexes
CREATE INDEX idx_devices_device_id ON devices(device_id);
CREATE INDEX idx_devices_active ON devices(is_active) WHERE is_active = 1;
CREATE INDEX idx_telemetry_device_timestamp ON device_telemetry(device_id, timestamp DESC);

-- Insert sample devices
INSERT INTO devices (device_id, patient_name, serial_number, firmware_version, last_battery_level, last_signal_strength, is_active) VALUES
    ('DEV-BR-001-A7F3', 'John Smith', 'SN-100001', '2.1.0', 87, -78, 1),
    ('DEV-BR-002-B8G4', 'Jane Doe', 'SN-100002', '2.1.0', 92, -65, 1),
    ('DEV-BR-003-C9H5', 'Bob Johnson', 'SN-100003', '2.0.9', 45, -82, 0);

-- Insert sample telemetry (SQLite datetime handling)
INSERT INTO device_telemetry (device_id, timestamp, breathing_rate, breathing_depth, pattern_type, battery_level, signal_strength, temperature) VALUES
    ('DEV-BR-001-A7F3', datetime('now', '-1 hour'), 18, 85, 1, 87, -78, 23.5),
    ('DEV-BR-001-A7F3', datetime('now', '-30 minute'), 19, 82, 1, 87, -78, 23.4),
    ('DEV-BR-002-B8G4', datetime('now', '-2 hour'), 16, 78, 1, 92, -65, 22.8);

-- Verify data
.tables
SELECT 'Devices:' as label, COUNT(*) as count FROM devices
UNION ALL
SELECT 'Telemetry:', COUNT(*) FROM device_telemetry;
EOF

echo "SQLite database initialized!"
