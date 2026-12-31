using EasyAutoClicker.Core;
using EasyAutoClicker.Interop;
using EasyAutoClicker.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Threading.Tasks;
using static EasyAutoClicker.Interop.Win32Api;

namespace EasyAutoClicker.Views.Pages;

/// <summary>
/// The main page of the application.
/// </summary>
public sealed partial class MainPage : Page
{
    private readonly IInputReaderService _inputReaderService;
    private readonly IInputSimulationService _clickHelper;

    private readonly DispatcherTimer _clickTimer = new();
    private readonly DispatcherTimer _cursorTimer = new();

    private const int DELAY = 200; // Delay in milliseconds for mouse events
    private const int HOLD_RETRY = 50; // How often to check whether a held press can start
    private int _count = 0;
    private InputValues _inputValues = new();
    private bool _isBusy = false;
    private bool _isRunning = false;
    private HeldInputs? _held;

    public MainPage(
        IInputReaderService inputReaderService,
        IInputSimulationService clickHelper)
    {
        _inputReaderService = inputReaderService;
        _clickHelper = clickHelper;

        InitializeComponent();

        _clickTimer.Tick += ClickLoop;
        App.ReleaseInputs += ReleaseHeld;

        foreach (var option in new[] { SingleClick, DoubleClick, HoldClick, LeftClick, MiddleClick, RightClick,
            CurrentCurserPosition, SetCursorPosition, SetTimeClick, RandomTimeClick, InfiniteRepeat, SetCountRepeat })
            option.Checked += (_, _) => ShowRelevantOptions();
        SetCursorPosition.Click += SetCursorPosition_Click;
        ShowRelevantOptions();
    }

    private void ShowRelevantOptions()
    {
        bool hold = HoldClick.IsChecked == true;
        TimingCard.Visibility = Show(!hold);
        PositionFields.Visibility = Show(SetCursorPosition.IsChecked == true);
        FixedIntervalFields.Visibility = Show(SetTimeClick.IsChecked == true);
        RandomIntervalFields.Visibility = Show(RandomTimeClick.IsChecked == true);
        RepeatFields.Visibility = Show(SetCountRepeat.IsChecked == true);
        if (!_isRunning)
            ActionButton.Content = hold ? "Start holding" : "Start clicking";
    }

    private static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    internal void OnHotKey(int id)
    {
        if (id == MainWindow.HOTKEY_ID_1)
            Toggle();
    }

    private void ActionButton_Click(object sender, RoutedEventArgs e) => Toggle();

    private void Toggle()
    {
        if (_isRunning)
            Stop();
        else
            Start();
    }

    private void Start()
    {
        _inputValues = _inputReaderService.ReadMainPageInputs();
        _count = 0;
        _isRunning = true;
        ShowRunning();

        _clickTimer.Interval = TimeSpan.FromMilliseconds(
            _inputValues.ClickType == ClickTypes.Hold ? HOLD_RETRY : NextInterval());
        _clickTimer.Start();

        // Immediately perform the first click
        ClickLoop(null, null);
    }

    private void Stop()
    {
        if (!_isRunning) return;

        _clickTimer.Stop();
        ReleaseHeld();
        ShowRunning();
    }

    // No UI work here: this also runs while the app is crashing.
    private void ReleaseHeld()
    {
        _isRunning = false; // Stops a late timer tick from pressing again.

        foreach (var release in _held?.Releases() ?? [])
            _clickHelper.SendMouse(release);
        _held = null;
    }

    private void ShowRunning()
    {
        bool hold = HoldClick.IsChecked == true;
        Options.IsEnabled = !_isRunning;
        Options.Opacity = _isRunning ? 0.4 : 1;
        StatusText.Visibility = Show(_isRunning);
        ActionButton.Content = (_isRunning, hold) switch
        {
            (true, true) => "Stop holding",
            (true, false) => "Stop clicking",
            (false, true) => "Start holding",
            _ => "Start clicking"
        };
        ActionButton.Style = (Style)Application.Current.Resources[_isRunning ? "StopLightButtonStyle" : "PrimaryButtonStyle"];
        App.Services?.GetRequiredService<MainWindow>().SetTabsEnabled(!_isRunning);
    }

    private int NextInterval() => _inputValues.IntervalType == IntervalTypes.Set
        ? _inputValues.ClickInterval
        : Random.Shared.Next(_inputValues.ClickIntervalMin, _inputValues.ClickIntervalMax);

    private string RunningStatus()
    {
        if (_inputValues.ClickType == ClickTypes.Hold)
        {
            var button = _inputValues.MouseButton switch
            {
                InputActions.ClickMiddleDown => "middle",
                InputActions.ClickRightDown => "right",
                _ => "left"
            };
            return $"●  Holding {button} button";
        }

        return _inputValues.IntervalType == IntervalTypes.Set
            ? $"●  Clicking every {_inputValues.ClickInterval} ms"
            : $"●  Clicking every {_inputValues.ClickIntervalMin}–{_inputValues.ClickIntervalMax} ms";
    }

    private bool TargetIsOnThisWindow()
    {
        var (x, y) = _inputValues.CursorPosition;
        if (_inputValues.PositionType == PositionTypes.Current)
        {
            if (!GetCursorPos(out POINT point)) return false;
            (x, y) = (point.X, point.Y);
        }

        return App.Services?.GetRequiredService<MainWindow>().Covers(x, y) == true;
    }

    private void SetCursorPosition_Click(object sender, RoutedEventArgs e)
    {
        _cursorTimer.Interval = TimeSpan.FromMilliseconds(50);
        _cursorTimer.Tick += GetMousePosLoop;
        _cursorTimer.Start();

        InputRecorder.StartMouseHook(this);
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

        InputRecorder.StopMouseHook();
    }

    private async void ClickLoop(object? sender, object? e)
    {
        // A short interval can tick again before the last click finished.
        if (_isBusy || !_isRunning) return;

        // Held already: nothing left to do until stopped.
        if (_held != null) return;

        if (TargetIsOnThisWindow())
        {
            StatusText.Text = "●  Waiting: target is on this window";
            return;
        }
        StatusText.Text = RunningStatus();

        var input = new InputEvent
        {
            Action = _inputValues.MouseButton,
            X = _inputValues.PositionType == PositionTypes.Picked 
                ? _inputValues.CursorPosition.Item1 : null,
            Y = _inputValues.PositionType == PositionTypes.Picked 
                ? _inputValues.CursorPosition.Item2 : null,
        };

        if (_inputValues.ClickType == ClickTypes.Hold)
        {
            _held = new HeldInputs();
            _held.Track(input);
            _clickHelper.SendMouse(input);
            return;
        }

        _isBusy = true;

        if (_inputValues.LoopTypes == LoopTypes.Count) _count++;
        if (_inputValues.IntervalType == IntervalTypes.Random)
            _clickTimer.Interval = TimeSpan.FromMilliseconds(NextInterval());

        await SendSingleClickAsync(input);

        if (_inputValues.ClickType == ClickTypes.Double)
        {
            await Task.Delay(DELAY);
            if (_isRunning)
                await SendSingleClickAsync(input);
        }

        _isBusy = false;

        if (_inputValues.LoopTypes == LoopTypes.Count && _count >= _inputValues.RepeatCount)
            Stop();
    }

    private async Task SendSingleClickAsync(InputEvent input)
    {
        await _clickHelper.SimulateMouseClickAsync(input);
        await _clickHelper.SimulateMouseClickAsync(InputEvent.GetFlippedMouseInput(input));
    }
}
