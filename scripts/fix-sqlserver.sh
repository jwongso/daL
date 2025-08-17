#!/bin/bash

GREEN='\033[0;32m'
BLUE='\033[0;34m'
RED='\033[0;31m'
NC='\033[0m'

echo -e "${BLUE}=== SQL Server Fix Script ===${NC}\n"

# Wait for SQL Server to be ready
echo "Waiting for SQL Server to be ready..."
for i in {1..30}; do
    if docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -Q "SELECT 1" > /dev/null 2>&1; then
        echo -e "${GREEN}✓ SQL Server is ready${NC}"
        break
    fi
    echo -n "."
    sleep 2
done

echo -e "\n${BLUE}Creating database...${NC}"

# Step 1: Create database
docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C \
    -S localhost -U sa -P "SqlServer123!" \
    -Q "IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'example_db') CREATE DATABASE example_db;"

sleep 2

# Step 2: Run the init script
echo -e "${BLUE}Running initialization script...${NC}"
docker exec -i dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C \
    -S localhost -U sa -P "SqlServer123!" \
    -d example_db < database/sqlserver/init.sql

# Verify
echo -e "\n${BLUE}Verifying...${NC}"
count=$(docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C \
    -S localhost -U sa -P "SqlServer123!" \
    -d example_db \
    -h -1 -W \
    -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM devices;" 2>/dev/null | tr -d ' \r')

if [ -n "$count" ] && [ "$count" -eq "$count" ] 2>/dev/null; then
    echo -e "${GREEN}✓ SQL Server initialized with $count devices${NC}"

    # Show telemetry count
    telemetry_count=$(docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C \
        -S localhost -U sa -P "SqlServer123!" \
        -d example_db \
        -h -1 -W \
        -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null | tr -d ' \r')
    echo -e "${GREEN}✓ Telemetry records: $telemetry_count${NC}"
else
    echo -e "${RED}✗ Failed to initialize SQL Server${NC}"
fi
