using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using VoiceToText.Models;
using VoiceToText.Services;

namespace VoiceToText;

public partial class MainWindow : Window
{
    private readonly SettingsService _settingsService = new();
    private readonly HistoryService _historyService = new();
    private readonly AudioConverterService _audioService = new();
    private readonly GeminiTranscriptionService _geminiService = new();
    private readonly GroqTranscriptionService _groqService = new();
    private readonly MicRecorderService _micRecorder = new();
    private readonly GlobalHotkeyService _hotkeyService = new();

    private AppSettings _settings;
    private readonly ObservableCollection<TranscriptionHistoryItem> _history = [];
    private ICollectionView? _historyView;

    private List<string> _loadedFiles = [];
    private string _currentDurationText = string.Empty;
    private CancellationTokenSource? _cts;
    private bool _isTranscribing;
    private bool _isLoadingFiles;
    private bool _isClosing;
    private bool _pasteAfterHotkey;
    private Brush? _defaultDropBrush;

    private readonly MediaPlayer _player = new();
    private readonly DispatcherTimer _playbackTimer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly DispatcherTimer _micTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool _isPlaying;
    private bool _isDraggingSlider;
    private double _playbackSpeed = 1.0;
    private string? _tempPlaybackFile;

    private string _originalText = string.Empty;
    private string _summaryText = string.Empty;
    private bool _showingSummary;
    private bool _suppressTextChanged;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        int useDark = 1;
        DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int));

        _hotkeyService.HotkeyPressed += () => Dispatcher.Invoke(HandleGlobalHotkey);
        _hotkeyService.Register(hwnd);
    }

    public MainWindow()
    {
        InitializeComponent();

        _settings = _settingsService.Load();
        foreach (var item in _historyService.Load())
            _history.Add(item);

        _historyView = CollectionViewSource.GetDefaultView(_history);
        _historyView.Filter = FilterHistoryItem;
        LstHistory.ItemsSource = _historyView;

        _player.MediaEnded += (_, _) => Dispatcher.BeginInvoke(StopPlayback);
        _player.MediaOpened += (_, _) => Dispatcher.BeginInvoke(OnMediaOpened);
        _playbackTimer.Tick += (_, _) => UpdatePlaybackProgress();
        _micTimer.Tick += (_, _) => UpdateMicTimer();
        _defaultDropBrush = DropZoneBorder.Background;

        ApplyLanguage();
        TxtAppVersion.Text = $"v{UpdateCheckService.CurrentVersion}";
    }

    private string T(string key, params object[] args) =>
        LocalizationService.Get(_settings.Language, key, args);

    private void ApplyLanguage()
    {
        bool isAr = _settings.Language == AppLanguage.Arabic;
        FlowDirection = isAr ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Title = T("WindowTitle");

        TxtHeaderTitle.Text = T("HeaderTitle");
        TxtHeaderSubtitle.Text = T("HeaderSubtitle");
        BtnLangToggle.Content = T("LangToggle");
        BtnLangToggle.ToolTip = T("LangToggleTooltip");
        BtnSettings.Content = T("SettingsBtn");

        TxtEngineLabel.Text = T("EngineLabel");
        BtnProviderGemini.Content = T("ProviderGemini");
        BtnProviderGroq.Content = T("ProviderGroq");
        TxtModeLabel.Text = T("ModeLabel");
        BtnModeExact.Content = T("ModeExact");
        BtnModeClean.Content = T("ModeClean");
        BtnModeSummary.Content = T("ModeSummary");
        ChkSeparateSpeakers.Content = T("SeparateSpeakers");

        TxtDropTitle.Text = T("DropTitle");
        TxtDropSubtitle.Text = T("DropSubtitle");
        BtnPlayPause.Content = _isPlaying ? T("StopBtn") : T("PlayBtn");
        BtnBrowseAnother.Content = T("OtherFileBtn");
        BtnTranscribe.Content = T("TranscribeBtn");
        BtnCancel.Content = T("CancelBtn");

        TxtOutputTitle.Text = T("OutputTitle");
        TxtTranslateBtn.Text = T("TranslateBtn");
        MenuTranslateEn.Header = T("TranslateToEn");
        MenuTranslateAr.Header = T("TranslateToAr");
        BtnSummarize.Content = T("SummarizeBtn");
        BtnCopy.Content = T("CopyBtn");
        BtnSaveTxt.Content = T("SaveTxtBtn");
        BtnClear.Content = T("ClearBtn");
        BtnTabOriginal.Content = T("TabOriginal");
        BtnTabSummary.Content = T("TabSummary");
        TxtPlaceholder.Text = T("Placeholder");
        TxtMicRecord.Text = _micRecorder.IsRecording ? T("MicStopBtn") : T("MicRecordBtn");
        TxtHotkeyHint.Text = T("HotkeyHint");

        TxtHistoryTitle.Text = T("HistoryTitle");
        BtnExportHistory.Content = T("ExportHistoryBtn");
        BtnClearHistory.Content = T("ClearHistoryBtn");
        TxtHistorySearchPlaceholder.Text = T("HistorySearchPlaceholder");
        TxtHistoryEmpty.Text = T("HistoryEmpty");

        if (_loadedFiles.Count == 0 && string.IsNullOrWhiteSpace(TxtResult.Text))
            TxtStatus.Text = T("StatusReady");

        UpdateProviderAndModeUi();
        UpdateApiStatusIndicator();
        UpdateHistoryButtonLabel();
        UpdateResultStatsAndButtons();
    }

    private void BtnLangToggle_Click(object sender, RoutedEventArgs e)
    {
        _settings.Language = _settings.Language == AppLanguage.Arabic
            ? AppLanguage.English
            : AppLanguage.Arabic;
        _settingsService.Save(_settings);
        ApplyLanguage();
    }

    private void UpdateProviderAndModeUi()
    {
        var activeProviderBg = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB));
        var transparent = Brushes.Transparent;
        var white = Brushes.White;
        var muted = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8));

        bool isGemini = _settings.Provider == TranscriptionProvider.Gemini;

        BtnProviderGemini.Background = isGemini ? activeProviderBg : transparent;
        BtnProviderGemini.Foreground = isGemini ? white : muted;
        BtnProviderGroq.Background = !isGemini ? activeProviderBg : transparent;
        BtnProviderGroq.Foreground = !isGemini ? white : muted;

        PanelGeminiModes.Visibility = isGemini ? Visibility.Visible : Visibility.Collapsed;

        SetModePill(BtnModeExact, _settings.Mode == TranscriptionMode.ExactEgyptian);
        SetModePill(BtnModeClean, _settings.Mode == TranscriptionMode.CleanEgyptian);
        SetModePill(BtnModeSummary, _settings.Mode == TranscriptionMode.Summary);

        ChkSeparateSpeakers.IsChecked = _settings.SeparateSpeakers;
        TxtSpeakerHint.Text = (!isGemini && _settings.SeparateSpeakers)
            ? T("SpeakerHintGroq")
            : string.Empty;
    }

    private void SetModePill(Button btn, bool active)
    {
        btn.Background = active
            ? new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB))
            : Brushes.Transparent;
        btn.Foreground = active
            ? Brushes.White
            : new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8));
    }

    private void UpdateApiStatusIndicator()
    {
        var key = GetActiveApiKey();
        if (string.IsNullOrWhiteSpace(key))
        {
            var providerName = _settings.Provider == TranscriptionProvider.Gemini ? "Gemini" : "Groq";
            TxtApiStatus.Text = T("ApiMissing", providerName);
            TxtApiStatus.Foreground = (SolidColorBrush)FindResource("AccentAmber");
            DotApiStatus.Fill = (SolidColorBrush)FindResource("AccentAmber");
        }
        else
        {
            var modelName = _settings.Provider == TranscriptionProvider.Gemini
                ? _settings.GeminiModel
                : _settings.GroqModel;
            TxtApiStatus.Text = T("ApiConnected", modelName);
            TxtApiStatus.Foreground = (SolidColorBrush)FindResource("AccentGreen");
            DotApiStatus.Fill = (SolidColorBrush)FindResource("AccentGreen");
        }
    }

    private string GetActiveApiKey() =>
        _settings.Provider == TranscriptionProvider.Gemini
            ? SettingsService.Unprotect(_settings.EncryptedGeminiApiKey)
            : SettingsService.Unprotect(_settings.EncryptedGroqApiKey);

    private void UpdateHistoryButtonLabel()
    {
        BtnToggleHistory.Content = T("HistoryBtn", _history.Count);
        TxtHistoryEmpty.Visibility = _history.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // --- Provider & Mode Events ---

    private void BtnProviderGemini_Click(object sender, RoutedEventArgs e)
    {
        _settings.Provider = TranscriptionProvider.Gemini;
        _settingsService.Save(_settings);
        UpdateProviderAndModeUi();
        UpdateApiStatusIndicator();
    }

    private void BtnProviderGroq_Click(object sender, RoutedEventArgs e)
    {
        _settings.Provider = TranscriptionProvider.Groq;
        _settingsService.Save(_settings);
        UpdateProviderAndModeUi();
        UpdateApiStatusIndicator();
    }

    private void BtnModeExact_Click(object sender, RoutedEventArgs e) => SetMode(TranscriptionMode.ExactEgyptian);
    private void BtnModeClean_Click(object sender, RoutedEventArgs e) => SetMode(TranscriptionMode.CleanEgyptian);
    private void BtnModeSummary_Click(object sender, RoutedEventArgs e) => SetMode(TranscriptionMode.Summary);

    private void SetMode(TranscriptionMode mode)
    {
        _settings.Mode = mode;
        _settingsService.Save(_settings);
        UpdateProviderAndModeUi();
    }

    private void ChkSeparateSpeakers_Click(object sender, RoutedEventArgs e)
    {
        _settings.SeparateSpeakers = ChkSeparateSpeakers.IsChecked == true;
        if (_settings.SeparateSpeakers && _settings.Provider != TranscriptionProvider.Gemini)
        {
            // Speaker diarization is supported natively by Gemini; switch smoothly
            _settings.Provider = TranscriptionProvider.Gemini;
            TxtStatus.Text = T("SwitchedToGeminiSpeakers");
        }
        _settingsService.Save(_settings);
        UpdateProviderAndModeUi();
        UpdateApiStatusIndicator();
    }

    // --- Settings & History ---

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        OpenSettingsDialog();
    }

    private bool OpenSettingsDialog()
    {
        var win = new SettingsWindow(_settings) { Owner = this };
        if (win.ShowDialog() == true)
        {
            _settingsService.Save(_settings);
            ApplyLanguage();
            TxtStatus.Text = T("SettingsSaved");
            return true;
        }
        return false;
    }

    private void BtnToggleHistory_Click(object sender, RoutedEventArgs e)
    {
        bool show = HistoryPanel.Visibility != Visibility.Visible;
        HistoryPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        HistoryColDef.Width = show ? new GridLength(250) : new GridLength(0);
    }

    private void LstHistory_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstHistory.SelectedItem is TranscriptionHistoryItem item)
        {
            SetOriginalTranscript(item.Text);
            TxtStatus.Text = T("LoadedFromHistory", item.FileName, item.TimeLabel);
        }
    }

    private bool FilterHistoryItem(object obj)
    {
        if (obj is not TranscriptionHistoryItem item) return false;
        var q = TxtHistorySearch?.Text?.Trim();
        if (string.IsNullOrWhiteSpace(q)) return true;
        return item.FileName.Contains(q, StringComparison.OrdinalIgnoreCase)
               || item.Text.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    private void TxtHistorySearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        TxtHistorySearchPlaceholder.Visibility = string.IsNullOrEmpty(TxtHistorySearch.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
        _historyView?.Refresh();
    }

    private async void BtnMicRecord_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        await ToggleMicRecordingAsync(fromHotkey: false);
    }

    private async void HandleGlobalHotkey()
    {
        try
        {
            await ToggleMicRecordingAsync(fromHotkey: true);
        }
        catch (Exception ex)
        {
            TxtStatus.Text = ex.Message;
        }
    }

    private async Task ToggleMicRecordingAsync(bool fromHotkey)
    {
        if (_isTranscribing) return;

        if (!_micRecorder.IsRecording)
        {
            try
            {
                _pasteAfterHotkey = fromHotkey;
                _micRecorder.StartRecording();
                _micTimer.Start();
                TxtMicRecord.Text = T("MicStopBtn");
                BtnMicRecord.Background = new SolidColorBrush(Color.FromRgb(0x99, 0x1B, 0x1B));
                TxtStatus.Text = T("MicRecordingStatus", "00:00");
            }
            catch (Exception ex)
            {
                _pasteAfterHotkey = false;
                TxtStatus.Text = ex.Message;
            }
        }
        else
        {
            try
            {
                _micTimer.Stop();
                var wavPath = _micRecorder.StopRecording();
                TxtMicRecord.Text = T("MicRecordBtn");
                BtnMicRecord.Background = new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26));

                await LoadAudioFilesAsync([wavPath]);
                if (!_settings.AutoTranscribeOnDrop)
                {
                    await StartTranscriptionAsync();
                }

                if (_pasteAfterHotkey && !string.IsNullOrWhiteSpace(_originalText))
                {
                    TrySetClipboardText(_originalText);
                    await Task.Delay(150);
                    GlobalHotkeyService.SendCtrlV();
                    TxtStatus.Text = T("HotkeyDone");
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = ex.Message;
            }
            finally
            {
                _pasteAfterHotkey = false;
            }
        }
    }

    private void UpdateMicTimer()
    {
        if (!_micRecorder.IsRecording) return;
        var elapsed = DateTime.Now - _micRecorder.RecordingStartedAt;
        TxtStatus.Text = T("MicRecordingStatus", elapsed.ToString(@"mm\:ss"));
    }

    private void OnMediaOpened()
    {
        if (_player.NaturalDuration.HasTimeSpan)
        {
            var total = _player.NaturalDuration.TimeSpan;
            SliderAudio.Maximum = Math.Max(1, total.TotalSeconds);
            TxtAudioTotal.Text = total.ToString(@"mm\:ss");
        }
    }

    private void UpdatePlaybackProgress()
    {
        if (_isPlaying && !_isDraggingSlider && _player.NaturalDuration.HasTimeSpan)
        {
            SliderAudio.Value = _player.Position.TotalSeconds;
            TxtAudioCurrent.Text = _player.Position.ToString(@"mm\:ss");
        }
    }

    private void SliderAudio_PreviewMouseDown(object sender, MouseButtonEventArgs e) => _isDraggingSlider = true;

    private void SliderAudio_PreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        _isDraggingSlider = false;
        if (_player.NaturalDuration.HasTimeSpan)
        {
            _player.Position = TimeSpan.FromSeconds(SliderAudio.Value);
            TxtAudioCurrent.Text = _player.Position.ToString(@"mm\:ss");
        }
    }

    private void SliderAudio_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isDraggingSlider)
            TxtAudioCurrent.Text = TimeSpan.FromSeconds(SliderAudio.Value).ToString(@"mm\:ss");
    }

    private void BtnSpeed_Click(object sender, RoutedEventArgs e)
    {
        _playbackSpeed = _playbackSpeed switch
        {
            1.0 => 1.5,
            1.5 => 2.0,
            _ => 1.0
        };
        _player.SpeedRatio = _playbackSpeed;
        BtnSpeed.Content = _playbackSpeed == 1.5 ? "1.5x" : $"{_playbackSpeed:0}x";
    }

    private void BtnClearHistory_Click(object sender, RoutedEventArgs e)
    {
        if (_history.Count == 0) return;
        _history.Clear();
        _historyService.Save([]);
        UpdateHistoryButtonLabel();
    }

    // --- Drag & Drop, Paste & Browse ---

    private void Window_PreviewDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            DropZoneDashRect.Stroke = (SolidColorBrush)FindResource("AccentGreen");
            DropZoneBorder.Background = (SolidColorBrush)FindResource("CardHover");
            e.Handled = true;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
    }

    private void Window_PreviewDragLeave(object sender, DragEventArgs e)
    {
        ResetDropZoneStyle();
    }

    private async void Window_PreviewDrop(object sender, DragEventArgs e)
    {
        ResetDropZoneStyle();
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;

        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            e.Handled = true;
            await LoadAudioFilesAsync(files);
        }
    }

    private async void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && !TxtResult.IsFocused)
        {
            if (Clipboard.ContainsFileDropList())
            {
                var dropped = Clipboard.GetFileDropList();
                var files = dropped.Cast<string>().ToArray();
                if (files.Length > 0)
                {
                    e.Handled = true;
                    await LoadAudioFilesAsync(files);
                }
            }
        }
    }

    private void ResetDropZoneStyle()
    {
        DropZoneDashRect.Stroke = new SolidColorBrush(Color.FromRgb(0x26, 0x31, 0x4A));
        if (_defaultDropBrush is not null)
            DropZoneBorder.Background = _defaultDropBrush;
    }

    private async void DropZoneBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_loadedFiles.Count == 0)
            await BrowseFilesAsync();
    }

    private async void BtnBrowseAnother_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        await BrowseFilesAsync();
    }

    private async Task BrowseFilesAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = T("OpenFileTitle"),
            Multiselect = true,
            Filter = T("OpenFileFilter")
        };

        if (dialog.ShowDialog() == true && dialog.FileNames.Length > 0)
        {
            await LoadAudioFilesAsync(dialog.FileNames);
        }
    }

    private async Task LoadAudioFilesAsync(string[] paths)
    {
        if (_isTranscribing || _isLoadingFiles) return;
        _isLoadingFiles = true;
        try
        {

        var validFiles = paths.Where(File.Exists).Where(_audioService.IsSupported).ToList();
        if (validFiles.Count == 0)
        {
            TxtStatus.Text = T("UnsupportedFile");
            return;
        }

        StopPlayback();
        _loadedFiles = validFiles;

        var firstFile = new FileInfo(_loadedFiles[0]);
        bool isVideo = _audioService.IsVideo(_loadedFiles[0]);
        TxtFileExt.Text = (isVideo ? "🎬 " : "🎙 ") + firstFile.Extension.ToUpperInvariant();
        BadgeFileExt.Background = new SolidColorBrush(isVideo
            ? Color.FromRgb(0x7C, 0x3A, 0xED)
            : Color.FromRgb(0x4F, 0x46, 0xE5));
        TxtFileName.Text = _loadedFiles.Count == 1
            ? firstFile.Name
            : T("ExtraFilesCount", firstFile.Name, _loadedFiles.Count - 1);

        long totalBytes = _loadedFiles.Sum(f => new FileInfo(f).Length);
        _currentDurationText = _loadedFiles.Count == 1
            ? await _audioService.GetDurationTextAsync(_loadedFiles[0])
            : string.Empty;

        var metaParts = new List<string>
        {
            isVideo ? T("FileTypeVideo") : T("FileTypeAudio"),
            T("FileSize", AudioConverterService.FormatFileSize(totalBytes))
        };
        if (!string.IsNullOrEmpty(_currentDurationText))
            metaParts.Add(T("FileDuration", _currentDurationText));
        if (_loadedFiles.Count > 1)
            metaParts.Add(T("FileCount", _loadedFiles.Count));

        TxtFileMeta.Text = string.Join("  •  ", metaParts);

        DropEmptyState.Visibility = Visibility.Collapsed;
        LoadedFilePanel.Visibility = Visibility.Visible;
        BtnPlayPause.Visibility = _loadedFiles.Count == 1 ? Visibility.Visible : Visibility.Collapsed;

        TxtStatus.Text = isVideo ? T("VideoLoaded") : T("AudioLoaded");

        if (_settings.AutoTranscribeOnDrop)
        {
            await StartTranscriptionAsync();
        }
        }
        finally
        {
            _isLoadingFiles = false;
        }
    }

    // --- Audio Playback ---

    private async void BtnPlayPause_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (_loadedFiles.Count == 0) return;

        if (_isPlaying)
        {
            StopPlayback();
            return;
        }

        try
        {
            BtnPlayPause.IsEnabled = false;
            var (playPath, isTemp) = await _audioService.PrepareForPlaybackAsync(_loadedFiles[0]);
            if (isTemp) _tempPlaybackFile = playPath;

            _player.Open(new Uri(playPath));
            _player.SpeedRatio = _playbackSpeed;
            _player.Play();
            _playbackTimer.Start();
            _isPlaying = true;
            BtnPlayPause.Content = T("StopBtn");
        }
        catch (Exception ex)
        {
            TxtStatus.Text = T("PlayError", ex.Message);
        }
        finally
        {
            BtnPlayPause.IsEnabled = true;
        }
    }

    private void StopPlayback()
    {
        _playbackTimer.Stop();
        _player.Stop();
        _player.Close();
        _isPlaying = false;
        SliderAudio.Value = 0;
        TxtAudioCurrent.Text = "00:00";
        BtnPlayPause.Content = T("PlayBtn");

        if (!string.IsNullOrEmpty(_tempPlaybackFile))
        {
            try
            {
                if (File.Exists(_tempPlaybackFile))
                    File.Delete(_tempPlaybackFile);
            }
            catch
            {
                // ignore
            }
            _tempPlaybackFile = null;
        }
    }

    // --- Transcription ---

    private async void BtnTranscribe_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        await StartTranscriptionAsync();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
    }

    private async Task StartTranscriptionAsync()
    {
        if (_loadedFiles.Count == 0 || _isTranscribing) return;

        var apiKey = GetActiveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            var providerName = _settings.Provider == TranscriptionProvider.Gemini ? "Gemini" : "Groq";
            var res = MessageBox.Show(
                T("ApiPromptMsg", providerName),
                T("ApiRequiredTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (res == MessageBoxResult.Yes && OpenSettingsDialog())
            {
                apiKey = GetActiveApiKey();
            }

            if (string.IsNullOrWhiteSpace(apiKey))
                return;
        }

        SetTranscribingState(true);
        _cts = new CancellationTokenSource();

        try
        {
            var sb = new StringBuilder();
            var providerLabel = _settings.Provider == TranscriptionProvider.Gemini
                ? $"Gemini ({_settings.GeminiModel})"
                : $"Groq ({_settings.GroqModel})";

            for (int i = 0; i < _loadedFiles.Count; i++)
            {
                var filePath = _loadedFiles[i];
                var fileName = Path.GetFileName(filePath);
                bool isVideo = _audioService.IsVideo(filePath);

                TxtStatus.Text = _loadedFiles.Count == 1
                    ? (isVideo
                        ? T("TranscribingVideo", providerLabel)
                        : T("TranscribingAudio", providerLabel))
                    : T("TranscribingBatch", i + 1, _loadedFiles.Count, fileName);

                using var prepared = await _audioService.PrepareForApiAsync(filePath, _cts.Token);

                string text = _settings.Provider == TranscriptionProvider.Gemini
                    ? await _geminiService.TranscribeAsync(prepared, apiKey, _settings.GeminiModel, _settings.Mode, _settings.SeparateSpeakers, _cts.Token)
                    : await _groqService.TranscribeAsync(prepared, apiKey, _settings.GroqModel, _cts.Token);

                if (_loadedFiles.Count > 1)
                {
                    if (sb.Length > 0) sb.AppendLine().AppendLine();
                    sb.AppendLine($"── {fileName} ──");
                }
                sb.Append(text);
            }

            var finalResult = sb.ToString().Trim();
            SetOriginalTranscript(finalResult);

            // Save to history
            var historyItem = new TranscriptionHistoryItem
            {
                FileName = _loadedFiles.Count == 1
                    ? Path.GetFileName(_loadedFiles[0])
                    : $"{Path.GetFileName(_loadedFiles[0])} (+{_loadedFiles.Count - 1})",
                ProviderName = _settings.Provider == TranscriptionProvider.Gemini ? "Gemini" : "Groq",
                ModeName = _settings.Mode.ToString(),
                DurationText = _currentDurationText,
                Text = finalResult
            };
            _history.Insert(0, historyItem);
            _historyService.Save(_history.ToList());
            UpdateHistoryButtonLabel();

            if (_settings.AutoCopyResult && !string.IsNullOrWhiteSpace(finalResult))
            {
                TrySetClipboardText(finalResult);
                TxtStatus.Text = T("TranscribedCopied");
            }
            else
            {
                TxtStatus.Text = T("TranscribedDone");
            }
        }
        catch (OperationCanceledException)
        {
            if (!_isClosing) TxtStatus.Text = T("TranscribeCanceled");
        }
        catch (Exception ex)
        {
            if (!_isClosing)
            {
                TxtStatus.Text = T("TranscribeError");
                MessageBox.Show(ex.Message, T("TranscribeErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            if (!_isClosing) SetTranscribingState(false);
        }
    }

    private void SetTranscribingState(bool busy)
    {
        _isTranscribing = busy;
        ProgressTranscribing.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        BtnTranscribe.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
        BtnCancel.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        BtnBrowseAnother.IsEnabled = !busy;
        BtnProviderGemini.IsEnabled = !busy;
        BtnProviderGroq.IsEnabled = !busy;
        ChkSeparateSpeakers.IsEnabled = !busy;
        BtnMicRecord.IsEnabled = !busy;
        BtnSummarize.IsEnabled = !busy && !string.IsNullOrWhiteSpace(_originalText);
        BtnTranslate.IsEnabled = !busy && !string.IsNullOrWhiteSpace(_originalText);
    }

    private void BtnTranslate_Click(object sender, RoutedEventArgs e)
    {
        if (BtnTranslate.ContextMenu is { } menu)
        {
            menu.PlacementTarget = BtnTranslate;
            menu.IsOpen = true;
        }
    }

    private async void MenuTranslateEn_Click(object sender, RoutedEventArgs e) => await TranslateCurrentAsync(toEnglish: true);
    private async void MenuTranslateAr_Click(object sender, RoutedEventArgs e) => await TranslateCurrentAsync(toEnglish: false);

    private async Task TranslateCurrentAsync(bool toEnglish)
    {
        var sourceText = _showingSummary && !string.IsNullOrWhiteSpace(_summaryText) ? _summaryText : _originalText;
        if (_isTranscribing || string.IsNullOrWhiteSpace(sourceText)) return;

        var geminiKey = SettingsService.Unprotect(_settings.EncryptedGeminiApiKey);
        var groqKey = SettingsService.Unprotect(_settings.EncryptedGroqApiKey);
        bool useGemini = (_settings.Provider == TranscriptionProvider.Gemini && !string.IsNullOrWhiteSpace(geminiKey))
                         || string.IsNullOrWhiteSpace(groqKey);

        var activeKey = useGemini ? geminiKey : groqKey;
        if (string.IsNullOrWhiteSpace(activeKey))
        {
            MessageBox.Show(T("ApiNeedAnyMsg"), T("ApiRequiredTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
            OpenSettingsDialog();
            return;
        }

        SetTranscribingState(true);
        _cts = new CancellationTokenSource();

        try
        {
            TxtStatus.Text = T("Translating", useGemini ? "Gemini" : "Groq");
            var translated = useGemini
                ? await _geminiService.TranslateTextAsync(sourceText, toEnglish, geminiKey, _settings.GeminiModel, _cts.Token)
                : await _groqService.TranslateTextAsync(sourceText, toEnglish, groqKey, _cts.Token);

            SetOriginalTranscript(translated);
            if (_settings.AutoCopyResult && !string.IsNullOrWhiteSpace(translated))
            {
                TrySetClipboardText(translated);
                TxtStatus.Text = T("TranslatedCopied");
            }
            else
            {
                TxtStatus.Text = T("TranslatedDone");
            }
        }
        catch (OperationCanceledException)
        {
            if (!_isClosing) TxtStatus.Text = T("TranscribeCanceled");
        }
        catch (Exception ex)
        {
            if (!_isClosing)
            {
                TxtStatus.Text = T("TranscribeError");
                MessageBox.Show(ex.Message, T("TranscribeErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            if (!_isClosing) SetTranscribingState(false);
        }
    }

    // --- Post-Transcription Summarization ---

    private void SetOriginalTranscript(string text)
    {
        _originalText = text;
        _summaryText = string.Empty;
        _showingSummary = false;
        PanelResultTabs.Visibility = Visibility.Collapsed;

        _suppressTextChanged = true;
        TxtResult.Text = _originalText;
        _suppressTextChanged = false;

        UpdateResultStatsAndButtons();
    }

    private void ShowResultTab(bool showSummary)
    {
        _showingSummary = showSummary;
        _suppressTextChanged = true;
        TxtResult.Text = showSummary ? _summaryText : _originalText;
        _suppressTextChanged = false;

        SetModePill(BtnTabOriginal, !showSummary);
        SetModePill(BtnTabSummary, showSummary);
        UpdateResultStatsAndButtons();
    }

    private void BtnTabOriginal_Click(object sender, RoutedEventArgs e) => ShowResultTab(false);
    private void BtnTabSummary_Click(object sender, RoutedEventArgs e) => ShowResultTab(true);

    private async void BtnSummarize_Click(object sender, RoutedEventArgs e)
    {
        if (_isTranscribing || string.IsNullOrWhiteSpace(_originalText)) return;

        // Prefer active provider's key, or fall back to whichever key is configured
        var geminiKey = SettingsService.Unprotect(_settings.EncryptedGeminiApiKey);
        var groqKey = SettingsService.Unprotect(_settings.EncryptedGroqApiKey);

        bool useGemini = (_settings.Provider == TranscriptionProvider.Gemini && !string.IsNullOrWhiteSpace(geminiKey))
                         || string.IsNullOrWhiteSpace(groqKey);

        var activeKey = useGemini ? geminiKey : groqKey;
        if (string.IsNullOrWhiteSpace(activeKey))
        {
            MessageBox.Show(
                T("ApiNeedAnyMsg"),
                T("ApiRequiredTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            OpenSettingsDialog();
            return;
        }

        SetTranscribingState(true);
        _cts = new CancellationTokenSource();

        try
        {
            TxtStatus.Text = useGemini
                ? T("SummarizingGemini", _settings.GeminiModel)
                : T("SummarizingGroq");

            var summary = useGemini
                ? await _geminiService.SummarizeTextAsync(_originalText, geminiKey, _settings.GeminiModel, _cts.Token)
                : await _groqService.SummarizeTextAsync(_originalText, groqKey, _cts.Token);

            _summaryText = summary;
            PanelResultTabs.Visibility = Visibility.Visible;
            ShowResultTab(true);

            if (_settings.AutoCopyResult && !string.IsNullOrWhiteSpace(summary))
            {
                TrySetClipboardText(summary);
                TxtStatus.Text = T("SummarizedCopied");
            }
            else
            {
                TxtStatus.Text = T("SummarizedDone");
            }
        }
        catch (OperationCanceledException)
        {
            if (!_isClosing) TxtStatus.Text = T("SummarizeCanceled");
        }
        catch (Exception ex)
        {
            if (!_isClosing)
            {
                TxtStatus.Text = T("SummarizeError");
                MessageBox.Show(ex.Message, T("SummarizeErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            if (!_isClosing) SetTranscribingState(false);
        }
    }

    // --- Result Actions ---

    private void TxtResult_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_suppressTextChanged)
        {
            if (_showingSummary)
                _summaryText = TxtResult.Text;
            else
                _originalText = TxtResult.Text;
        }

        UpdateResultStatsAndButtons();
    }

    private void UpdateResultStatsAndButtons()
    {
        var text = TxtResult.Text;
        TxtPlaceholder.Visibility = string.IsNullOrEmpty(text) ? Visibility.Visible : Visibility.Collapsed;
        BtnSummarize.IsEnabled = !_isTranscribing && !string.IsNullOrWhiteSpace(_originalText);
        BtnTranslate.IsEnabled = !_isTranscribing && !string.IsNullOrWhiteSpace(_originalText);

        if (string.IsNullOrWhiteSpace(text))
        {
            TxtStats.Text = string.Empty;
        }
        else
        {
            var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
            var label = _showingSummary ? T("StatsSummaryLabel") : T("StatsOriginalLabel");
            TxtStats.Text = PanelResultTabs.Visibility == Visibility.Visible
                ? T("StatsWithLabel", label, words, text.Length)
                : T("StatsPlain", words, text.Length);
        }
    }

    private static bool TrySetClipboardText(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async void BtnCopy_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtResult.Text)) return;
        if (!TrySetClipboardText(TxtResult.Text)) return;

        BtnCopy.Content = T("CopiedBtn");
        TxtStatus.Text = _showingSummary ? T("CopiedSummaryStatus") : T("CopiedTextStatus");

        await Task.Delay(1500);
        if (!_isClosing) BtnCopy.Content = T("CopyBtn");
    }

    private void BtnSaveTxt_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtResult.Text)) return;

        var baseName = _loadedFiles.Count > 0
            ? Path.GetFileNameWithoutExtension(_loadedFiles[0])
            : "voice_transcript";
        var defaultName = _showingSummary ? $"{baseName}_summary" : baseName;

        var dialog = new SaveFileDialog
        {
            Title = _showingSummary ? T("SaveTitleSummary") : T("SaveTitleTranscript"),
            FileName = defaultName,
            Filter = T("SaveFilter")
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var providerName = _settings.Provider == TranscriptionProvider.Gemini ? "Gemini" : "Groq";
                ExportService.ExportTranscript(
                    dialog.FileName,
                    baseName,
                    providerName,
                    _currentDurationText,
                    _originalText,
                    _summaryText,
                    _showingSummary,
                    _settings.Language == AppLanguage.Arabic);

                TxtStatus.Text = T("SavedTo", dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private void BtnExportHistory_Click(object sender, RoutedEventArgs e)
    {
        if (_history.Count == 0) return;

        var dialog = new SaveFileDialog
        {
            Title = T("ExportHistoryTitle"),
            FileName = $"VoiceToText_History_{DateTime.Now:yyyy-MM-dd}",
            Filter = T("ExportHistoryFilter")
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                ExportService.ExportHistory(dialog.FileName, _history.ToList(), _settings.Language == AppLanguage.Arabic);
                TxtStatus.Text = T("SavedTo", dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        SetOriginalTranscript(string.Empty);
        TxtStatus.Text = T("StatusReady");
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void BtnMaximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Closed(object sender, EventArgs e)
    {
        _isClosing = true;
        try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
        _micTimer.Stop();
        _playbackTimer.Stop();
        _micRecorder.Dispose();
        _hotkeyService.Dispose();
        StopPlayback();
    }
}
