using Window11FontChanger.Services;

namespace Window11FontChanger.Services;

public enum AppLanguage
{
    English,
    Khmer
}

public sealed class LocalizationService
{
    private static readonly Dictionary<string, string> En = new(StringComparer.Ordinal)
    {
        ["app_title"] = "Unifonts",
        ["window_title"] = "Unifonts",
        ["subtitle"] = "Customize Windows 11 system fonts for title bars, menus, icons, and more.",
        ["btn_default"] = "Default",
        ["btn_change_all"] = "Change All",
        ["btn_agentos"] = "AgentOS",
        ["btn_apply"] = "Apply",
        ["btn_change"] = "Change",
        ["col_element"] = "Element",
        ["col_font"] = "Font",
        ["footer_creator"] = "Developed by agentos",
        ["version"] = "5.3",
        ["footer_copyright"] = "Copyright @ by agentech",
        ["lang_tooltip"] = "Language: {0}",
        ["theme_tooltip_dark"] = "Switch to Light Mode",
        ["theme_tooltip_light"] = "Switch to Dark Mode",
        ["info_title"] = "Info",
        ["info_select"] = "Please select an element from the list.",
        ["select_font_for"] = "Select font for {0}",
        ["select_font_all"] = "Select font for all elements",
        ["success"] = "Success",
        ["success_msg"] = "Fonts applied successfully. You may need to restart applications or sign out and back in to see all changes.",
        ["error"] = "Error",
        ["error_msg"] = "Failed to apply fonts.",
        ["english"] = "English",
        ["khmer"] = "ភាសាខ្មែរ",
        ["search_fonts"] = "Search installed fonts...",
        ["font_family"] = "Font family",
        ["font_size"] = "Size (pt)",
        ["font_weight"] = "Weight",
        ["font_italic"] = "Italic",
        ["preview"] = "Preview",
        ["preview_sample_en"] = "The quick brown fox jumps over the lazy dog 0123456789",
        ["preview_sample_km"] = "ពុម្ពអក្សរខ្មែរ សួស្តីកម្ពុជា ០១២៣៤៥៦៧៨៩",
        ["dialog_ok"] = "Select",
        ["dialog_cancel"] = "Cancel",
        ["weight_light"] = "Light",
        ["weight_regular"] = "Regular",
        ["weight_semibold"] = "SemiBold",
        ["weight_bold"] = "Bold",
        ["hint_double_click"] = "Double-click any element or click Change to choose a font.",
        [Win32FontMetricsService.ElementIcon] = "Font Icon",
        [Win32FontMetricsService.ElementMessageBoxes] = "Font Message boxes",
        [Win32FontMetricsService.ElementTooltips] = "Font Tooltips",
        [Win32FontMetricsService.ElementMenus] = "Font Menus",
        [Win32FontMetricsService.ElementTitleBars] = "Font Title Bars",
        [Win32FontMetricsService.ElementPaletteTitles] = "Font Palette Titles",
    };

    private static readonly Dictionary<string, string> Km = new(StringComparer.Ordinal)
    {
        ["app_title"] = "Unifonts",
        ["window_title"] = "Unifonts",
        ["subtitle"] = "ប្ដូរពុម្ពអក្សរប្រព័ន្ធ Windows 11 សម្រាប់របារចំណងជើង ម៉ឺនុយ រូបតំណាង និងច្រើនទៀត។",
        ["btn_default"] = "លំនាំដើម",
        ["btn_change_all"] = "ផ្លាស់ប្តូរទាំងអស់",
        ["btn_agentos"] = "AgentOS",
        ["btn_apply"] = "អនុវត្ត",
        ["btn_change"] = "ផ្លាស់ប្តូរ",
        ["col_element"] = "ធាតុ",
        ["col_font"] = "ពុម្ពអក្សរ",
        ["footer_creator"] = "អភិវឌ្ឍដោយ agentos",
        ["version"] = "5.3",
        ["footer_copyright"] = "Copyright @ by agentech",
        ["lang_tooltip"] = "ភាសា: {0}",
        ["theme_tooltip_dark"] = "ប្ដូរទៅរបៀបភ្លឺ",
        ["theme_tooltip_light"] = "ប្ដូរទៅរបៀបងងឹត",
        ["info_title"] = "ព័ត៌មាន",
        ["info_select"] = "សូមជ្រើសរើសធាតុពីបញ្ជី។",
        ["select_font_for"] = "ជ្រើសរើសពុម្ពអក្សរសម្រាប់ {0}",
        ["select_font_all"] = "ជ្រើសរើសពុម្ពអក្សរសម្រាប់ធាតុទាំងអស់",
        ["success"] = "ជោគជ័យ",
        ["success_msg"] = "ពុម្ពអក្សរត្រូវបានអនុវត្តដោយជោគជ័យ។ អ្នកប្រហែលជាត្រូវចាប់ផ្ដើមកម្មវិធីឡើងវិញ ឬចាកចេញហើយចូលម្ដងទៀតដើម្បីមើលការផ្លាស់ប្តូរ។",
        ["error"] = "កំហុស",
        ["error_msg"] = "បរាជ័យក្នុងការអនុវត្តពុម្ពអក្សរ។",
        ["english"] = "English",
        ["khmer"] = "ភាសាខ្មែរ",
        ["search_fonts"] = "ស្វែងរកពុម្ពអក្សរ...",
        ["font_family"] = "គ្រួសារពុម្ពអក្សរ",
        ["font_size"] = "ទំហំ (pt)",
        ["font_weight"] = "កម្រាស់",
        ["font_italic"] = "ទ្រេត",
        ["preview"] = "មើលជាមុន",
        ["preview_sample_en"] = "The quick brown fox jumps over the lazy dog 0123456789",
        ["preview_sample_km"] = "ពុម្ពអក្សរខ្មែរ សួស្តីកម្ពុជា ០១២៣៤៥៦៧៨៩",
        ["dialog_ok"] = "ជ្រើសរើស",
        ["dialog_cancel"] = "បោះបង់",
        ["weight_light"] = "ស្តើង (Light)",
        ["weight_regular"] = "ធម្មតា (Regular)",
        ["weight_semibold"] = "កម្រាស់មធ្យម (SemiBold)",
        ["weight_bold"] = "ដិត (Bold)",
        ["hint_double_click"] = "ចុចពីរដងលើធាតុណាមួយ ឬចុច ផ្លាស់ប្តូរ ដើម្បីជ្រើសរើសពុម្ពអក្សរ។",
        [Win32FontMetricsService.ElementIcon] = "ពុម្ពអក្សររូបតំណាង (Icon)",
        [Win32FontMetricsService.ElementMessageBoxes] = "ពុម្ពអក្សរប្រអប់សារ (Message boxes)",
        [Win32FontMetricsService.ElementTooltips] = "ពុម្ពអក្សរជំនួយ (Tooltips)",
        [Win32FontMetricsService.ElementMenus] = "ពុម្ពអក្សរម៉ឺនុយ (Menus)",
        [Win32FontMetricsService.ElementTitleBars] = "ពុម្ពអក្សររបារចំណងជើង (Title Bars)",
        [Win32FontMetricsService.ElementPaletteTitles] = "ពុម្ពអក្សរចំណងជើងបន្ទះ (Palette Titles)",
    };

    public AppLanguage CurrentLanguage { get; set; } = AppLanguage.English;

    public string Get(string key)
    {
        var table = CurrentLanguage == AppLanguage.Khmer ? Km : En;
        return table.TryGetValue(key, out string? value) ? value : key;
    }

    public string Format(string key, params object[] args) =>
        string.Format(Get(key), args);

    public void Toggle()
    {
        CurrentLanguage = CurrentLanguage == AppLanguage.English
            ? AppLanguage.Khmer
            : AppLanguage.English;
    }
}
