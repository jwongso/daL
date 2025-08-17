# DataAccess Library
A database-agnostic data access library for .NET that provides a unified repository pattern and unit of work implementation across multiple SQL databases.

## Features
- Multi-Database Support: PostgreSQL, MySQL, MariaDB, SQL Server, and SQLite
- Repository Pattern: Generic repository with specification pattern support
- Unit of Work: Transaction management with automatic rollback on errors
- Performance Benchmarking: Built-in web dashboard for comparing database performance
- Type-Safe Queries: Dapper-based implementation with strong typing
- Flexible Configuration: Easy provider switching through configuration

## Architecture
```
DataAccess.Core/              # Core abstractions and patterns
├── Abstractions/             # IDbProvider, ISqlDialect interfaces
├── Repositories/             # Generic repository implementation
├── Specifications/           # Query specification pattern
└── UnitOfWork/              # Transaction management

DataAccess.{Provider}/        # Provider-specific implementations
├── {Provider}Provider.cs    # IDbProvider implementation
├── {Provider}Dialect.cs     # SQL dialect specifics
└── Extensions/              # DI registration extensions

DataAccess.Example.Api/       # Example API with benchmarking
├── Controllers/             # REST endpoints
├── Services/               # Benchmark service
└── wwwroot/               # Web UI for benchmarking
```
## Prerequisites
.NET 9.0 SDK
Docker and Docker Compose (for database containers)
Make (optional, for convenience scripts)

## Quick Start
1. Start Database Containers
bash
### Start all database containers
`docker-compose up -d`

### Verify containers are running
`docker ps`
2. Configure Connection Strings
Update appsettings.json:
```json
{
  "Database": {
    "Provider": "PostgreSQL",
    "ConnectionStrings": {
      "PostgreSQL": "Host=localhost;Port=5432;Database=example_db;Username=postgres;Password=postgres123",
      "MySQL": "Server=localhost;Port=3306;Database=example_db;Uid=root;Pwd=mysql123;",
      "MariaDB": "Server=localhost;Port=3307;Database=example_db;Uid=root;Pwd=mariadb123;",
      "SqlServer": "Server=localhost,1433;Database=master;User Id=sa;Password=SqlServer123!;TrustServerCertificate=True",
      "SQLite": "Data Source=example.db"
    }
  }
}
```
3. Run the Application
```bash
# Using Make
make run

# Or directly with .NET CLI
cd DataAccess.Example.Api
dotnet run
```
Access the benchmark dashboard at http://localhost:5000

## Usage
### Basic Repository Pattern
```csharp
// Register in DI
services.AddDataAccess(configuration);

// Use in your service
public class DeviceService
{
    private readonly IRepository<Device, int> _repository;
    private readonly IUnitOfWork _unitOfWork;

    public async Task<Device> CreateDeviceAsync(Device device)
    {
        _unitOfWork.Begin();
        try
        {
            var created = await _repository.AddAsync(device);
            _unitOfWork.Commit();
            return created;
        }
        catch
        {
            _unitOfWork.Rollback();
            throw;
        }
    }
}
```
### Using Specifications
```csharp
// Define a specification
public class ActiveDevicesSpec : BaseSpecification<Device>
{
    public ActiveDevicesSpec() : base(d => d.IsActive)
    {
        AddOrderBy(d => d.CreatedAt);
    }
}

// Use it
var activeDevices = await _repository.FindAsync(new ActiveDevicesSpec());
```
### Switching Providers
Simply change the provider in configuration:
```json
{
  "Database": {
    "Provider": "MySQL"  // Switch from PostgreSQL to MySQL
  }
}
```

## Benchmarking
The included benchmark suite tests common database operations across all supported providers:

- Insert Performance: Bulk insert operations
- Query Performance: Various read patterns
- Update Performance: Batch updates
- Complex Queries: Aggregations and joins
- Delete Performance: Bulk deletions

### Running Benchmarks
Navigate to http://localhost:5000 and click "Run Benchmark" to test all databases with configurable record counts.

## Available Make Commands
```bash
make build          # Build the solution
make test           # Run all tests
make start-dbs      # Start database containers
make stop-dbs       # Stop database containers
make run-postgres   # Run with PostgreSQL
make run-mysql      # Run with MySQL
make run-sqlserver  # Run with SQL Server
make run-mariadb    # Run with MariaDB
make run-sqlite     # Run with SQLite
```

## Project Structure
|Component | Description |
-------------------------
|DataAccess.Core | Core interfaces and base implementations |
| DataAccess.{Provider} | Database-specific implementations |
| DataAccess.Core.Tests | Unit and integration tests |
| DataAccess.Example.Api | Sample API with benchmark dashboard |

## Testing
```bash
# Run all tests
dotnet test

# Run specific test categories
dotnet test --filter "Category=Unit"
dotnet test --filter "Category=Integration"
dotnet test --filter "Category=Performance"
```
