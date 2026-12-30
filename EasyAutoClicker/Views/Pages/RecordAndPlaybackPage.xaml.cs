using EasyAutoClicker.Core;
using EasyAutoClicker.Core.Helpers;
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
using static EasyAutoClicker.Services.Helpers.Win32ApiHelper;

namespace EasyAutoClicker.Views.Pages;

/// <summary>
/// The record and playback page.
/// </summary>
public sealed partial class RecordAndPlaybackPage : Page
{
    private readonly IWindowSizeService _windowSizeHelper;
    private readonly IInputSimulationService _inputHelper;

    private static CancellationTokenSource? _playbackCts;
    private static readonly ToastContentBuilder _recordingFinishedNotif = new ToastContentBuilder()
        .AddHeader("EasyAutoClicker_0817", "EasyAutoClicker", "")
        .AddAudio(new ToastAudio { Silent = true })
        .AddText("Your recording playback has finished!");

    private volatile bool _isRecording = false;
    private volatile bool _isPlaying = false;
    private string _logFilePath = "";
    private List<InputEvent>? _unsavedRecording;

    public RecordAndPlaybackPage(IWindowSizeService windowSizeHelper, IInputSimulationService inputHelper)
    {
        _windowSizeHelper = windowSizeHelper;
        _inputHelper = inputHelper;

        InitializeComponent();

        var window = App.Services?.GetRequiredService<MainWindow>();
        _windowSizeHelper.ResizeWindow(window, 650, 330);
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
        // A disabled button means the action is not allowed right now.
        if (id == MainWindow.HOTKEY_ID_1 && StartRecordingButton.IsEnabled)
            StartRecordingButton_Click(StartRecordingButton, new());
        else if (id == MainWindow.HOTKEY_ID_2 && PlayRecordingButton.IsEnabled)
            PlayRecordingButton_Click(PlayRecordingButton, new());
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
        FileName.TextTrimming = TextTrimming.CharacterEllipsis;
        FileName.TextWrapping = TextWrapping.NoWrap;
    }

    private void ShowStatus(string message)
    {
        FileName.Text = message;
        FileName.TextTrimming = TextTrimming.None;
        FileName.TextWrapping = TextWrapping.Wrap;
    }

    private async void StartRecordingButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isRecording)
        {
            _isRecording = !_isRecording;

            StartRecordingButton.Content = "Start Recording (F9)";
            StartRecordingButton.Style = (Style)Application.Current.Resources["CustomGreenButtonStyle"];
            StartRecordingButton.IsEnabled = false;

            await InputRecorderHelper.StopAllHook();

            StartRecordingButton.IsEnabled = true;
            PlayRecordingButton.IsEnabled = true;

            return;
        }

        StartRecordingButton.Content = "Stop Recording (F9)";
        StartRecordingButton.Style = (Style)Application.Current.Resources["CustomRedButtonStyle"];

        int recordingStart = Environment.TickCount;

        InputRecorderHelper.StartAllHook(this, recordingStart, KeyboardCheck.IsChecked ?? false);

        _isRecording = !_isRecording;
        PlayRecordingButton.IsEnabled = false;
    }

    private async void PlayRecordingButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isPlaying)
        {
            // The playback task releases held keys and resets the buttons.
            _playbackCts?.Cancel();
            return;
        }

        if (_unsavedRecording == null && string.IsNullOrWhiteSpace(_logFilePath)) return;

        // Disabled while loading so a second press cannot start a second playback.
        PlayRecordingButton.IsEnabled = false;
        StartRecordingButton.IsEnabled = false;

        var inputEvents = await ReadRecordingAsync();

        PlayRecordingButton.IsEnabled = true;

        if (inputEvents == null)
        {
            StartRecordingButton.IsEnabled = true;
            return;
        }

        var playbackSpeed = double.Parse(PlaybackSpeedDropdown.Tag?.ToString() ?? "1.0", CultureInfo.InvariantCulture);
        var playbackRepetitions = int.Parse(PlaybackRepetitionsDropdown.Tag?.ToString() ?? "1", CultureInfo.InvariantCulture);

        _isPlaying = true;
        PlayRecordingButton.Content = "End Recording (F10)";
        PlayRecordingButton.Style = (Style)Application.Current.Resources["CustomRedButtonStyle"];
        PlaybackRepitionsText.Text = $"Repitions Remaining: {playbackRepetitions}";

        _playbackCts = new CancellationTokenSource();
        _ = PlayInputEventsAsync(inputEvents, playbackRepetitions, playbackSpeed, _playbackCts.Token);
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

    private void ReturnButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isPlaying || _isRecording) return;

        var mainPage = App.Services?.GetRequiredService<MainPage>();
        var window = App.Services?.GetRequiredService<MainWindow>();

        if (window != null)
            window.MainFrame.Content = mainPage;

        _windowSizeHelper.ResizeWindow(window, 500, 725);
    }

    private async Task PlayInputEventsAsync(List<InputEvent> inputEvents, int repetitions, double speedMultiplier, CancellationToken token)
    {
        var held = new HeldInputs();

        try
        {
            // OrderBy keeps events with the same time in recorded order.
            var ordered = inputEvents.OrderBy(x => x.Timestamp).ToList();

            var stopWatch = new Stopwatch();
            var rng = new Random();

            var maxOffset = 64;
            var randomDelayCheck = RandomDelayCheck.IsChecked ?? false;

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

                    if (!InputRules.ShouldPlay(input,
                        KeyboardCheck.IsChecked ?? false,
                        MouseClickCheck.IsChecked ?? false,
                        MouseMoveCheck.IsChecked ?? false))
                        continue;

                    await SendAsync(input);
                    held.Track(input);
                }

                PlaybackRepitionsText.Text = $"Repitions Remaining: {repetitions - i - 1}";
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
            foreach (var release in held.Releases())
                await SendAsync(release);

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
            PlayRecordingButton.Content = "Play Recording (F10)";
            PlayRecordingButton.Style = (Style)Application.Current.Resources["CustomBlueButtonStyle"];

            PlaybackRepitionsText.Text = $"Playback Repitions";

            StartRecordingButton.IsEnabled = true;

            _recordingFinishedNotif.Show();
        });
    }
}
