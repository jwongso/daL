#!/bin/bash

GREEN='\033[0;32m'
BLUE='\033[0;34m'
YELLOW='\033[0;33m'
RED='\033[0;31m'
NC='\033[0m'

echo -e "${BLUE}=== Medical Devices Database Initialization Script ===${NC}\n"

# Function to wait for a service to be ready
wait_for_service() {
    local service=$1
    local max_attempts=60
    local attempt=1

    echo -e "${YELLOW}Waiting for $service to be ready...${NC}"

    while [ $attempt -le $max_attempts ]; do
        case $service in
            postgres)
                docker exec dataaccess_postgres pg_isready -U postgres > /dev/null 2>&1
                ;;
            mysql)
                docker exec dataaccess_mysql mysqladmin ping -h localhost --silent > /dev/null 2>&1
                ;;
            mariadb)
                # Try both root and mariadb user
                if docker exec dataaccess_mariadb mariadb -u root -pmariadb123 -e "SELECT 1" > /dev/null 2>&1; then
                    echo -e "${GREEN}✓ $service is ready${NC}"
                    return 0
                fi
                ;;
            sqlserver)
                docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -Q "SELECT 1" > /dev/null 2>&1
                ;;
        esac

        if [ $? -eq 0 ]; then
            echo -e "${GREEN}✓ $service is ready${NC}"
            return 0
        fi

        echo -n "."
        sleep 2
        attempt=$((attempt + 1))
    done

    echo -e "\n${RED}✗ $service failed to start${NC}"
    return 1
}

# Start Docker containers
echo -e "${YELLOW}Starting Docker containers...${NC}"
docker-compose up -d

# Wait for each service
wait_for_service postgres
wait_for_service mysql
wait_for_service mariadb
wait_for_service sqlserver

echo ""

# Check PostgreSQL
echo -e "${BLUE}Checking PostgreSQL...${NC}"
docker exec dataaccess_postgres psql -U postgres -d example_db -c "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1
if [ $? -eq 0 ]; then
    devices=$(docker exec dataaccess_postgres psql -U postgres -d example_db -t -c "SELECT COUNT(*) FROM devices;" | tr -d ' ')
    telemetry=$(docker exec dataaccess_postgres psql -U postgres -d example_db -t -c "SELECT COUNT(*) FROM device_telemetry;" | tr -d ' ')
    echo -e "${GREEN}✓ PostgreSQL initialized with $devices devices, $telemetry telemetry records${NC}"
else
    echo -e "${YELLOW}⚠ PostgreSQL needs initialization - running init script${NC}"
    docker exec dataaccess_postgres psql -U postgres -c "CREATE DATABASE example_db;" 2>/dev/null
    docker exec -i dataaccess_postgres psql -U postgres -d example_db < database/postgres/init.sql
    echo -e "${GREEN}✓ PostgreSQL initialized${NC}"
fi

# Check MySQL
echo -e "\n${BLUE}Checking MySQL...${NC}"
docker exec dataaccess_mysql mysql -u root -pmysql123 example_db -e "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1
if [ $? -eq 0 ]; then
    devices=$(docker exec dataaccess_mysql mysql -u root -pmysql123 example_db -sN -e "SELECT COUNT(*) FROM devices;")
    telemetry=$(docker exec dataaccess_mysql mysql -u root -pmysql123 example_db -sN -e "SELECT COUNT(*) FROM device_telemetry;")
    echo -e "${GREEN}✓ MySQL initialized with $devices devices, $telemetry telemetry records${NC}"
else
    echo -e "${YELLOW}⚠ MySQL needs initialization - running init script${NC}"
    docker exec -i dataaccess_mysql mysql -u root -pmysql123 example_db < database/mysql/init.sql
    echo -e "${GREEN}✓ MySQL initialized${NC}"
fi

# Check MariaDB
echo -e "\n${BLUE}Checking MariaDB...${NC}"
docker exec dataaccess_mariadb mariadb -u root -pmariadb123 example_db -e "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1
if [ $? -eq 0 ]; then
    devices=$(docker exec dataaccess_mariadb mariadb -u root -pmariadb123 example_db -sN -e "SELECT COUNT(*) FROM devices;")
    telemetry=$(docker exec dataaccess_mariadb mariadb -u root -pmariadb123 example_db -sN -e "SELECT COUNT(*) FROM device_telemetry;")
    echo -e "${GREEN}✓ MariaDB initialized with $devices devices, $telemetry telemetry records${NC}"
else
    echo -e "${YELLOW}⚠ MariaDB needs initialization - running init script${NC}"
    docker exec -i dataaccess_mariadb mariadb -u root -pmariadb123 example_db < database/mariadb/init.sql
    echo -e "${GREEN}✓ MariaDB initialized${NC}"
fi

# Initialize SQL Server
echo -e "\n${BLUE}Checking SQL Server...${NC}"
docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -d example_db -Q "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1
if [ $? -eq 0 ]; then
    devices=$(docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -d example_db -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM devices;" | tr -d ' \r')
    telemetry=$(docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -d example_db -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM device_telemetry;" | tr -d ' \r')
    echo -e "${GREEN}✓ SQL Server initialized with $devices devices, $telemetry telemetry records${NC}"
else
    echo -e "${YELLOW}⚠ SQL Server needs initialization${NC}"
    ./scripts/fix-sqlserver.sh
fi

# Initialize SQLite
echo -e "\n${BLUE}Checking SQLite...${NC}"
if [ -f "DataAccess.Example.Api/example.db" ]; then
    if sqlite3 DataAccess.Example.Api/example.db "SELECT COUNT(*) FROM devices;" > /dev/null 2>&1; then
        devices=$(sqlite3 DataAccess.Example.Api/example.db "SELECT COUNT(*) FROM devices;" 2>/dev/null)
        telemetry=$(sqlite3 DataAccess.Example.Api/example.db "SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null)
        echo -e "${GREEN}✓ SQLite already initialized with $devices devices, $telemetry telemetry records${NC}"
    else
        ./scripts/init-sqlite.sh
    fi
else
    ./scripts/init-sqlite.sh
fi

echo -e "\n${GREEN}=== All databases initialized! ===${NC}"

# Show summary
echo -e "\n${BLUE}Medical Devices Database Status Summary:${NC}"
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
printf "%-12s  %-8s  %-12s\n" "Database" "Devices" "Telemetry"
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"

for db in PostgreSQL MySQL MariaDB SQLite; do
    case $db in
        PostgreSQL)
            devices=$(docker exec dataaccess_postgres psql -U postgres -d example_db -t -c "SELECT COUNT(*) FROM devices;" 2>/dev/null | tr -d ' ')
            telemetry=$(docker exec dataaccess_postgres psql -U postgres -d example_db -t -c "SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null | tr -d ' ')
            ;;
        MySQL)
            devices=$(docker exec dataaccess_mysql mysql -u root -pmysql123 example_db -sN -e "SELECT COUNT(*) FROM devices;" 2>/dev/null)
            telemetry=$(docker exec dataaccess_mysql mysql -u root -pmysql123 example_db -sN -e "SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null)
            ;;
        MariaDB)
            devices=$(docker exec dataaccess_mariadb mariadb -u root -pmariadb123 example_db -sN -e "SELECT COUNT(*) FROM devices;" 2>/dev/null)
            telemetry=$(docker exec dataaccess_mariadb mariadb -u root -pmariadb123 example_db -sN -e "SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null)
            ;;
        SQLite)
            devices=$(sqlite3 DataAccess.Example.Api/example.db "SELECT COUNT(*) FROM devices;" 2>/dev/null)
            telemetry=$(sqlite3 DataAccess.Example.Api/example.db "SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null)
            ;;
    esac

    if [ -n "$devices" ] && [ -n "$telemetry" ]; then
        printf "%-12s  ${GREEN}✓${NC} %-6s  ${GREEN}✓${NC} %-10s\n" "$db" "$devices" "$telemetry"
    else
        printf "%-12s  ${RED}✗${NC} %-6s  ${RED}✗${NC} %-10s\n" "$db" "N/A" "N/A"
    fi
done

# SQL Server special case
devices=$(docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -d example_db -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM devices;" 2>/dev/null | tr -d ' \r')
telemetry=$(docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -d example_db -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM device_telemetry;" 2>/dev/null | tr -d ' \r')

if [ -n "$devices" ] && [ -n "$telemetry" ]; then
    printf "%-12s  ${GREEN}✓${NC} %-6s  ${GREEN}✓${NC} %-10s\n" "SQL Server" "$devices" "$telemetry"
else
    printf "%-12s  ${RED}✗${NC} %-6s  ${RED}✗${NC} %-10s\n" "SQL Server" "N/A" "N/A"
fi

echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"

# Display sample device IDs
echo -e "\n${BLUE}Sample Device IDs:${NC}"
echo "• DEV-BR-001-A7F3 (John Smith)"
echo "• DEV-BR-002-B8G4 (Jane Doe)"
echo "• DEV-BR-003-C9H5 (Bob Johnson - Inactive)"

echo -e "\n${BLUE}API Endpoints:${NC}"
echo "• GET  /api/devices                     - List all devices"
echo "• GET  /api/devices?activeOnly=true     - List active devices"
echo "• GET  /api/devices/{deviceId}          - Get device details"
echo "• GET  /api/devices/{deviceId}/telemetry - Get telemetry data"
echo "• POST /api/devices/{deviceId}/telemetry - Add telemetry data"
