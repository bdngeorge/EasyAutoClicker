using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static EasyAutoClicker.Services.Helpers.Win32ApiHelper;

namespace EasyAutoClicker.Core.Helpers;

/// <summary>
/// Watches key presses in every app without claiming the keys, so other programs still receive them.
/// </summary>
internal static class WindowsHotkeyHelper
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private static readonly HookProc _proc = HookCallback;
    private static readonly HashSet<int> _down = [];
    private static Action<int>? _onPressed;
    private static nint _hook;

    /// <summary>
    /// Calls <paramref name="onPressed"/> once per physical key press. Runs inside the hook, so it must return quickly.
    /// </summary>
    internal static void Initialize(Action<int> onPressed)
    {
        _onPressed = onPressed;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);

        if (_hook == nint.Zero)
            throw new InvalidOperationException("Failed to watch for hotkeys.");
    }

    private static nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0)
        {
            int key = Marshal.ReadInt32(lParam); // vkCode is the first field

            if (wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN)
            {
                // Holding a key repeats the key-down; only the first one counts.
                if (_down.Add(key))
                    _onPressed?.Invoke(key);
            }
            else
            {
                _down.Remove(key);
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }
}
