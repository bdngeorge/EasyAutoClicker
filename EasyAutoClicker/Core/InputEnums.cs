namespace EasyAutoClicker.Core;

public enum InputTypes
{
    Mouse,
    Keyboard
}

public enum InputActions
{
    None, // used to null check
    ClickLeftDown,
    ClickLeftUp,
    ClickRightDown,
    ClickRightUp,
    ClickMiddleDown,
    ClickMiddleUp,
    Move,
    Scroll, 
    KeyDown,
    KeyUp
}
