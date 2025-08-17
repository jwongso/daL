.PHONY: build clean test start-dbs stop-dbs run-postgres run-mysql run-sqlserver run-mariadb run-sqlite test-all init-all init-postgres init-mysql init-mariadb init-sqlserver init-sqlite reset-dbs check-dbs fix-sqlserver quick-init test-connections test-all test-unit test-integration test-performance test-coverage

# Build all projects
build:
	@echo "Building solution..."
	@dotnet build

# Clean all projects
clean:
	@echo "Cleaning solution..."
	@dotnet clean
	@rm -rf */bin */obj

# Run tests
test:
	@echo "Running tests..."
	@dotnet test

# Docker commands
start-dbs:
	@echo "Starting all database containers..."
	@docker-compose up -d
	@echo "Waiting for databases to be ready..."
	@sleep 15

stop-dbs:
	@echo "Stopping all database containers..."
	@docker-compose down

clean-dbs:
	@echo "Removing all database containers and volumes..."
	@docker-compose down -v

# Run with specific providers
run-postgres: start-dbs
	@./scripts/run.sh PostgreSQL

run-mysql: start-dbs
	@./scripts/run.sh MySQL

run-sqlserver: start-dbs
	@./scripts/run.sh SqlServer

run-mariadb: start-dbs
	@./scripts/run.sh MariaDB

run-sqlite:
	@./scripts/run.sh SQLite

# Quick test with current provider
run:
	@cd DataAccess.Example.Api && dotnet run

# Watch mode for development
watch:
	@cd DataAccess.Example.Api && dotnet watch run

# Initialize all databases
init-all:
	@echo "Initializing all databases..."
	@./scripts/init-all-dbs.sh

# Initialize specific databases
init-postgres:
	@echo "PostgreSQL initializes automatically on container start"
	@docker-compose up -d postgres

init-mysql:
	@echo "MySQL initializes automatically on container start"
	@docker-compose up -d mysql

init-mariadb:
	@echo "MariaDB initializes automatically on container start"
	@docker-compose up -d mariadb

init-sqlserver:
	@echo "Initializing SQL Server..."
	@docker-compose up -d sqlserver
	@sleep 10
	@./scripts/init-sqlserver.sh

init-sqlite:
	@echo "Initializing SQLite..."
	@./scripts/init-sqlite.sh

# Reset databases (remove all data and reinitialize)
reset-dbs:
	@echo "Resetting all databases..."
	@docker-compose down -v
	@rm -f DataAccess.Example.Api/example.db
	@docker-compose up -d
	@sleep 15
	@./scripts/init-sqlserver.sh
	@./scripts/init-sqlite.sh
	@echo "All databases reset and initialized!"

check-dbs:
	@./scripts/check-status.sh

# Fix SQL Server
fix-sqlserver:
	@./scripts/fix-sqlserver.sh

# Quick initialization
quick-init:
	@./scripts/quick-init.sh

# Test connection to all databases
test-connections:
	@echo "Testing database connections..."
	@docker exec dataaccess_postgres pg_isready -U postgres && echo "PostgreSQL: OK" || echo "PostgreSQL: FAILED"
	@docker exec dataaccess_mysql mysqladmin ping -h localhost --silent && echo "MySQL: OK" || echo "MySQL: FAILED"
	@docker exec dataaccess_mariadb mariadb -u root -pmariadb123 -e "SELECT 1" > /dev/null 2>&1 && echo "MariaDB: OK" || echo "MariaDB: FAILED"
	@docker exec dataaccess_sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "SqlServer123!" -Q "SELECT 1" > /dev/null 2>&1 && echo "SQL Server: OK" || echo "SQL Server: FAILED"
	@test -f DataAccess.Example.Api/example.db && echo "SQLite: OK" || echo "SQLite: FAILED"

# Run all tests
test-all:
	@echo "Running all tests..."
	@dotnet test --logger "console;verbosity=detailed"

# Run unit tests only
test-unit:
	@echo "Running unit tests..."
	@dotnet test --filter "FullyQualifiedName~DataAccess.Core.Tests.Specifications|FullyQualifiedName~DataAccess.Core.Tests.Repositories"

# Run integration tests
test-integration:
	@echo "Running integration tests..."
	@dotnet test --filter "FullyQualifiedName~DataAccess.Core.Tests.Integration"

# Run performance tests
test-performance:
	@echo "Running performance tests..."
	@dotnet test --filter "FullyQualifiedName~DataAccess.Core.Tests.Performance"

# Run tests with coverage
test-coverage:
	@echo "Running tests with coverage..."
	@dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
