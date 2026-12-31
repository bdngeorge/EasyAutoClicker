using System;

namespace EasyAutoClicker.Core;

/// <summary>
/// Recording and playback decisions that do not touch Windows or the UI.
/// </summary>
public static class InputRules
{
    private const int MinMoveDistance = 10;
    private const int MinMoveInterval = 16;
    private const uint MouseEventWheel = 0x0800;

    /// <summary>
    /// True when a mouse move is too soon after, or too close to, the last recorded move.
    /// </summary>
    public static bool IsRedundantMove(InputEvent lastMove, InputEvent move) =>
        move.Timestamp - lastMove.Timestamp < MinMoveInterval
        || (Math.Abs((move.X ?? 0) - (lastMove.X ?? 0)) < MinMoveDistance
            && Math.Abs((move.Y ?? 0) - (lastMove.Y ?? 0)) < MinMoveDistance);

    /// <summary>
    /// True when the playback checkboxes allow this event.
    /// </summary>
    public static bool ShouldPlay(InputEvent input, bool keyboard, bool mouseClick, bool mouseMove) =>
        input.Type == InputTypes.Keyboard ? keyboard
        : input.Action == InputActions.Move ? mouseMove
        : mouseClick;

    public static bool IsButtonDown(InputActions action) =>
        action is InputActions.ClickLeftDown or InputActions.ClickRightDown or InputActions.ClickMiddleDown;

    /// <summary>
    /// The SendInput flags and data for a mouse button or wheel event.
    /// </summary>
    public static (uint Flags, uint Data) GetMouseData(InputEvent input) => input.Action switch
    {
        InputActions.ClickLeftDown => (0x02u, 0u),
        InputActions.ClickLeftUp => (0x04u, 0u),
        InputActions.ClickRightDown => (0x08u, 0u),
        InputActions.ClickRightUp => (0x10u, 0u),
        InputActions.ClickMiddleDown => (0x20u, 0u),
        InputActions.ClickMiddleUp => (0x40u, 0u),
        // The wheel delta is signed; Windows takes the same bits as unsigned.
        InputActions.Scroll => (MouseEventWheel, unchecked((uint)(input.Delta ?? 0))),
        _ => throw new ArgumentOutOfRangeException(nameof(input), input.Action, null)
    };

    /// <summary>
    /// How long to wait before an event is due, measured from the start of the repetition
    /// so that late timers do not add up.
    /// </summary>
    public static int DelayUntilDue(int timestamp, double speed, int jitter, long elapsed) =>
        (int)Math.Max(0, (long)(timestamp / speed) + jitter - elapsed);
}
