using System.Collections.Generic;
using System.Linq;

namespace EasyAutoClicker.Core;

/// <summary>
/// Remembers which keys and buttons playback has pressed, so they can be released when it stops.
/// </summary>
public sealed class HeldInputs
{
    private readonly Dictionary<(InputActions, uint?), InputEvent> _releases = [];

    public void Track(InputEvent input)
    {
        switch (input.Action)
        {
            case InputActions.KeyDown:
                _releases[(InputActions.KeyUp, input.Key)] = new InputEvent
                {
                    Type = InputTypes.Keyboard,
                    Action = InputActions.KeyUp,
                    Key = input.Key,
                    Extended = input.Extended
                };
                break;
            case InputActions.ClickLeftDown:
            case InputActions.ClickRightDown:
            case InputActions.ClickMiddleDown:
                // No position: release wherever the cursor is.
                var up = InputEvent.GetFlippedMouseInput(input).Action;
                _releases[(up, null)] = new InputEvent { Type = InputTypes.Mouse, Action = up };
                break;
            default:
                _releases.Remove((input.Action, input.Key));
                break;
        }
    }

    /// <summary>
    /// The events that release everything still held.
    /// </summary>
    public List<InputEvent> Releases() => _releases.Values.ToList();
}
