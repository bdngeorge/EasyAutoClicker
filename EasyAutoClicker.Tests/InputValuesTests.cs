using AwesomeAssertions;
using EasyAutoClicker.Core;
using Xunit;

namespace EasyAutoClicker.Tests;

public class InputValuesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Normalize_IntervalBelowMinimum_RaisesToMinimum(int typed)
    {
        // Arrange
        var values = new InputValues { ClickInterval = typed };

        // Act
        var result = values.Normalize();

        // Assert
        result.ClickInterval.Should().Be(InputValues.MinimumInterval);
    }

    [Fact]
    public void Normalize_RandomMinBelowMinimum_RaisesToMinimum()
    {
        // Arrange
        var values = new InputValues { ClickIntervalMin = -100 };

        // Act
        var result = values.Normalize();

        // Assert
        result.ClickIntervalMin.Should().Be(InputValues.MinimumInterval);
    }

    [Fact]
    public void Normalize_MaxBelowMin_RaisesMaxToMin()
    {
        // Arrange
        var values = new InputValues { ClickIntervalMin = 500, ClickIntervalMax = 100 };

        // Act
        var result = values.Normalize();

        // Assert
        result.ClickIntervalMax.Should().Be(500);
    }

    [Fact]
    public void Normalize_RepeatCountBelowOne_SetsOne()
    {
        // Arrange
        var values = new InputValues { RepeatCount = 0 };

        // Act
        var result = values.Normalize();

        // Assert
        result.RepeatCount.Should().Be(1);
    }

    [Fact]
    public void Normalize_ValidValues_LeavesThemUnchanged()
    {
        // Arrange
        var values = new InputValues { ClickInterval = 250, ClickIntervalMin = 20, ClickIntervalMax = 30, RepeatCount = 7 };

        // Act
        var result = values.Normalize();

        // Assert
        result.Should().BeEquivalentTo(new { ClickInterval = 250, ClickIntervalMin = 20, ClickIntervalMax = 30, RepeatCount = 7 });
    }
}
