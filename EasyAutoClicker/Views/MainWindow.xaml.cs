using EasyAutoClicker.Core.Helpers;
using EasyAutoClicker.Services;
using EasyAutoClicker.Views.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using WinRT.Interop;
using static EasyAutoClicker.Services.Helpers.Win32ApiHelper;

namespace EasyAutoClicker;

public sealed partial class MainWindow : Window
{
    private readonly IWindowSizeService _windowSizeHelper;

    internal const int HOTKEY_ID_1 = 9000;
    internal const int HOTKEY_ID_2 = 9001;
    private const uint VK_F9 = 0x78; // 'F9' key
    private const uint VK_F10 = 0x79; // 'F10' key

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOACTIVATE = 0x0010;

    private IntPtr _hwnd; 

    public MainWindow(IWindowSizeService windowSizeHelper)
    {
        _windowSizeHelper = windowSizeHelper;

        InitializeComponent();

        _windowSizeHelper.ResizeWindow(this, 500, 725);

        AppWindow.SetIcon("Assets/TitleBarLogo-size-32.ico");

        var titleBar = AppWindow.TitleBar;
        titleBar.BackgroundColor = Colors.Black;
        titleBar.ForegroundColor = Colors.White;
        titleBar.ButtonBackgroundColor = Colors.Black;
        titleBar.ButtonForegroundColor = Colors.White;

        var mainPage = App.Services?.GetRequiredService<MainPage>();
        MainFrame.Content = mainPage;
    }

    internal void MakeWindowTopmost()
    {
        _hwnd = WindowNative.GetWindowHandle(this);
        SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    internal void RegisterHotKeys()
    {
        WindowsHotkeyHelper.Initialize(key =>
        {
            int? id = (uint)key switch
            {
                VK_F9 => HOTKEY_ID_1,
                VK_F10 => HOTKEY_ID_2,
                _ => null
            };

            // Leave the hook callback before doing any work.
            if (id is int hotkey)
                DispatcherQueue.TryEnqueue(() => OnHotKey(hotkey));
        });
    }

    private void OnHotKey(int id)
    {
        switch (MainFrame.Content)
        {
            case MainPage mainPage:
                mainPage.OnHotKey(id);
                break;
            case RecordAndPlaybackPage recordPage:
                recordPage.OnHotKey(id);
                break;
        }
    }
}
