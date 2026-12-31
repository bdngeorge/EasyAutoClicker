using EasyAutoClicker.Core;
using EasyAutoClicker.Interop;
using EasyAutoClicker.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Toolkit.Uwp.Notifications;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;
using static EasyAutoClicker.Interop.Win32Api;

namespace EasyAutoClicker.Views.Pages;

/// <summary>
/// The record and playback page.
/// </summary>
public sealed partial class RecordAndPlaybackPage : Page
{
    private readonly IInputSimulationService _inputHelper;

    private static CancellationTokenSource? _playbackCts;
    private static readonly ToastContentBuilder _recordingFinishedNotif = new ToastContentBuilder()
        .AddHeader("EasyAutoClicker_0817", "EasyAutoClicker", "")
        .AddAudio(new ToastAudio { Silent = true })
        .AddText("Your recording playback has finished!");

    private volatile bool _isRecording = false;
    private volatile bool _isPlaying = false;
    private bool _isWorking = false; // Loading or saving a file
    private int _repetitionsLeft = 0;
    private HeldInputs _held = new();
    private string _logFilePath = "";
    private List<InputEvent>? _unsavedRecording;

    public RecordAndPlaybackPage(IInputSimulationService inputHelper)
    {
        _inputHelper = inputHelper;

        InitializeComponent();

        App.ReleaseInputs += () =>
        {
            _playbackCts?.Cancel();
            ReleaseHeld();
        };
    }

    private void ReleaseHeld()
    {
        var held = _held;
        _held = new HeldInputs();

        // Releases are key-ups and button-ups without a position, so none of them needs to wait.
        foreach (var release in held.Releases())
        {
            if (release.Type == InputTypes.Keyboard)
                _inputHelper.SimulateKeyPress(release);
            else
                _inputHelper.SendMouse(release);
        }
    }

    private void PlaybackSpeedDropdown_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item)
        {
            PlaybackSpeedDropdown.Content = item.Text;
            PlaybackSpeedDropdown.Tag = item.Tag;
        }
    }

    private void PlaybackRepetitionsDropdown_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item)
        {
            PlaybackRepetitionsDropdown.Content = item.Text;
            PlaybackRepetitionsDropdown.Tag = item.Tag;
        }
    }

    internal void OnHotKey(int id)
    {
        if (_isWorking) return;

        if (id == MainWindow.HOTKEY_ID_1 && !_isPlaying)
            ToggleRecording();
        else if (id == MainWindow.HOTKEY_ID_2 && _isPlaying)
            _playbackCts?.Cancel();
        else if (id == MainWindow.HOTKEY_ID_2 && PlayButton.IsEnabled && !_isRecording)
            PlayRecording();
    }

    private void RecordButton_Click(object sender, RoutedEventArgs e) => ToggleRecording();

    private void PlayButton_Click(object sender, RoutedEventArgs e) => PlayRecording();

    private void StopButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isRecording)
            ToggleRecording();
        else
            _playbackCts?.Cancel(); // The playback task releases held keys and resets the page.
    }

    private void UpdateUI()
    {
        bool running = _isRecording || _isPlaying;

        Options.IsEnabled = !running && !_isWorking;
        Options.Opacity = running ? 0.4 : 1;
        Actions.Visibility = running ? Visibility.Collapsed : Visibility.Visible;
        StopButton.Visibility = StatusText.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        RecordButton.IsEnabled = !_isWorking;
        PlayButton.IsEnabled = !_isWorking && (_unsavedRecording != null || _logFilePath.Length > 0);

        if (_isRecording)
        {
            StatusText.Text = "●  Recording…";
            StopButton.Content = "Stop recording";
            StopButton.Tag = "F9";
            StopButton.Style = (Style)Application.Current.Resources["StopBlueButtonStyle"];
        }
        else if (_isPlaying)
        {
            StatusText.Text = $"●  Playing… {_repetitionsLeft} left";
            StopButton.Content = "Stop playing";
            StopButton.Tag = "F10";
            StopButton.Style = (Style)Application.Current.Resources["StopLightButtonStyle"];
        }

        App.Services?.GetRequiredService<MainWindow>().SetTabsEnabled(!running && !_isWorking);
    }

    internal async Task SaveInputEvents(List<InputEvent> inputEvents)
    {
        // Keep it playable even if the save is cancelled or fails.
        _unsavedRecording = inputEvents;
        ShowStatus("Unsaved recording");

        try
        {
            var hWnd = WindowNative.GetWindowHandle(App.Services?.GetRequiredService<MainWindow>());
            var filePicker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = "ClickerInputEvents.json"
            };
            InitializeWithWindow.Initialize(filePicker, hWnd);

            filePicker.FileTypeChoices.Add("JSON File", [".json"]);
            var file = await filePicker.PickSaveFileAsync();

            if (file == null)
            {
                ShowStatus("Not saved. You can still play it.");
                return;
            }

            await FileIO.WriteTextAsync(file, JsonSerializer.Serialize(inputEvents));
            UseFile(file);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            ShowStatus("Couldn't save. You can still play it.");
        }
    }

    private void UseFile(StorageFile file)
    {
        _logFilePath = file.Path;
        _unsavedRecording = null;
        FileName.Text = file.Name;
        UpdateUI();
    }

    private void ShowStatus(string message) => FileName.Text = message;

    private async void ToggleRecording()
    {
        if (_isRecording)
        {
            _isRecording = false;
            _isWorking = true;
            UpdateUI();

            await InputRecorder.StopAllHook();

            _isWorking = false;
            UpdateUI();
            return;
        }

        InputRecorder.StartAllHook(this, Environment.TickCount, KeyboardSwitch.IsOn);

        _isRecording = true;
        UpdateUI();
    }

    private async void PlayRecording()
    {
        // Disabled while loading so a second press cannot start a second playback.
        _isWorking = true;
        UpdateUI();

        var inputEvents = await ReadRecordingAsync();

        _isWorking = false;
        if (inputEvents == null)
        {
            UpdateUI();
            return;
        }

        var playbackSpeed = double.Parse(PlaybackSpeedDropdown.Tag?.ToString() ?? "1.0", CultureInfo.InvariantCulture);
        _repetitionsLeft = int.Parse(PlaybackRepetitionsDropdown.Tag?.ToString() ?? "1", CultureInfo.InvariantCulture);

        _isPlaying = true;
        UpdateUI();

        _playbackCts = new CancellationTokenSource();
        _ = PlayInputEventsAsync(inputEvents, _repetitionsLeft, playbackSpeed, _playbackCts.Token);
    }

    private async Task<List<InputEvent>?> ReadRecordingAsync()
    {
        try
        {
            var inputEvents = _unsavedRecording;
            if (inputEvents == null)
            {
                var storageFile = await StorageFile.GetFileFromPathAsync(_logFilePath);
                var json = await FileIO.ReadTextAsync(storageFile);
                inputEvents = JsonSerializer.Deserialize<List<InputEvent>>(json);
            }

            if (inputEvents == null || inputEvents.Count == 0)
            {
                ShowStatus("No input events found in the file.");
                return null;
            }

            if (inputEvents.Contains(null!))
            {
                ShowStatus("That file isn't a valid recording.");
                return null;
            }

            return inputEvents;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            ShowStatus("Couldn't read that file.");
            return null;
        }
    }

    private async void LoadFileButton_Click(object sender, RoutedEventArgs e)
    {
        var hWnd = WindowNative.GetWindowHandle(App.Services?.GetRequiredService<MainWindow>());
        var filePicker = new FileOpenPicker
        {
            ViewMode = PickerViewMode.List,
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };

        InitializeWithWindow.Initialize(filePicker, hWnd);

        filePicker.FileTypeFilter.Add(".json");
        var file = await filePicker.PickSingleFileAsync();

        if (file != null)
            UseFile(file);
    }

    private async Task PlayInputEventsAsync(List<InputEvent> inputEvents, int repetitions, double speedMultiplier, CancellationToken token)
    {
        try
        {
            // OrderBy keeps events with the same time in recorded order.
            var ordered = inputEvents.OrderBy(x => x.Timestamp).ToList();

            var stopWatch = new Stopwatch();
            var rng = new Random();

            var maxOffset = 64;
            var randomDelayCheck = RandomDelaySwitch.IsOn;

            for (int i = 0; i < repetitions; i++)
            {
                stopWatch.Restart();
                int jitter = 0;

                foreach (var input in ordered)
                {
                    token.ThrowIfCancellationRequested();

                    if (randomDelayCheck && input.Action != InputActions.Move)
                        jitter += rng.Next(0, maxOffset);

                    int delay = InputRules.DelayUntilDue(input.Timestamp, speedMultiplier, jitter, stopWatch.ElapsedMilliseconds);
                    if (delay > 0)
                        await Task.Delay(delay, token);

                    if (!InputRules.ShouldPlay(input, KeyboardSwitch.IsOn, MouseClickSwitch.IsOn, MouseMoveSwitch.IsOn))
                        continue;

                    // Such as the recorded click on "Stop recording", which would now stop the playback.
                    if (InputRules.IsButtonDown(input.Action) && input.X is int x && input.Y is int y
                        && App.Services?.GetRequiredService<MainWindow>().Covers(x, y) == true)
                        continue;

                    await SendAsync(input);
                    _held.Track(input);
                }

                _repetitionsLeft = repetitions - i - 1;
                UpdateUI();
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped by the user.
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            ShowStatus("Playback failed: the recording has an event that can't be played.");
        }
        finally
        {
            ReleaseHeld();

            UpdateUIOnRecordingEnd();
        }
    }

    private async Task SendAsync(InputEvent input)
    {
        if (input.Type == InputTypes.Keyboard)
            _inputHelper.SimulateKeyPress(input);
        else
            await SimulateMouse(input);
    }

    private async Task SimulateMouse(InputEvent input)
    {
        if (input.Action == InputActions.Move)
        {
            if (input.X == null || input.Y == null) return;

            SetCursorPos((int)input.X, (int)input.Y);
        }
        else
        {
            await _inputHelper.SimulateMouseClickAsync(input);
        }
    }

    private void UpdateUIOnRecordingEnd()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            _isPlaying = false;
            UpdateUI();

            _recordingFinishedNotif.Show();
        });
    }
}
