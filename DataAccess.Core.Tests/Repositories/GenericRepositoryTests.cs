using System.Data.Common;
using DataAccess.Core.Abstractions;
using DataAccess.Core.Entities;
using DataAccess.Core.Repositories;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace DataAccess.Core.Tests.Repositories;

public class TestEntity : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class GenericRepositoryTests
{
    private readonly Mock<DbConnection> _mockConnection;
    private readonly Mock<DbTransaction> _mockTransaction;
    private readonly Mock<IDbProvider> _mockProvider;
    private readonly Mock<ISqlDialect> _mockDialect;
    private readonly Mock<ILogger<GenericRepository<TestEntity, int>>> _mockLogger;
    private readonly GenericRepository<TestEntity, int> _repository;

    public GenericRepositoryTests()
    {
        _mockConnection = new Mock<DbConnection>();
        _mockTransaction = new Mock<DbTransaction>();
        _mockProvider = new Mock<IDbProvider>();
        _mockDialect = new Mock<ISqlDialect>();
        _mockLogger = new Mock<ILogger<GenericRepository<TestEntity, int>>>();

        _mockProvider.Setup(p => p.Dialect).Returns(_mockDialect.Object);
        _mockProvider.Setup(p => p.ProviderName).Returns("Test");
        _mockDialect.Setup(d => d.QuoteIdentifier(It.IsAny<string>()))
            .Returns<string>(s => $"\"{s}\"");

        _repository = new GenericRepository<TestEntity, int>(
            _mockConnection.Object,
            _mockTransaction.Object,
            _mockProvider.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_Should_Initialize_Properties()
    {
        // Assert
        _repository.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_Should_Throw_When_Connection_Is_Null()
    {
        // Act & Assert
        var act = () => new GenericRepository<TestEntity, int>(
            null!,
            _mockTransaction.Object,
            _mockProvider.Object,
            _mockLogger.Object);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("connection");
    }

    [Fact]
    public void Constructor_Should_Throw_When_Provider_Is_Null()
    {
        // Act & Assert
        var act = () => new GenericRepository<TestEntity, int>(
            _mockConnection.Object,
            _mockTransaction.Object,
            null!,
            _mockLogger.Object);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("dbProvider");
    }

    [Fact]
    public void Constructor_Should_Throw_When_Logger_Is_Null()
    {
        // Act & Assert
        var act = () => new GenericRepository<TestEntity, int>(
            _mockConnection.Object,
            _mockTransaction.Object,
            _mockProvider.Object,
            null!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }
}
