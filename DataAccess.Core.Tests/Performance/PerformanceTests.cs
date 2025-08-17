using System.Diagnostics;
using DataAccess.Core.Repositories;
using DataAccess.Core.Tests.Integration;
using DataAccess.Core.Specifications;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using Xunit.Abstractions;

namespace DataAccess.Core.Tests.Performance;

public class PerformanceTests : DatabaseIntegrationTestBase
{
    private readonly ITestOutputHelper _output;
    private readonly ServiceProvider _serviceProvider;

    public PerformanceTests(ITestOutputHelper output) : base(DatabaseProvider.PostgreSQL)
    {
        _output = output;
        var services = new ServiceCollection();
        services.AddLogging();
        _serviceProvider = services.BuildServiceProvider();
    }

    [Fact]
    public async Task Bulk_Insert_Performance_Test()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        var entities = new List<TestEntity>();
        for (int i = 0; i < 1000; i++)
        {
            entities.Add(new TestEntity
            {
                Name = $"Entity {i}",
                Description = $"Description for entity {i}",
                IsActive = i % 2 == 0
            });
        }

        // Act - Execute inserts sequentially (PostgreSQL doesn't allow concurrent commands on same connection)
        var stopwatch = Stopwatch.StartNew();

        foreach (var entity in entities)
        {
            await repository.AddAsync(entity);
        }

        stopwatch.Stop();

        // Assert
        _output.WriteLine($"Inserted 1000 entities in {stopwatch.ElapsedMilliseconds}ms");
        _output.WriteLine($"Average: {stopwatch.ElapsedMilliseconds / 1000.0}ms per entity");

        stopwatch.ElapsedMilliseconds.Should().BeLessThan(30000); // Should complete in under 30 seconds
    }

    [Fact]
    public async Task Parallel_Insert_Performance_Test()
    {
        // Skip for databases that don't support parallel operations on same connection
        if (Provider.ProviderName == "PostgreSQL" || Provider.ProviderName == "SQLite")
        {
            _output.WriteLine($"Skipping parallel test for {Provider.ProviderName}");
            return;
        }

        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        var entities = new List<TestEntity>();
        for (int i = 0; i < 100; i++)
        {
            entities.Add(new TestEntity
            {
                Name = $"Entity {i}",
                Description = $"Description for entity {i}",
                IsActive = i % 2 == 0
            });
        }

        // Act - Execute inserts in parallel batches
        var stopwatch = Stopwatch.StartNew();

        // Process in batches to avoid overwhelming the connection
        var batchSize = 10;
        for (int i = 0; i < entities.Count; i += batchSize)
        {
            var batch = entities.Skip(i).Take(batchSize);
            var tasks = batch.Select(e => repository.AddAsync(e));
            await Task.WhenAll(tasks);
        }

        stopwatch.Stop();

        // Assert
        _output.WriteLine($"Inserted 100 entities in parallel batches in {stopwatch.ElapsedMilliseconds}ms");
        _output.WriteLine($"Average: {stopwatch.ElapsedMilliseconds / 100.0}ms per entity");

        stopwatch.ElapsedMilliseconds.Should().BeLessThan(10000); // Should complete in under 10 seconds
    }

    [Fact]
    public async Task Query_Performance_Test()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        // Insert test data
        for (int i = 0; i < 100; i++)
        {
            await repository.AddAsync(new TestEntity
            {
                Name = $"Entity {i}",
                IsActive = true
            });
        }

        // Act
        var stopwatch = Stopwatch.StartNew();
        for (int i = 0; i < 100; i++)
        {
            var specification = new NameSpecification($"Entity {i % 100}");
            await repository.FindSingleAsync(specification);
        }
        stopwatch.Stop();

        // Assert
        _output.WriteLine($"Executed 100 queries in {stopwatch.ElapsedMilliseconds}ms");
        _output.WriteLine($"Average: {stopwatch.ElapsedMilliseconds / 100.0}ms per query");

        stopwatch.ElapsedMilliseconds.Should().BeLessThan(5000); // Should complete in under 5 seconds
    }

    [Fact]
    public async Task Batch_Insert_Performance_Test()
    {
        // Arrange
        var logger = _serviceProvider.GetRequiredService<ILogger<GenericRepository<TestEntity, int>>>();
        var repository = new GenericRepository<TestEntity, int>(Connection, null, Provider, logger);

        var entities = new List<TestEntity>();
        for (int i = 0; i < 1000; i++)
        {
            entities.Add(new TestEntity
            {
                Name = $"Entity {i}",
                Description = $"Description for entity {i}",
                IsActive = i % 2 == 0
            });
        }

        // Act - Use AddRangeAsync if available
        var stopwatch = Stopwatch.StartNew();

        // Process in reasonable batches
        var batchSize = 100;
        for (int i = 0; i < entities.Count; i += batchSize)
        {
            var batch = entities.Skip(i).Take(batchSize).ToList();
            await repository.AddRangeAsync(batch);
        }

        stopwatch.Stop();

        // Assert
        _output.WriteLine($"Batch inserted 1000 entities in {stopwatch.ElapsedMilliseconds}ms");
        _output.WriteLine($"Average batch: {stopwatch.ElapsedMilliseconds / 10.0}ms per 100 entities");

        stopwatch.ElapsedMilliseconds.Should().BeLessThan(20000); // Should complete in under 20 seconds
    }
}

// Add the NameSpecification for the query test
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
