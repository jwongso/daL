using DataAccess.Core.Specifications;
using FluentAssertions;
using Xunit;

namespace DataAccess.Core.Tests.Unit;

public class SimpleUnitTests
{
    [Fact]
    public void BaseSpecification_Should_Track_Parameters()
    {
        // Arrange & Act
        var spec = new TestSpecification("value1", "value2");
        var sql = spec.ToSql();
        var parameters = spec.GetParameters();

        // Assert
        sql.Should().NotBeNullOrEmpty();
        parameters.Should().HaveCount(2);
        parameters.Values.Should().Contain("value1");
        parameters.Values.Should().Contain("value2");
    }

    [Theory]
    [InlineData("TestEntity", "test_entity")]
    [InlineData("UserAccount", "user_account")]
    [InlineData("DeviceTelemetry", "device_telemetry")]
    public void ConvertToSnakeCase_Should_Work_Correctly(string input, string expected)
    {
        // Act
        var result = ConvertToSnakeCase(input);

        // Assert
        result.Should().Be(expected);
    }

    private string ConvertToSnakeCase(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        var result = new System.Text.StringBuilder();
        for (int i = 0; i < input.Length; i++)
        {
            if (i > 0 && char.IsUpper(input[i]))
            {
                result.Append('_');
            }
            result.Append(char.ToLower(input[i]));
        }
        return result.ToString();
    }

    private class TestSpecification : BaseSpecification<object>
    {
        private readonly string _value1;
        private readonly string _value2;

        public TestSpecification(string value1, string value2)
        {
            _value1 = value1;
            _value2 = value2;
        }

        public override string ToSql(string? tableAlias = null)
        {
            var param1 = AddParameter(_value1);
            var param2 = AddParameter(_value2);
            return $"col1 = {param1} AND col2 = {param2}";
        }
    }
}
