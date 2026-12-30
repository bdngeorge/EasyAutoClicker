using EasyAutoClicker.Core;
using EasyAutoClicker.Core.Helpers;
using EasyAutoClicker.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Threading.Tasks;
using static EasyAutoClicker.Services.Helpers.Win32ApiHelper;

namespace EasyAutoClicker.Views.Pages;

/// <summary>
/// The main page of the application.
/// </summary>
public sealed partial class MainPage : Page
{
    private readonly IInputReaderService _inputReaderService;
    private readonly IInputSimulationService _clickHelper;
    private readonly IWindowSizeService _windowSizeHelper;

    private readonly DispatcherTimer _clickTimer = new();
    private readonly DispatcherTimer _cursorTimer = new();

    private const int DELAY = 200; // Delay in milliseconds for mouse events
    private int _count = 0;
    private InputValues _inputValues = new();
    private bool _isBusy = false;

    public MainPage(
        IInputReaderService inputReaderService, 
        IInputSimulationService clickHelper,
        IWindowSizeService windowSizeHelper)
    {
        _inputReaderService = inputReaderService;
        _clickHelper = clickHelper;
        _windowSizeHelper = windowSizeHelper;

        InitializeComponent();

        _clickTimer.Tick += ClickLoop;
    }

    internal void OnHotKey(int id)
    {
        if (id != MainWindow.HOTKEY_ID_1) return;

        // The button state is the truth, however clicking was started or ended.
        if (StopButton.IsEnabled)
            StopButton_Click(StopButton, new());
        else
            StartButton_Click(StartButton, new());
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        StartButton.IsEnabled = false;
        StopButton.IsEnabled = true;

        _inputValues = _inputReaderService.ReadMainPageInputs();

        _count = 0;

        // Setup timer
        _clickTimer.Interval = _inputValues.IntervalType == IntervalTypes.Set
            ? TimeSpan.FromMilliseconds(_inputValues.ClickInterval)
            : TimeSpan.FromMilliseconds(
                new Random((int)DateTime.Now.TimeOfDay.TotalMilliseconds).Next(_inputValues.ClickIntervalMin, _inputValues.ClickIntervalMax)
              );

        _clickTimer.Start();

        // Immediately perform the first click
        ClickLoop(null, null);
    }

    private void StopButton_Click(object sender, RoutedEventArgs e)
    {
        StartButton.IsEnabled = true;
        StopButton.IsEnabled = false;

        _clickTimer?.Stop();
    }

    private void RecordButton_Click(object sender, RoutedEventArgs e)
    {
        var recordAndPlaybackPage = App.Services?.GetRequiredService<RecordAndPlaybackPage>();
        var window = App.Services?.GetRequiredService<MainWindow>();

        _windowSizeHelper.ResizeWindow(window, 650, 330);

        if (window != null)
            window.MainFrame.Content = recordAndPlaybackPage;
    }

    private void SetCursorPosition_Click(object sender, RoutedEventArgs e)
    {
        _cursorTimer.Interval = TimeSpan.FromMilliseconds(50);
        _cursorTimer.Tick += GetMousePosLoop;
        _cursorTimer.Start();

        InputRecorderHelper.StartMouseHook(this);
    }

    private void GetMousePosLoop(object? sender, object? e)
    {
        if (GetCursorPos(out POINT point))
        {
            SetCursorXBox.Text = $"{point.X}";
            SetCursorYBox.Text = $"{point.Y}";
        }
    }

    internal void EndMousePosLoop(POINT point)
    {
        _cursorTimer.Stop();
        _cursorTimer.Tick -= GetMousePosLoop;

        SetCursorXBox.Text = $"{point.X}";
        SetCursorYBox.Text = $"{point.Y}";

        InputRecorderHelper.StopMouseHook();
    }

    private async void ClickLoop(object? sender, object? e)
    {
        // A short interval can tick again before the last click finished.
        if (_isBusy) return;
        _isBusy = true;

        if (_inputValues.LoopTypes == LoopTypes.Count) _count++;
        if (_inputValues.IntervalType == IntervalTypes.Random)
        {
            _clickTimer.Interval = TimeSpan.FromMilliseconds(
                new Random((int)DateTime.Now.TimeOfDay.TotalMilliseconds).Next(_inputValues.ClickIntervalMin, _inputValues.ClickIntervalMax)
            );
        }

        var input = new InputEvent
        {
            Action = _inputValues.MouseButton,
            X = _inputValues.PositionType == PositionTypes.Picked 
                ? _inputValues.CursorPosition.Item1 : null,
            Y = _inputValues.PositionType == PositionTypes.Picked 
                ? _inputValues.CursorPosition.Item2 : null,
        };

        await SendSingleClickAsync(input);

        if (_inputValues.ClickType == ClickTypes.Double)
        {
            await Task.Delay(DELAY);
            if (_clickTimer.IsEnabled)
                await SendSingleClickAsync(input);
        }

        _isBusy = false;

        if (_inputValues.LoopTypes == LoopTypes.Count && _count >= _inputValues.RepeatCount)
        {
            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;

            _clickTimer?.Stop();
            return;
        }
    }

    private async Task SendSingleClickAsync(InputEvent input)
    {
        await _clickHelper.SimulateMouseClickAsync(input);
        await _clickHelper.SimulateMouseClickAsync(InputEvent.GetFlippedMouseInput(input));
    }
}
