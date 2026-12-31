using System;

namespace EasyAutoClicker.Core;

public sealed class InputValues
{
    // Faster than this and the app struggles to react to Stop.
    public const int MinimumInterval = 10;

    /// <summary>
    /// Raises out-of-range typed values to ones the clicker can run with.
    /// </summary>
    public InputValues Normalize()
    {
        ClickInterval = Math.Max(MinimumInterval, ClickInterval);
        ClickIntervalMin = Math.Max(MinimumInterval, ClickIntervalMin);
        ClickIntervalMax = Math.Max(ClickIntervalMin, ClickIntervalMax);
        RepeatCount = Math.Max(1, RepeatCount);
        return this;
    }

    public int ClickInterval { get; set; } = 1000; // Default to 1000 milliseconds (1 second)
    public int ClickIntervalMin { get; set; } = 100; // Minimum interval in milliseconds
    public int ClickIntervalMax { get; set; } = 5000; // Maximum interval in milliseconds
    public int RepeatCount { get; set; } = 1; // Default to 1 click
    public (int, int) CursorPosition { get; set; } = (0, 0); // Default to current cursor position (0, 0)

    public InputActions MouseButton { get; set; } = InputActions.ClickLeftDown; // Default to left click
    public ClickTypes ClickType { get; set; } = ClickTypes.Single; // Default to single click
    public IntervalTypes IntervalType { get; set; } = IntervalTypes.Set; // Default to repeat
    public LoopTypes LoopTypes { get; set; } = LoopTypes.Count; // Default to count
    public PositionTypes PositionType { get; set; } = PositionTypes.Current; // Default to current position
}

public enum ClickTypes
{
    Single,
    Double,
    Hold
}

public enum IntervalTypes
{
    Set,
    Random
}

public enum LoopTypes
{
    Count,
    Infinite
}

public enum PositionTypes
{
    Current,
    Picked
}
