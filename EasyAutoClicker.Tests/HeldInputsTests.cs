using AwesomeAssertions;
using EasyAutoClicker.Core;
using Xunit;

namespace EasyAutoClicker.Tests;

public class HeldInputsTests
{
    private readonly HeldInputs _sut = new();

    [Fact]
    public void Releases_KeyStillDown_ReturnsKeyUpWithExtendedFlag()
    {
        // Arrange
        _sut.Track(new InputEvent { Type = InputTypes.Keyboard, Action = InputActions.KeyDown, Key = 0x27, Extended = true });

        // Act
        var result = _sut.Releases();

        // Assert
        result.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Type = InputTypes.Keyboard, Action = InputActions.KeyUp, Key = 0x27u, Extended = true });
    }

    [Fact]
    public void Releases_ButtonStillDown_ReturnsButtonUpWithoutPosition()
    {
        // Arrange
        _sut.Track(new InputEvent { Type = InputTypes.Mouse, Action = InputActions.ClickLeftDown, X = 10, Y = 20 });

        // Act
        var result = _sut.Releases();

        // Assert
        result.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Type = InputTypes.Mouse, Action = InputActions.ClickLeftUp, X = (int?)null, Y = (int?)null });
    }

    [Fact]
    public void Releases_EverythingReleased_ReturnsEmpty()
    {
        // Arrange
        _sut.Track(new InputEvent { Type = InputTypes.Keyboard, Action = InputActions.KeyDown, Key = 0x10 });
        _sut.Track(new InputEvent { Type = InputTypes.Mouse, Action = InputActions.ClickRightDown });
        _sut.Track(new InputEvent { Type = InputTypes.Mouse, Action = InputActions.ClickRightUp });
        _sut.Track(new InputEvent { Type = InputTypes.Keyboard, Action = InputActions.KeyUp, Key = 0x10 });

        // Act
        var result = _sut.Releases();

        // Assert
        result.Should().BeEmpty();
    }
}
