using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Navigation;
using VoiceToText.Models;
using VoiceToText.Services;

namespace VoiceToText;

public partial class SettingsWindow : Window
{
    public AppSettings Settings { get; }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        int useDark = 1;
        DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int));
    }

    public SettingsWindow(AppSettings currentSettings)
    {
        InitializeComponent();
        Settings = currentSettings;

        PwdGeminiKey.Password = SettingsService.Unprotect(Settings.EncryptedGeminiApiKey);
        PwdGroqKey.Password = SettingsService.Unprotect(Settings.EncryptedGroqApiKey);

        SelectComboItem(CmbGeminiModel, Settings.GeminiModel);
        SelectComboItem(CmbGroqModel, Settings.GroqModel);

        ChkAutoTranscribe.IsChecked = Settings.AutoTranscribeOnDrop;
        ChkAutoCopy.IsChecked = Settings.AutoCopyResult;
        CmbLanguage.SelectedIndex = Settings.Language == AppLanguage.Arabic ? 0 : 1;
        TxtSettingsVersion.Text = $"v{UpdateCheckService.CurrentVersion}";
        ApplyLanguage(Settings.Language);
    }

    private void CmbLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        var lang = CmbLanguage.SelectedIndex == 1 ? AppLanguage.English : AppLanguage.Arabic;
        ApplyLanguage(lang);
    }

    private void ApplyLanguage(AppLanguage lang)
    {
        FlowDirection = lang == AppLanguage.Arabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Title = LocalizationService.Get(lang, "SettingsWindowTitle");
        TxtSettingsHeader.Text = LocalizationService.Get(lang, "SettingsHeader");
        TxtSettingsSubheader.Text = LocalizationService.Get(lang, "SettingsSubheader");
        TxtGeminiTitle.Text = LocalizationService.Get(lang, "SettingsGeminiTitle");
        RunGetGeminiKey.Text = LocalizationService.Get(lang, "SettingsGetKey");
        TxtGeminiModelLabel.Text = LocalizationService.Get(lang, "SettingsModelLabel");
        TxtGroqTitle.Text = LocalizationService.Get(lang, "SettingsGroqTitle");
        RunGetGroqKey.Text = LocalizationService.Get(lang, "SettingsGetKey");
        TxtGroqModelLabel.Text = LocalizationService.Get(lang, "SettingsModelLabel");
        TxtLangLabel.Text = LocalizationService.Get(lang, "SettingsLangLabel");
        ChkAutoTranscribe.Content = LocalizationService.Get(lang, "SettingsAutoTranscribe");
        ChkAutoCopy.Content = LocalizationService.Get(lang, "SettingsAutoCopy");
        BtnSave.Content = LocalizationService.Get(lang, "SettingsSaveBtn");
        BtnCancel.Content = LocalizationService.Get(lang, "SettingsCancelBtn");
        BtnCheckUpdates.Content = LocalizationService.Get(lang, "SettingsCheckUpdates");
    }

    private async void BtnCheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        var lang = CmbLanguage.SelectedIndex == 1 ? AppLanguage.English : AppLanguage.Arabic;
        BtnCheckUpdates.IsEnabled = false;
        BtnCheckUpdates.Content = LocalizationService.Get(lang, "SettingsCheckingUpdates");
        try
        {
            var checker = new UpdateCheckService();
            var result = await checker.CheckForUpdatesAsync();
            if (result.HasUpdate && !string.IsNullOrWhiteSpace(result.ReleaseUrl))
            {
                var choice = MessageBox.Show(
                    LocalizationService.Get(lang, "SettingsOpenReleasePrompt", result.Message),
                    LocalizationService.Get(lang, "SettingsUpdateAvailTitle"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (choice == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(result.ReleaseUrl) { UseShellExecute = true });
                }
            }
            else
            {
                MessageBox.Show(result.Message, LocalizationService.Get(lang, "SettingsUpdateCheckTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationService.Get(lang, "SettingsUpdateCheckTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            BtnCheckUpdates.Content = LocalizationService.Get(lang, "SettingsCheckUpdates");
            BtnCheckUpdates.IsEnabled = true;
        }
    }

    private static void SelectComboItem(ComboBox combo, string value)
    {
        foreach (ComboBoxItem item in combo.Items)
        {
            if (string.Equals(item.Content?.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = item;
                return;
            }
        }
        combo.SelectedIndex = 0;
    }

    private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        e.Handled = true;
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        Settings.EncryptedGeminiApiKey = SettingsService.Protect(PwdGeminiKey.Password);
        Settings.EncryptedGroqApiKey = SettingsService.Protect(PwdGroqKey.Password);

        if (CmbGeminiModel.SelectedItem is ComboBoxItem gItem && gItem.Content is string gModel)
            Settings.GeminiModel = gModel;

        if (CmbGroqModel.SelectedItem is ComboBoxItem qItem && qItem.Content is string qModel)
            Settings.GroqModel = qModel;

        Settings.Language = CmbLanguage.SelectedIndex == 1 ? AppLanguage.English : AppLanguage.Arabic;
        Settings.AutoTranscribeOnDrop = ChkAutoTranscribe.IsChecked == true;
        Settings.AutoCopyResult = ChkAutoCopy.IsChecked == true;

        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
