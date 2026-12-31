using System;
using AwesomeAssertions;
using EasyAutoClicker.Core;
using Xunit;

namespace EasyAutoClicker.Tests;

public class InputRulesTests
{
    private static InputEvent Move(int timestamp, int x, int y) =>
        new() { Type = InputTypes.Mouse, Action = InputActions.Move, Timestamp = timestamp, X = x, Y = y };

    [Fact]
    public void IsRedundantMove_TooSoonAfterLastMove_ReturnsTrue()
    {
        // Arrange
        var last = Move(100, 0, 0);
        var move = Move(115, 500, 500);

        // Act
        var result = InputRules.IsRedundantMove(last, move);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsRedundantMove_TooCloseToLastMove_ReturnsTrue()
    {
        // Arrange
        var last = Move(100, 50, 50);
        var move = Move(500, 59, 41);

        // Act
        var result = InputRules.IsRedundantMove(last, move);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsRedundantMove_FarAndLateEnough_ReturnsFalse()
    {
        // Arrange
        var last = Move(100, 50, 50);
        var move = Move(116, 60, 50);

        // Act
        var result = InputRules.IsRedundantMove(last, move);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ShouldPlay_KeyboardUnchecked_SkipsKey()
    {
        // Arrange
        var key = new InputEvent { Type = InputTypes.Keyboard, Action = InputActions.KeyDown };

        // Act
        var result = InputRules.ShouldPlay(key, keyboard: false, mouseClick: true, mouseMove: true);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(InputActions.ClickLeftDown)]
    [InlineData(InputActions.Scroll)]
    public void ShouldPlay_MouseClickUnchecked_SkipsClickAndScroll(InputActions action)
    {
        // Arrange
        var input = new InputEvent { Type = InputTypes.Mouse, Action = action };

        // Act
        var result = InputRules.ShouldPlay(input, keyboard: true, mouseClick: false, mouseMove: true);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ShouldPlay_MouseMoveUnchecked_SkipsMove()
    {
        // Arrange
        var move = Move(0, 0, 0);

        // Act
        var result = InputRules.ShouldPlay(move, keyboard: true, mouseClick: true, mouseMove: false);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void GetMouseData_Scroll_ReturnsWheelFlagAndDelta()
    {
        // Arrange
        var scroll = new InputEvent { Action = InputActions.Scroll, Delta = -120 };

        // Act
        var result = InputRules.GetMouseData(scroll);

        // Assert
        result.Should().Be((0x0800u, unchecked((uint)-120)));
    }

    [Theory]
    [InlineData(InputActions.ClickLeftDown, 0x02u)]
    [InlineData(InputActions.ClickLeftUp, 0x04u)]
    [InlineData(InputActions.ClickRightDown, 0x08u)]
    [InlineData(InputActions.ClickRightUp, 0x10u)]
    [InlineData(InputActions.ClickMiddleDown, 0x20u)]
    [InlineData(InputActions.ClickMiddleUp, 0x40u)]
    public void GetMouseData_Button_ReturnsItsFlag(InputActions action, uint flag)
    {
        // Arrange
        var click = new InputEvent { Action = action };

        // Act
        var result = InputRules.GetMouseData(click);

        // Assert
        result.Should().Be((flag, 0u));
    }

    [Fact]
    public void GetMouseData_Move_Throws()
    {
        // Arrange
        var move = Move(0, 0, 0);

        // Act
        var act = () => InputRules.GetMouseData(move);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void DelayUntilDue_RunningLate_ReturnsZero()
    {
        // Arrange
        const long elapsed = 150;

        // Act
        var result = InputRules.DelayUntilDue(timestamp: 100, speed: 1.0, jitter: 0, elapsed);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public void DelayUntilDue_WithSpeedAndJitter_SubtractsElapsed()
    {
        // Arrange
        const long elapsed = 300;

        // Act
        var result = InputRules.DelayUntilDue(timestamp: 1000, speed: 2.0, jitter: 40, elapsed);

        // Assert
        result.Should().Be(240);
    }

    [Theory]
    [InlineData(InputActions.ClickLeftDown)]
    [InlineData(InputActions.ClickRightDown)]
    [InlineData(InputActions.ClickMiddleDown)]
    public void IsButtonDown_PressAction_ReturnsTrue(InputActions action)
    {
        // Act
        var result = InputRules.IsButtonDown(action);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(InputActions.ClickLeftUp)]
    [InlineData(InputActions.ClickRightUp)]
    [InlineData(InputActions.ClickMiddleUp)]
    [InlineData(InputActions.Move)]
    [InlineData(InputActions.Scroll)]
    public void IsButtonDown_ReleaseMoveOrScroll_ReturnsFalse(InputActions action)
    {
        // Act
        var result = InputRules.IsButtonDown(action);

        // Assert
        result.Should().BeFalse();
    }
}
