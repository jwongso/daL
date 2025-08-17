#!/bin/bash

GREEN='\033[0;32m'
BLUE='\033[0;34m'
YELLOW='\033[0;33m'
RED='\033[0;31m'
NC='\033[0m'

echo -e "${BLUE}=== Medical Devices Database Status Check ===${NC}\n"

# PostgreSQL
echo -n "PostgreSQL: "
if docker exec dataaccess_postgres psql -U postgres -d example_db -c "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1; then
    devices=$(docker exec dataaccess_postgres psql -U postgres -d example_db -t -c "SELECT COUNT(*) FROM devices;" | tr -d ' ')
    telemetry=$(docker exec dataaccess_postgres psql -U postgres -d example_db -t -c "SELECT COUNT(*) FROM device_telemetry;" | tr -d ' ')
    echo -e "${GREEN}✓${NC} $devices devices, $telemetry telemetry records"
else
    echo -e "${RED}✗${NC} Not initialized"
fi

# MySQL
echo -n "MySQL:      "
if docker exec dataaccess_mysql mysql -u root -pmysql123 example_db -e "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1; then
    devices=$(docker exec dataaccess_mysql mysql -u root -pmysql123 example_db -sN -e "SELECT COUNT(*) FROM devices;" 2>/dev/null)
    telemetry=$(docker exec dataaccess_mysql mysql -u root -pmysql123 example_db -sN -e "SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null)
    echo -e "${GREEN}✓${NC} $devices devices, $telemetry telemetry records"
else
    echo -e "${RED}✗${NC} Not initialized"
fi

# MariaDB
echo -n "MariaDB:    "
if docker exec dataaccess_mariadb mariadb -u root -pmariadb123 example_db -e "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1; then
    devices=$(docker exec dataaccess_mariadb mariadb -u root -pmariadb123 example_db -sN -e "SELECT COUNT(*) FROM devices;" 2>/dev/null)
    telemetry=$(docker exec dataaccess_mariadb mariadb -u root -pmariadb123 example_db -sN -e "SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null)
    echo -e "${GREEN}✓${NC} $devices devices, $telemetry telemetry records"
else
    echo -e "${RED}✗${NC} Not initialized"
fi

# SQL Server
echo -n "SQL Server: "
if docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -d example_db -Q "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1; then
    devices=$(docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -d example_db -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM devices;" 2>/dev/null | tr -d ' \r')
    telemetry=$(docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -d example_db -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null | tr -d ' \r')
    echo -e "${GREEN}✓${NC} $devices devices, $telemetry telemetry records"
else
    echo -e "${RED}✗${NC} Not initialized - Fixing..."
    ./scripts/fix-sqlserver.sh > /dev/null 2>&1
fi

# SQLite
echo -n "SQLite:     "
if [ -f "DataAccess.Example.Api/example.db" ]; then
    devices=$(sqlite3 DataAccess.Example.Api/example.db "SELECT COUNT(*) FROM devices;" 2>/dev/null)
    telemetry=$(sqlite3 DataAccess.Example.Api/example.db "SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null)
    echo -e "${GREEN}✓${NC} $devices devices, $telemetry telemetry records"
else
    echo -e "${RED}✗${NC} Not initialized"
fi
