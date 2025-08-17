using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Common;
using DataAccess.Core.Abstractions;
using DataAccess.Core.Entities;
using DataAccess.Core.Repositories;
using DataAccess.Core.Specifications;
using DataAccess.Core.UnitOfWork;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace DataAccess.Core.Tests.Integration;

[Table("test_entities")]
public class TestEntity : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    [Column("is_active")]
    public bool IsActive { get; set; }
}

public class ActiveEntitiesSpecification : BaseSpecification<TestEntity>
{
    private readonly IDbProvider _provider;

    public ActiveEntitiesSpecification(IDbProvider provider = null!)
    {
        _provider = provider;
    }

    public override string ToSql(string? tableAlias = null)
    {
        var alias = string.IsNullOrEmpty(tableAlias) ? "" : $"{tableAlias}.";

        // Use the correct boolean value based on the provider
        var boolValue = _provider?.ProviderName switch
        {
            "SqlServer" => "1",
            "MySQL" => "1",
            "MariaDB" => "1",
            "SQLite" => "1",
            _ => "true"  // PostgreSQL and default
        };

        return $"{alias}is_active = {boolValue}";
    }
}

public class NameSpecification : BaseSpecification<TestEntity>
{
    private readonly string _name;

    public NameSpecification(string name)
    {
        _name = name;
    }

    public override string ToSql(string? tableAlias = null)
    {
        var alias = string.IsNullOrEmpty(tableAlias) ? "" : $"{tableAlias}.";
        var param = AddParameter(_name);
        return $"{alias}name = {param}";
    }
}

// Test classes for each provider
public class PostgreSqlRepositoryIntegrationTests : RepositoryIntegrationTests
{
    public PostgreSqlRepositoryIntegrationTests() : base(DatabaseProvider.PostgreSQL) { }
}

public class MySqlRepositoryIntegrationTests : RepositoryIntegrationTests
{
    public MySqlRepositoryIntegrationTests() : base(DatabaseProvider.MySQL) { }
}

public class SqlServerRepositoryIntegrationTests : RepositoryIntegrationTests
{
    public SqlServerRepositoryIntegrationTests() : base(DatabaseProvider.SqlServer) { }
}

public class MariaDbRepositoryIntegrationTests : RepositoryIntegrationTests
{
    public MariaDbRepositoryIntegrationTests() : base(DatabaseProvider.MariaDB) { }
}

public class SQLiteRepositoryIntegrationTests : RepositoryIntegrationTests
{
    public SQLiteRepositoryIntegrationTests() : base(DatabaseProvider.SQLite) { }
}

public abstract class RepositoryIntegrationTests : DatabaseIntegrationTestBase
{
    private readonly ServiceProvider _serviceProvider;

    protected RepositoryIntegrationTests(DatabaseProvider provider) : base(provider)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        _serviceProvider = services.BuildServiceProvider();
    }

    [Fact]
    public async Task AddAsync_Should_Insert_Entity()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        var entity = new TestEntity
        {
            Name = "Test Entity",
            Description = "Test Description",
            IsActive = true
        };

        // Act
        var result = await repository.AddAsync(entity);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Name.Should().Be("Test Entity");
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_Entity()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        var entity = new TestEntity
        {
            Name = "Test Entity",
            Description = "Test Description",
            IsActive = true
        };
        var created = await repository.AddAsync(entity);

        // Act
        var result = await repository.GetByIdAsync(created.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(created.Id);
        result.Name.Should().Be("Test Entity");
    }

    [Fact]
    public async Task UpdateAsync_Should_Update_Entity()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        var entity = new TestEntity
        {
            Name = "Original Name",
            Description = "Original Description",
            IsActive = true
        };
        var created = await repository.AddAsync(entity);

        // Act
        created.Name = "Updated Name";
        created.Description = "Updated Description";
        await repository.UpdateAsync(created);

        var updated = await repository.GetByIdAsync(created.Id);

        // Assert
        updated.Should().NotBeNull();
        updated!.Name.Should().Be("Updated Name");
        updated.Description.Should().Be("Updated Description");
        updated.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_Should_Remove_Entity()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        var entity = new TestEntity
        {
            Name = "To Delete",
            Description = "Will be deleted",
            IsActive = true
        };
        var created = await repository.AddAsync(entity);

        // Act
        await repository.DeleteAsync(created);
        var result = await repository.GetByIdAsync(created.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task FindAsync_With_Specification_Should_Return_Matching_Entities()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        await repository.AddAsync(new TestEntity { Name = "Active 1", IsActive = true });
        await repository.AddAsync(new TestEntity { Name = "Active 2", IsActive = true });
        await repository.AddAsync(new TestEntity { Name = "Inactive", IsActive = false });

        // Act - Pass the provider to the specification
        var specification = new ActiveEntitiesSpecification(Provider);
        var results = await repository.FindAsync(specification);

        // Assert
        results.Should().HaveCount(2);
        results.Should().AllSatisfy(e => e.IsActive.Should().BeTrue());
    }

    [Fact]
    public async Task GetPagedAsync_Should_Return_Paged_Results()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        // Add 10 entities
        for (int i = 1; i <= 10; i++)
        {
            await repository.AddAsync(new TestEntity
            {
                Name = $"Entity {i}",
                IsActive = true
            });
        }

        // Act
        var page1 = await repository.GetPagedAsync(1, 3);
        var page2 = await repository.GetPagedAsync(2, 3);

        // Assert
        page1.Items.Should().HaveCount(3);
        page1.TotalCount.Should().Be(10);
        page1.Page.Should().Be(1);
        page1.TotalPages.Should().Be(4);
        page1.HasNextPage.Should().BeTrue();
        page1.HasPreviousPage.Should().BeFalse();

        page2.Items.Should().HaveCount(3);
        page2.Page.Should().Be(2);
        page2.HasPreviousPage.Should().BeTrue();
    }

    [Fact]
    public async Task Transaction_Rollback_Should_Undo_Changes()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        var provider = services.BuildServiceProvider();
        var logger = provider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();

        // Start a transaction manually
        using var transaction = await Connection.BeginTransactionAsync();

        // Create repository with transaction
        var repository = new GenericRepository<TestEntity, int>(Connection, transaction, Provider, logger);

        // Act - Add entity within transaction
        var entity = await repository.AddAsync(new TestEntity
        {
            Name = "Should be rolled back",
            Description = "Test rollback",
            IsActive = true
        });

        // Verify it was added within transaction
        var found = await repository.GetByIdAsync(entity.Id);
        found.Should().NotBeNull();
        found!.Name.Should().Be("Should be rolled back");

        // Rollback the transaction
        await transaction.RollbackAsync();

        // Assert - Create new repository without transaction to check
        var checkRepository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);
        var afterRollback = await checkRepository.GetByIdAsync(entity.Id);
        afterRollback.Should().BeNull();
    }
}
