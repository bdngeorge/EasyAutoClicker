using EasyAutoClicker.Core;
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using static EasyAutoClicker.Interop.Win32Api;

namespace EasyAutoClicker.Services;

public interface IInputSimulationService
{
    /// <summary>
    /// Simulates a mouse click at the current or given mouse position.
    /// </summary>
    /// <param name="input">The input object.</param>
    Task SimulateMouseClickAsync(InputEvent input);

    /// <summary>
    /// Sends one mouse button or wheel event immediately.
    /// </summary>
    /// <param name="input">The input object.</param>
    void SendMouse(InputEvent input);

    /// <summary>
    /// Simulates a key press for the given key code.
    /// </summary>
    /// <param name="input">The input object.</param>
    void SimulateKeyPress(InputEvent input);
}

public sealed partial class InputSimulationService : IInputSimulationService
{
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    public async Task SimulateMouseClickAsync(InputEvent input)
    {
        await Task.Delay(5);
        SendMouse(input);
    }

    public void SendMouse(InputEvent input)
    {
        var (flags, data) = InputRules.GetMouseData(input);

        if (input.X.HasValue && input.Y.HasValue) 
            SetCursorPos(input.X.Value, input.Y.Value);
        

        var newInput = new INPUT
        {
            type = (uint)InputTypes.Mouse,
            u = new InputUnion
            {
                mi = new MOUSEINPUT
                {
                    dx = 0,
                    dy = 0,
                    mouseData = data,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };

        SendInput(1, [newInput], Marshal.SizeOf<INPUT>());
    }

    public void SimulateKeyPress(InputEvent input)
    {
        if (input.Key == null) return;

        uint keyFlags = input.Action == InputActions.KeyUp ? KEYEVENTF_KEYUP : 0;
        if (input.Extended)
            keyFlags |= KEYEVENTF_EXTENDEDKEY;

        var keyInput = new INPUT
        {
            type = (uint)InputTypes.Keyboard,
            u = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = (ushort)input.Key.Value,
                    wScan = 0,
                    dwFlags = keyFlags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };

        SendInput(1, [keyInput], Marshal.SizeOf<INPUT>());
    }
}
