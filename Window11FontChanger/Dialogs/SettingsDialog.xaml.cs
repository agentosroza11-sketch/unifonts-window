using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Window11FontChanger.Services;

namespace Window11FontChanger.Dialogs;

public sealed partial class SettingsDialog : ContentDialog
{
    private readonly Func<AppThemeMode, ElementTheme> _themeResolver;
    private readonly string _activeFontFamily;
    private bool _isInitializing;

    public AppSettings ResultSettings { get; }

    public SettingsDialog(
        AppSettings currentSettings,
        string activeFontFamily,
        Func<AppThemeMode, ElementTheme> themeResolver,
        XamlRoot xamlRoot,
        ElementTheme initialTheme)
    {
        InitializeComponent();

        ResultSettings = currentSettings.Clone();
        _activeFontFamily = string.IsNullOrWhiteSpace(activeFontFamily) ? "AgentosUI" : activeFontFamily;
        _themeResolver = themeResolver;
        XamlRoot = xamlRoot;
        RequestedTheme = initialTheme;

        if (xamlRoot.Size.Width > 0 && xamlRoot.Size.Height > 0)
        {
            ContentRootGrid.Width = Math.Min(632, Math.Max(420, xamlRoot.Size.Width - 64));
            ContentRootGrid.Height = Math.Min(410, Math.Max(300, xamlRoot.Size.Height - 160));
        }

        string logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppLogo.png");
        if (File.Exists(logoPath))
        {
            AboutLogoImage.Source = new BitmapImage(new Uri(logoPath));
        }

        _isInitializing = true;
        PopulateControls();
        SidebarNavList.SelectedIndex = 0;
        _isInitializing = false;

        PrimaryButtonClick += OnPrimaryButtonClick;

        ApplyDialogLocalization();
        UpdateKhmerPreviewAndGlyphCheck();
    }

    private void PopulateControls()
    {
        LanguageCombo.Items.Clear();
        LanguageCombo.Items.Add(new ComboBoxItem { Tag = AppLanguage.Khmer });
        LanguageCombo.Items.Add(new ComboBoxItem { Tag = AppLanguage.English });
        LanguageCombo.SelectedIndex = ResultSettings.Language == AppLanguage.Khmer ? 0 : 1;

        AppThemeCombo.Items.Clear();
        AppThemeCombo.Items.Add(new ComboBoxItem { Tag = AppThemeMode.System });
        AppThemeCombo.Items.Add(new ComboBoxItem { Tag = AppThemeMode.Dark });
        AppThemeCombo.Items.Add(new ComboBoxItem { Tag = AppThemeMode.Light });
        AppThemeCombo.SelectedIndex = ResultSettings.ThemeMode switch
        {
            AppThemeMode.Dark => 1,
            AppThemeMode.Light => 2,
            _ => 0
        };

        ShowHintsToggle.IsOn = ResultSettings.ShowShortcutHintsBar;
        KhmerLineHeightBox.Value = Math.Clamp(ResultSettings.KhmerLineHeight, 1.2, 2.0);
    }

    private void ApplyDialogLocalization()
    {
        AppLanguage lang = ResultSettings.Language;

        DialogTitleText.Text = LocalizationService.Get("settings_title", lang);
        PrimaryButtonText = LocalizationService.Get("dialog_apply", lang);
        CloseButtonText = LocalizationService.Get("dialog_cancel", lang);
        AutomationProperties.SetName(ModalCloseButton, LocalizationService.Get("a11y_close_modal", lang));

        NavAppearanceText.Text = LocalizationService.Get("settings_nav_appearance", lang);
        NavFontsText.Text = LocalizationService.Get("settings_nav_fonts", lang);
        NavAboutText.Text = LocalizationService.Get("settings_nav_about", lang);
        SidebarLanguageText.Text = LocalizationService.Get("settings_lang_footer", lang);

        LanguageHeaderText.Text = LocalizationService.Get("settings_lang_header", lang);
        LanguageDescText.Text = LocalizationService.Get("settings_lang_desc", lang);
        ThemeHeaderText.Text = LocalizationService.Get("settings_theme_header", lang);
        ThemeDescText.Text = LocalizationService.Get("settings_theme_desc", lang);
        HintsHeaderText.Text = LocalizationService.Get("settings_hints_header", lang);
        HintsDescText.Text = LocalizationService.Get("settings_hints_desc", lang);

        bool prevInit = _isInitializing;
        _isInitializing = true;
        try
        {
            if (LanguageCombo.Items.Count == 2)
            {
                int selectedLangIdx = LanguageCombo.SelectedIndex;
                ((ComboBoxItem)LanguageCombo.Items[0]).Content = LocalizationService.Get("khmer", lang);
                ((ComboBoxItem)LanguageCombo.Items[1]).Content = LocalizationService.Get("english", lang);
                LanguageCombo.SelectedIndex = -1;
                LanguageCombo.SelectedIndex = selectedLangIdx;
            }

            if (AppThemeCombo.Items.Count == 3)
            {
                int selectedThemeIdx = AppThemeCombo.SelectedIndex;
                ((ComboBoxItem)AppThemeCombo.Items[0]).Content = LocalizationService.Get("theme_system", lang);
                ((ComboBoxItem)AppThemeCombo.Items[1]).Content = LocalizationService.Get("theme_dark", lang);
                ((ComboBoxItem)AppThemeCombo.Items[2]).Content = LocalizationService.Get("theme_light", lang);
                AppThemeCombo.SelectedIndex = -1;
                AppThemeCombo.SelectedIndex = selectedThemeIdx;
            }
        }
        finally
        {
            _isInitializing = prevInit;
        }

        KhmerLineHeightHeaderText.Text = LocalizationService.Get("settings_khmer_lh_header", lang);
        KhmerLineHeightDescText.Text = LocalizationService.Get("settings_khmer_lh_desc", lang);
        GlyphCheckHeaderText.Text = LocalizationService.Get("settings_glyph_check_header", lang);
        GlyphCheckDescText.Text = LocalizationService.Get("settings_glyph_check_desc", lang);
        KhmerSampleHeaderText.Text = LocalizationService.Get("settings_sample_header", lang);
        KhmerSamplePreviewText.Text = LocalizationService.Get("preview_sample_km", lang);

        AboutVersionBadge.Text = $"v{LocalizationService.Get("version_full", lang)}";
        AboutTaglineText.Text = LocalizationService.Get("about_tagline", lang);
        AboutArchText.Text = LocalizationService.Get("about_arch", lang);
        AboutSettingsPathText.Text = LocalizationService.Get("about_settings_path", lang);
        AboutCopyrightText.Text = LocalizationService.Get("footer_copyright", lang);
        AboutDeveloperText.Text = LocalizationService.Get("footer_creator", lang);

        FontFamily = lang == AppLanguage.Khmer
            ? new FontFamily("AgentosUI, Leelawadee UI, Segoe UI Variable, Segoe UI")
            : new FontFamily("Segoe UI Variable, Segoe UI");

        UpdateKhmerPreviewAndGlyphCheck();
    }

    private void UpdateKhmerPreviewAndGlyphCheck()
    {
        AppLanguage lang = ResultSettings.Language;
        double lh = double.IsNaN(KhmerLineHeightBox.Value)
            ? 1.45
            : Math.Clamp(KhmerLineHeightBox.Value, 1.2, 2.0);
        ResultSettings.KhmerLineHeight = Math.Round(lh, 2);

        KhmerSamplePreviewText.FontFamily = new FontFamily($"{_activeFontFamily}, AgentosUI, Leelawadee UI");
        KhmerSamplePreviewText.LineHeight = Math.Round(KhmerSamplePreviewText.FontSize * ResultSettings.KhmerLineHeight, 1);

        var coverage = Win32FontMetricsService.CheckKhmerGlyphCoverage(_activeFontFamily);
        if (coverage.IsComplete)
        {
            GlyphCoverageInfoBar.Severity = InfoBarSeverity.Success;
            GlyphCoverageInfoBar.Title = LocalizationService.Get("glyph_ok_title", lang);
            GlyphCoverageInfoBar.Message = LocalizationService.Format("glyph_ok_msg", lang, coverage.FontFamily);
        }
        else
        {
            GlyphCoverageInfoBar.Severity = InfoBarSeverity.Warning;
            GlyphCoverageInfoBar.Title = LocalizationService.Get("glyph_warn_title", lang);
            GlyphCoverageInfoBar.Message = LocalizationService.Format("glyph_warn_msg", lang, coverage.FontFamily);
        }
    }

    private void OnSidebarSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SidebarNavList.SelectedItem is not ListViewItem { Tag: string tag })
        {
            return;
        }

        AppearanceSection.Visibility = tag == "appearance" ? Visibility.Visible : Visibility.Collapsed;
        FontsSection.Visibility = tag == "fonts" ? Visibility.Visible : Visibility.Collapsed;
        AboutSection.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnLanguageComboChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing)
        {
            return;
        }

        if (LanguageCombo.SelectedItem is ComboBoxItem { Tag: AppLanguage lang })
        {
            ResultSettings.Language = lang;
            ApplyDialogLocalization();
        }
    }

    private void OnSidebarLanguageClick(object sender, RoutedEventArgs e)
    {
        AppLanguage next = ResultSettings.Language == AppLanguage.Khmer
            ? AppLanguage.English
            : AppLanguage.Khmer;
        ResultSettings.Language = next;

        _isInitializing = true;
        LanguageCombo.SelectedIndex = next == AppLanguage.Khmer ? 0 : 1;
        _isInitializing = false;

        ApplyDialogLocalization();
    }

    private void OnAppThemeComboChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing)
        {
            return;
        }

        if (AppThemeCombo.SelectedItem is ComboBoxItem { Tag: AppThemeMode mode })
        {
            ResultSettings.ThemeMode = mode;
            // Live-preview Light/Dark immediately inside SettingsDialog before clicking Apply
            RequestedTheme = _themeResolver(mode);
        }
    }

    private void OnKhmerLineHeightChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_isInitializing)
        {
            return;
        }

        UpdateKhmerPreviewAndGlyphCheck();
    }

    private void OnModalCloseClick(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        ResultSettings.ShowShortcutHintsBar = ShowHintsToggle.IsOn;
        if (!double.IsNaN(KhmerLineHeightBox.Value))
        {
            ResultSettings.KhmerLineHeight = Math.Round(Math.Clamp(KhmerLineHeightBox.Value, 1.2, 2.0), 2);
        }
    }
}
