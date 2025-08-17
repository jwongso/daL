using DataAccess.Core.Specifications;
using FluentAssertions;
using Xunit;

namespace DataAccess.Core.Tests.Unit;

public class SimpleRepositoryTests
{
    [Fact]
    public void Specification_Should_Generate_Correct_SQL()
    {
        // Arrange
        var spec = new TestSpecification("test");

        // Act
        var sql = spec.ToSql();
        var parameters = spec.GetParameters();

        // Assert
        sql.Should().Contain("@p0");
        parameters.Should().ContainKey("p0");
        parameters["p0"].Should().Be("test");
    }

    private class TestSpecification : BaseSpecification<object>
    {
        private readonly string _value;

        public TestSpecification(string value)
        {
            _value = value;
        }

        public override string ToSql(string? tableAlias = null)
        {
            var param = AddParameter(_value);
            return $"column = {param}";
        }
    }
}
