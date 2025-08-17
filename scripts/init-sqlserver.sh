#!/bin/bash

echo "Waiting for SQL Server to start..."
sleep 15

echo "Initializing SQL Server database..."

# Try the newer path first (SQL Server 2022), then fall back to older path
if docker exec dataaccess_sqlserver test -f /opt/mssql-tools18/bin/sqlcmd; then
    SQLCMD="/opt/mssql-tools18/bin/sqlcmd -C"  # -C flag for self-signed certificates
    echo "Using SQL Server 2022+ tools"
elif docker exec dataaccess_sqlserver test -f /opt/mssql-tools/bin/sqlcmd; then
    SQLCMD="/opt/mssql-tools/bin/sqlcmd"
    echo "Using older SQL Server tools"
else
    echo "ERROR: sqlcmd not found in container!"
    exit 1
fi

# Create database
docker exec dataaccess_sqlserver $SQLCMD \
    -S localhost -U sa -P "SqlServer123!" \
    -Q "IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'example_db') CREATE DATABASE example_db;"

# Create tables and insert data - use input mode for better control
docker exec dataaccess_sqlserver $SQLCMD \
    -S localhost -U sa -P "SqlServer123!" \
    -d example_db \
    -i /dev/stdin <<'EOF'
-- Set required options
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'users')
BEGIN
    -- Create table
    CREATE TABLE users (
        id INT IDENTITY(1,1) PRIMARY KEY,
        email NVARCHAR(255) NOT NULL UNIQUE,
        first_name NVARCHAR(100) NOT NULL,
        last_name NVARCHAR(100) NOT NULL,
        is_active BIT DEFAULT 1,
        created_at DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        updated_at DATETIME2 NULL
    );

    -- Create indexes without filtered conditions first
    CREATE INDEX idx_users_email ON users(email);
    CREATE INDEX idx_users_active ON users(is_active);

    -- Insert data
    INSERT INTO users (email, first_name, last_name, is_active) VALUES
        ('john.doe@example.com', 'John', 'Doe', 1),
        ('jane.smith@example.com', 'Jane', 'Smith', 1),
        ('bob.johnson@example.com', 'Bob', 'Johnson', 0);

    PRINT 'Table created and data inserted';
END
ELSE
BEGIN
    PRINT 'Table already exists';
END
GO
EOF

# Verify
count=$(docker exec dataaccess_sqlserver $SQLCMD \
    -S localhost -U sa -P "SqlServer123!" \
    -d example_db \
    -h -1 -W \
    -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM users;" | tr -d ' \r')

echo "SQL Server has $count users"
echo "SQL Server initialization completed!"
