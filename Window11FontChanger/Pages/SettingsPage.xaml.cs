using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Window11FontChanger.Services;

namespace Window11FontChanger.Pages;

public sealed partial class SettingsPage : Page
{
    private MainWindow? _hostWindow;
    private FontSessionService? _session;
    private bool _isInitializing;

    public SettingsPage()
    {
        InitializeComponent();
        Loaded += OnPageLoaded;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        UnsubscribeSession();
        _hostWindow = e.Parameter as MainWindow;
        _session = _hostWindow?.Session;
        SubscribeSession();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        UnsubscribeSession();
    }

    private void SubscribeSession()
    {
        if (_session is null)
        {
            return;
        }

        _session.LocalizationChanged += OnSessionLocalizationChanged;
        _session.UiTypographyChanged += OnSessionUiTypographyChanged;
    }

    private void UnsubscribeSession()
    {
        if (_session is null)
        {
            return;
        }

        _session.LocalizationChanged -= OnSessionLocalizationChanged;
        _session.UiTypographyChanged -= OnSessionUiTypographyChanged;
    }

    private async void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        if (_session is null)
        {
            return;
        }

        string logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppLogo.png");
        if (File.Exists(logoPath))
        {
            AboutLogoImage.Source = new BitmapImage(new Uri(logoPath));
        }

        var installedFonts = await _session.GetInstalledFontsAsync();

        _isInitializing = true;
        PopulateControls(installedFonts);
        _isInitializing = false;

        ApplyLocalization();
        UpdateTypographyPreview();
    }

    private void PopulateControls(IReadOnlyList<Models.FontFamilyItem> installedFonts)
    {
        if (_session is null)
        {
            return;
        }

        LanguageCombo.Items.Clear();
        LanguageCombo.Items.Add(new ComboBoxItem { Tag = AppLanguage.Khmer });
        LanguageCombo.Items.Add(new ComboBoxItem { Tag = AppLanguage.English });
        LanguageCombo.SelectedIndex = _session.Settings.Language == AppLanguage.Khmer ? 0 : 1;

        ThemeCombo.Items.Clear();
        ThemeCombo.Items.Add(new ComboBoxItem { Tag = AppThemeMode.System });
        ThemeCombo.Items.Add(new ComboBoxItem { Tag = AppThemeMode.Light });
        ThemeCombo.Items.Add(new ComboBoxItem { Tag = AppThemeMode.Dark });
        ThemeCombo.SelectedIndex = _session.Settings.ThemeMode switch
        {
            AppThemeMode.Light => 1,
            AppThemeMode.Dark => 2,
            _ => 0
        };

        PopulateFontCombo(
            PrimaryFontCombo,
            installedFonts.Select(f => f.Name),
            _session.Settings.PrimaryFont,
            AppSettings.DefaultPrimaryFont);

        var khmerPreferred = installedFonts
            .Where(f => f.IsKhmerOrAgentOs)
            .Select(f => f.Name)
            .Concat(installedFonts.Where(f => !f.IsKhmerOrAgentOs).Select(f => f.Name));
        PopulateFontCombo(
            KhmerFontCombo,
            khmerPreferred,
            _session.Settings.KhmerFont,
            AppSettings.DefaultKhmerFont);

        UiFontSizeBox.Value = Math.Clamp(_session.Settings.UiFontSize, 8.0, 20.0);
        KhmerLineHeightBox.Value = Math.Clamp(_session.Settings.KhmerLineHeight, 1.0, 2.2);
    }

    private static void PopulateFontCombo(
        ComboBox combo,
        IEnumerable<string> fontNames,
        string selectedFont,
        string defaultFont)
    {
        combo.Items.Clear();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ordered = new List<string>();

        if (!string.IsNullOrWhiteSpace(defaultFont) && seen.Add(defaultFont))
        {
            ordered.Add(defaultFont);
        }

        if (!string.IsNullOrWhiteSpace(selectedFont) && seen.Add(selectedFont))
        {
            ordered.Add(selectedFont);
        }

        foreach (string name in fontNames)
        {
            if (!string.IsNullOrWhiteSpace(name) && seen.Add(name))
            {
                ordered.Add(name);
            }
        }

        int selectedIndex = 0;
        for (int i = 0; i < ordered.Count; i++)
        {
            string name = ordered[i];
            combo.Items.Add(new ComboBoxItem { Content = name, Tag = name });
            if (string.Equals(name, selectedFont, StringComparison.OrdinalIgnoreCase))
            {
                selectedIndex = i;
            }
        }

        if (combo.Items.Count > 0)
        {
            combo.SelectedIndex = selectedIndex;
        }
    }

    private void OnSessionLocalizationChanged(object? sender, EventArgs e) => ApplyLocalization();

    private void OnSessionUiTypographyChanged(object? sender, EventArgs e) => UpdateTypographyPreview();

    private void ApplyLocalization()
    {
        if (_session is null)
        {
            return;
        }

        var loc = _session.Loc;
        FontFamily = _session.GetUiFontFamily();
        FontSize = _session.GetUiFontDipSize();

        PageTitleText.Text = loc.Get("settings_title");
        SubtitleText.Text = loc.Get("settings_subtitle");

        AppearanceSectionHeader.Text = loc.Get("settings_section_appearance");
        FontsSectionHeader.Text = loc.Get("settings_section_fonts");
        HelpSectionHeader.Text = loc.Get("settings_section_help");
        AboutSectionHeader.Text = loc.Get("settings_section_about");

        LanguageHeaderText.Text = loc.Get("settings_lang_header");
        LanguageDescText.Text = loc.Get("settings_lang_desc");
        ThemeHeaderText.Text = loc.Get("settings_theme_header");
        ThemeDescText.Text = loc.Get("settings_theme_desc");

        PrimaryFontHeaderText.Text = loc.Get("settings_primary_font_header");
        PrimaryFontDescText.Text = loc.Get("settings_primary_font_desc");
        KhmerFontHeaderText.Text = loc.Get("settings_khmer_font_header");
        KhmerFontDescText.Text = loc.Get("settings_khmer_font_desc");
        UiFontSizeHeaderText.Text = loc.Get("settings_font_size_header");
        UiFontSizeDescText.Text = loc.Get("settings_font_size_desc");

        KhmerLineHeightHeaderText.Text = loc.Get("settings_khmer_lh_header");
        KhmerLineHeightDescText.Text = loc.Get("settings_khmer_lh_desc");
        KhmerSampleHeaderText.Text = loc.Get("settings_sample_header");
        ResetTypographyButton.Content = loc.Get("settings_reset_typography");
        PrimarySamplePreviewText.Text = loc.Get("preview_sample_en");
        KhmerSamplePreviewText.Text = loc.Get("preview_sample_km");

        ShortcutsHeaderText.Text = loc.Get("settings_shortcuts_header");
        ShortcutsDescText.Text = loc.Get("settings_shortcuts_desc");
        ViewShortcutsButton.Content = loc.Get("settings_shortcuts_button");

        AboutVersionBadge.Text = $"v{loc.Get("version_full")}";
        AboutTaglineText.Text = loc.Get("about_tagline");
        AboutArchText.Text = loc.Get("about_arch");
        AboutSettingsPathText.Text = loc.Get("about_settings_path");
        AboutCopyrightText.Text = loc.Get("footer_copyright");
        AboutDeveloperText.Text = loc.Get("footer_creator");
        OpenSettingsFolderButton.Content = loc.Get("settings_open_folder");

        bool prevInit = _isInitializing;
        _isInitializing = true;
        try
        {
            if (LanguageCombo.Items.Count == 2)
            {
                int idx = LanguageCombo.SelectedIndex;
                ((ComboBoxItem)LanguageCombo.Items[0]).Content = loc.Get("khmer");
                ((ComboBoxItem)LanguageCombo.Items[1]).Content = loc.Get("english");
                LanguageCombo.SelectedIndex = -1;
                LanguageCombo.SelectedIndex = idx;
            }

            if (ThemeCombo.Items.Count == 3)
            {
                int idx = ThemeCombo.SelectedIndex;
                ((ComboBoxItem)ThemeCombo.Items[0]).Content = loc.Get("theme_system");
                ((ComboBoxItem)ThemeCombo.Items[1]).Content = loc.Get("theme_light");
                ((ComboBoxItem)ThemeCombo.Items[2]).Content = loc.Get("theme_dark");
                ThemeCombo.SelectedIndex = -1;
                ThemeCombo.SelectedIndex = idx;
            }
        }
        finally
        {
            _isInitializing = prevInit;
        }
    }

    private void UpdateTypographyPreview()
    {
        if (_session is null)
        {
            return;
        }

        var uiFontFamily = _session.GetUiFontFamily();
        double dipSize = _session.GetUiFontDipSize();
        double lineHeight = _session.GetUiLineHeight(dipSize);

        FontFamily = uiFontFamily;
        FontSize = dipSize;

        PrimarySamplePreviewText.FontFamily = uiFontFamily;
        PrimarySamplePreviewText.FontSize = dipSize;
        PrimarySamplePreviewText.LineHeight = lineHeight;

        KhmerSamplePreviewText.FontFamily = uiFontFamily;
        KhmerSamplePreviewText.FontSize = dipSize;
        KhmerSamplePreviewText.LineHeight = lineHeight;
    }

    private void OnPrimaryFontSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _session is null)
        {
            return;
        }

        if (PrimaryFontCombo.SelectedItem is ComboBoxItem { Tag: string family })
        {
            _session.SetPrimaryFont(family);
        }
    }

    private void OnKhmerFontSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _session is null)
        {
            return;
        }

        if (KhmerFontCombo.SelectedItem is ComboBoxItem { Tag: string family })
        {
            _session.SetKhmerFont(family);
        }
    }

    private void OnUiFontSizeChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_isInitializing || _session is null || double.IsNaN(sender.Value))
        {
            return;
        }

        _session.SetUiFontSize(sender.Value);
    }

    private void OnLanguageSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _session is null)
        {
            return;
        }

        if (LanguageCombo.SelectedItem is ComboBoxItem { Tag: AppLanguage lang })
        {
            _session.SetLanguage(lang);
        }
    }

    private void OnThemeSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _session is null)
        {
            return;
        }

        if (ThemeCombo.SelectedItem is ComboBoxItem { Tag: AppThemeMode mode })
        {
            _session.SetThemeMode(mode);
        }
    }

    private void OnKhmerLineHeightChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_isInitializing || _session is null || double.IsNaN(sender.Value))
        {
            return;
        }

        _session.SetKhmerLineHeight(sender.Value);
    }

    private void OnResetTypographyClick(object sender, RoutedEventArgs e)
    {
        if (_session is null)
        {
            return;
        }

        _session.ResetUiTypographyToDefaults();

        _isInitializing = true;
        try
        {
            SelectComboItemByTag(PrimaryFontCombo, AppSettings.DefaultPrimaryFont);
            SelectComboItemByTag(KhmerFontCombo, AppSettings.DefaultKhmerFont);
            UiFontSizeBox.Value = AppSettings.DefaultUiFontSize;
            KhmerLineHeightBox.Value = AppSettings.DefaultLineHeight;
        }
        finally
        {
            _isInitializing = false;
        }

        UpdateTypographyPreview();
    }

    private static void SelectComboItemByTag(ComboBox combo, string tagValue)
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is ComboBoxItem { Tag: string tag } &&
                string.Equals(tag, tagValue, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedIndex = i;
                return;
            }
        }
    }

    private async void OnViewShortcutsClick(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is not null)
        {
            await _hostWindow.ShowShortcutsDialogAsync();
        }
    }

    private void OnOpenSettingsFolderClick(object sender, RoutedEventArgs e)
    {
        try
        {
            string? dir = Path.GetDirectoryName(AppSettingsService.SettingsFilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo
                {
                    FileName = dir,
                    UseShellExecute = true
                });
            }
        }
        catch
        {
            // Ignore shell launch errors in restricted environments
        }
    }
}
