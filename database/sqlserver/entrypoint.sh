#!/bin/bash

# Wait for SQL Server to start
echo "Waiting for SQL Server to start..."
sleep 30

# Run the initialization script
/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P "SqlServer123!" -d master -i /docker-entrypoint-initdb.d/init.sql

echo "SQL Server initialization completed"
