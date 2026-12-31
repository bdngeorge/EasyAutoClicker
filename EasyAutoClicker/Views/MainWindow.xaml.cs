using EasyAutoClicker.Interop;
using EasyAutoClicker.Services;
using EasyAutoClicker.Views.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using WinRT.Interop;
using static EasyAutoClicker.Interop.Win32Api;

namespace EasyAutoClicker.Views;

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

        _windowSizeHelper.ResizeWindow(this, 440, 560);

        AppWindow.SetIcon("Assets/TitleBarLogo-size-32.ico");

        var titleBar = AppWindow.TitleBar;
        var ink = ((SolidColorBrush)Application.Current.Resources["InkBrush"]).Color;
        var denim = ((SolidColorBrush)Application.Current.Resources["DenimBrush"]).Color;
        titleBar.BackgroundColor = titleBar.InactiveBackgroundColor = ink;
        titleBar.ButtonBackgroundColor = titleBar.ButtonInactiveBackgroundColor = ink;
        titleBar.ForegroundColor = titleBar.ButtonForegroundColor = denim;

        var mainPage = App.Services?.GetRequiredService<MainPage>();
        MainFrame.Content = mainPage;

        // Never leave a button or key held down after the window is gone.
        Closed += (_, _) => App.ReleaseHeldInputs();
    }

    private void ClickerTab_Click(object sender, RoutedEventArgs e) =>
        MainFrame.Content = App.Services?.GetRequiredService<MainPage>();

    private void RecordTab_Click(object sender, RoutedEventArgs e) =>
        MainFrame.Content = App.Services?.GetRequiredService<RecordAndPlaybackPage>();

    /// <summary>
    /// Locked while a page is busy, so its stop button and hotkey stay reachable.
    /// </summary>
    internal void SetTabsEnabled(bool enabled) => ClickerTab.IsEnabled = RecordTab.IsEnabled = enabled;

    /// <summary>
    /// True when a screen point is on this window. The app never presses the mouse there,
    /// or it would press its own stop button.
    /// </summary>
    internal bool Covers(int x, int y)
    {
        var position = AppWindow.Position;
        var size = AppWindow.Size;
        return x >= position.X && x < position.X + size.Width
            && y >= position.Y && y < position.Y + size.Height;
    }

    internal void MakeWindowTopmost()
    {
        _hwnd = WindowNative.GetWindowHandle(this);
        SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    internal void RegisterHotKeys()
    {
        HotkeyWatcher.Initialize(key =>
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
