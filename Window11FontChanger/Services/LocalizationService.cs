namespace Window11FontChanger.Services;

public enum AppLanguage
{
    Khmer,
    English
}

public sealed class LocalizationService
{
    private static readonly Dictionary<string, string> En = new(StringComparer.Ordinal)
    {
        ["app_title"] = "Unifonts",
        ["window_title"] = "Unifonts",
        ["subtitle"] = "Customize Windows 11 system fonts for title bars, menus, icons, and dialogs.",
        ["version"] = "5.4",
        ["version_full"] = "5.4.0",

        // Navigation
        ["nav_system_fonts"] = "System Fonts",
        ["nav_font_explorer"] = "Font Explorer",
        ["nav_shortcuts"] = "Keyboard Shortcuts",
        ["nav_settings"] = "Settings",

        // Font Explorer
        ["explorer_title"] = "Font Explorer",
        ["explorer_subtitle"] = "Browse installed fonts, verify Khmer Unicode glyph coverage, and assign fonts to Windows elements.",
        ["explorer_filter_khmer"] = "Khmer & AgentOS only",
        ["explorer_custom_sample_header"] = "Custom Preview Text",
        ["explorer_custom_sample_placeholder"] = "Type custom English or Khmer text to test...",
        ["explorer_apply_all"] = "Assign to All Elements",
        ["explorer_assign_element"] = "Assign to Element",
        ["explorer_assigned_title"] = "Font Assigned",
        ["explorer_assigned_all_msg"] = "Assigned {0} to all system elements. Click Apply to update Windows.",
        ["explorer_assigned_one_msg"] = "Assigned {0} to {1}. Click Apply to update Windows.",
        ["explorer_apply_now"] = "Apply to Windows",
        ["explorer_loading_fonts"] = "Loading installed fonts...",
        ["explorer_empty_state"] = "No installed fonts match your current search.",

        // Settings Page
        ["settings_subtitle"] = "Manage display language, theme, Khmer preview typography, and app information.",
        ["settings_section_appearance"] = "Appearance",
        ["settings_section_fonts"] = "Fonts & Khmer",
        ["settings_section_help"] = "Help & Shortcuts",
        ["settings_section_about"] = "About",
        ["settings_shortcuts_header"] = "Keyboard Shortcuts",
        ["settings_shortcuts_desc"] = "View keyboard shortcuts for applying fonts, switching presets, and navigating Unifonts.",
        ["settings_shortcuts_button"] = "View shortcuts",
        ["settings_open_folder"] = "Open settings folder",

        // Toolbar & Actions
        ["btn_default"] = "Default",
        ["btn_change_all"] = "Change All",
        ["btn_agentos"] = "AgentOS",
        ["btn_apply"] = "Apply",
        ["btn_change"] = "Change",
        ["btn_reload"] = "Reload",
        ["btn_settings"] = "Settings",
        ["btn_shortcuts"] = "Keyboard Shortcuts",
        ["btn_close"] = "Close",
        ["btn_hide_hints"] = "Hide Shortcut Hints Bar",

        // Tooltips & Accessibility
        ["tooltip_settings"] = "Settings (Ctrl+,)",
        ["tooltip_shortcuts"] = "Keyboard Shortcuts (Ctrl+Shift+?)",
        ["tooltip_row_edit"] = "Change font for {0}",
        ["a11y_apply"] = "Apply system fonts",
        ["a11y_settings"] = "Open Settings",
        ["a11y_shortcuts"] = "Open Keyboard Shortcuts",
        ["a11y_close_modal"] = "Close dialog",
        ["a11y_hide_hints"] = "Hide shortcut hints bar",

        // Main List & Preview Inspector
        ["col_element"] = "System Element",
        ["col_font"] = "Assigned Font",
        ["elements_count"] = "{0} elements",
        ["unsaved_changes"] = "{0} pending change(s)",
        ["all_synced"] = "Matches Windows fonts",
        ["live_preview_label"] = "Live Preview",
        ["preview_en_label"] = "English Sample",
        ["preview_km_label"] = "Khmer Unicode Sample",
        ["preview_sample_en"] = "The quick brown fox jumps over the lazy dog 0123456789",
        ["preview_sample_km"] = "ពុម្ពអក្សរខ្មែរ សួស្តីកម្ពុជា — ក្ដីស្រឡាញ់ ឆ្នាំ២០២៦ ០១២៣៤៥៦៧៨៩",
        ["spec_family"] = "Family",
        ["spec_size"] = "Size",
        ["spec_style"] = "Style",
        ["glyph_ok_title"] = "Khmer Unicode Ready",
        ["glyph_ok_msg"] = "{0} supports core Khmer glyphs (ក, Coeng ្, ែ, ០).",
        ["glyph_warn_title"] = "Limited Khmer Glyphs",
        ["glyph_warn_msg"] = "{0} is missing direct Khmer glyphs and will rely on Windows font fallback.",
        ["inspector_tip"] = "Double-click any element or press Enter to pick a font. Press Ctrl+S to apply.",

        // Hints Bar
        ["hint_pick"] = "Pick",
        ["hint_apply"] = "Apply",
        ["hint_all"] = "All",
        ["hint_shortcuts"] = "Shortcuts",
        ["hint_hide"] = "Hide Bar",

        // Notifications
        ["info_title"] = "Info",
        ["info_select"] = "Please select an element from the list.",
        ["select_font_for"] = "Select font for {0}",
        ["select_font_all"] = "Select font for all elements",
        ["success"] = "Fonts Applied",
        ["success_msg"] = "System fonts updated successfully. Restart open apps or sign out and back in to see all changes.",
        ["error"] = "Apply Failed",
        ["error_msg"] = "Unable to apply system fonts. Please check your permissions and try again.",
        ["reloaded_title"] = "Reloaded",
        ["reloaded_msg"] = "Loaded active Windows system fonts.",

        // Font Picker Dialog
        ["search_fonts"] = "Search installed fonts...",
        ["filter_all"] = "All Fonts",
        ["filter_khmer"] = "Khmer & AgentOS",
        ["fonts_count"] = "{0} fonts",
        ["font_family"] = "Font family",
        ["font_size"] = "Size (pt)",
        ["font_weight"] = "Weight",
        ["font_italic"] = "Italic",
        ["preview"] = "Preview",
        ["dialog_ok"] = "Select",
        ["dialog_cancel"] = "Cancel",
        ["dialog_apply"] = "Apply",
        ["weight_light"] = "Light",
        ["weight_regular"] = "Regular",
        ["weight_semibold"] = "SemiBold",
        ["weight_bold"] = "Bold",

        // Settings Dialog
        ["settings_title"] = "Settings",
        ["settings_nav_appearance"] = "Appearance",
        ["settings_nav_fonts"] = "Fonts & Khmer",
        ["settings_nav_about"] = "About",
        ["settings_lang_footer"] = "Lang: English",
        ["settings_lang_header"] = "Display Language",
        ["settings_lang_desc"] = "Switch interface language between Khmer and English.",
        ["settings_theme_header"] = "App Theme",
        ["settings_theme_desc"] = "Automatically sync with Windows or choose Light / Dark mode.",
        ["theme_system"] = "System Default",
        ["theme_dark"] = "Dark",
        ["theme_light"] = "Light",
        ["settings_hints_header"] = "Shortcut Hints Bar",
        ["settings_hints_desc"] = "Show the rounded keyboard shortcut bar at the bottom (Ctrl+Shift+H).",
        ["settings_primary_font_header"] = "Primary Font",
        ["settings_primary_font_desc"] = "Default Latin and interface font across the app (default: Segoe UI).",
        ["settings_khmer_font_header"] = "Khmer Font",
        ["settings_khmer_font_desc"] = "Default Khmer Unicode font used across the app (default: AgentosUI).",
        ["settings_font_size_header"] = "App Font Size",
        ["settings_font_size_desc"] = "Base typography size for main UI and sidebar (default: 11).",
        ["settings_khmer_lh_header"] = "Line Height",
        ["settings_khmer_lh_desc"] = "Default 1.25× line height for balanced Latin and Khmer text spacing.",
        ["settings_reset_typography"] = "Reset to Default",
        ["settings_glyph_check_header"] = "Khmer Glyph Verification",
        ["settings_glyph_check_desc"] = "Checks core Khmer Unicode points (ក U+1780, Coeng ្ U+17D2, ែ U+17C2, ០ U+17E0).",
        ["settings_sample_header"] = "Live App Typography Preview",
        ["about_tagline"] = "Windows 11 System Font Manager & Khmer Unicode Pack",
        ["about_arch"] = "Built with .NET 10, WinUI 3 (Windows App SDK), Mica backdrop, and native Win32 font metrics for x64 & ARM64.",
        ["about_settings_path"] = "Settings stored in %LOCALAPPDATA%\\Unifonts\\settings.json",
        ["footer_copyright"] = "Copyright © by agentech",
        ["footer_creator"] = "Developed by agentos",
        ["english"] = "English",
        ["khmer"] = "ភាសាខ្មែរ (Khmer)",

        // Shortcuts Dialog
        ["shortcuts_title"] = "Keyboard Shortcuts",
        ["shortcuts_group_fonts"] = "System Fonts",
        ["shortcuts_group_app"] = "App & Navigation",
        ["sc_pick"] = "Pick font for selected element",
        ["sc_apply"] = "Apply changes to Windows",
        ["sc_reload"] = "Reload active Windows fonts",
        ["sc_change_all"] = "Change font for all elements",
        ["sc_default"] = "Reset all to Windows Default (Segoe UI)",
        ["sc_agentos"] = "Apply AgentOS (AgentosUI) preset",
        ["sc_hints"] = "Toggle rounded Shortcut Hints Bar",
        ["sc_settings"] = "Open Settings modal",
        ["sc_cheatsheet"] = "Open Keyboard Shortcuts modal",

        // System Element Names & Descriptions
        [Win32FontMetricsService.ElementIcon] = "Icons",
        [Win32FontMetricsService.ElementMessageBoxes] = "Message Boxes",
        [Win32FontMetricsService.ElementTooltips] = "Tooltips & Status",
        [Win32FontMetricsService.ElementMenus] = "Menus",
        [Win32FontMetricsService.ElementTitleBars] = "Title Bars",
        [Win32FontMetricsService.ElementPaletteTitles] = "Palette Titles",
        [$"desc_{Win32FontMetricsService.ElementIcon}"] = "Desktop icons and File Explorer item labels",
        [$"desc_{Win32FontMetricsService.ElementMessageBoxes}"] = "System dialogs, alerts, and confirmation prompts",
        [$"desc_{Win32FontMetricsService.ElementTooltips}"] = "Hover tooltips and classic status bars",
        [$"desc_{Win32FontMetricsService.ElementMenus}"] = "Context menus and application menu bars",
        [$"desc_{Win32FontMetricsService.ElementTitleBars}"] = "Window caption headers and active title bars",
        [$"desc_{Win32FontMetricsService.ElementPaletteTitles}"] = "Floating tool windows and palette captions",
    };

    private static readonly Dictionary<string, string> Km = new(StringComparer.Ordinal)
    {
        ["app_title"] = "Unifonts",
        ["window_title"] = "Unifonts",
        ["subtitle"] = "ប្ដូរពុម្ពអក្សរប្រព័ន្ធ Windows 11 សម្រាប់របារចំណងជើង ម៉ឺនុយ រូបតំណាង និងប្រអប់សារ។",
        ["version"] = "5.4",
        ["version_full"] = "5.4.0",

        // Navigation
        ["nav_system_fonts"] = "ពុម្ពអក្សរប្រព័ន្ធ",
        ["nav_font_explorer"] = "រុករកពុម្ពអក្សរ",
        ["nav_shortcuts"] = "ផ្លូវកាត់ក្ដារចុច",
        ["nav_settings"] = "ការកំណត់",

        // Font Explorer
        ["explorer_title"] = "រុករកពុម្ពអក្សរ",
        ["explorer_subtitle"] = "ស្វែងរកពុម្ពអក្សរដែលបានដំឡើង ផ្ទៀងផ្ទាត់តួអក្សរខ្មែរ Unicode និងកំណត់ទៅធាតុ Windows។",
        ["explorer_filter_khmer"] = "តែពុម្ពអក្សរខ្មែរ & AgentOS",
        ["explorer_custom_sample_header"] = "អត្ថបទសាកល្បងផ្ទាល់ខ្លួន",
        ["explorer_custom_sample_placeholder"] = "វាយអក្សរខ្មែរ ឬអង់គ្លេសដើម្បីសាកល្បង...",
        ["explorer_apply_all"] = "កំណត់ទៅធាតុទាំងអស់",
        ["explorer_assign_element"] = "កំណត់ទៅធាតុជាក់លាក់",
        ["explorer_assigned_title"] = "បានកំណត់ពុម្ពអក្សរ",
        ["explorer_assigned_all_msg"] = "បានកំណត់ {0} ទៅធាតុប្រព័ន្ធទាំងអស់។ សូមចុច អនុវត្ត ដើម្បីកែប្រែ Windows។",
        ["explorer_assigned_one_msg"] = "បានកំណត់ {0} ទៅ {1}។ សូមចុច អនុវត្ត ដើម្បីកែប្រែ Windows។",
        ["explorer_apply_now"] = "អនុវត្តទៅ Windows",
        ["explorer_loading_fonts"] = "កំពុងផ្ទុកបញ្ជីពុម្ពអក្សរ...",
        ["explorer_empty_state"] = "រកមិនឃើញពុម្ពអក្សរដែលត្រូវនឹងការស្វែងរករបស់អ្នកទេ។",

        // Settings Page
        ["settings_subtitle"] = "គ្រប់គ្រងភាសា រូបរាង កម្ពស់បន្ទាត់អក្សរខ្មែរ និងព័ត៌មានអំពីកម្មវិធី។",
        ["settings_section_appearance"] = "រូបរាង",
        ["settings_section_fonts"] = "ពុម្ពអក្សរ & ខ្មែរ",
        ["settings_section_help"] = "ជំនួយ និងផ្លូវកាត់",
        ["settings_section_about"] = "អំពីកម្មវិធី",
        ["settings_shortcuts_header"] = "ផ្លូវកាត់ក្ដារចុច",
        ["settings_shortcuts_desc"] = "មើលបញ្ជីផ្លូវកាត់ក្ដារចុចសម្រាប់អនុវត្តពុម្ពអក្សរ ប្ដូរកំណត់ជាមុន និងប្រើប្រាស់កម្មវិធី។",
        ["settings_shortcuts_button"] = "មើលផ្លូវកាត់",
        ["settings_open_folder"] = "បើកថតការកំណត់",

        // Toolbar & Actions
        ["btn_default"] = "លំនាំដើម",
        ["btn_change_all"] = "ប្ដូរទាំងអស់",
        ["btn_agentos"] = "AgentOS",
        ["btn_apply"] = "អនុវត្ត",
        ["btn_change"] = "ផ្លាស់ប្តូរ",
        ["btn_reload"] = "ផ្ទុកឡើងវិញ",
        ["btn_settings"] = "ការកំណត់",
        ["btn_shortcuts"] = "ផ្លូវកាត់ក្ដារចុច",
        ["btn_close"] = "បិទ",
        ["btn_hide_hints"] = "លាក់របារផ្លូវកាត់",

        // Tooltips & Accessibility
        ["tooltip_settings"] = "ការកំណត់ (Ctrl+,)",
        ["tooltip_shortcuts"] = "ផ្លូវកាត់ក្ដារចុច (Ctrl+Shift+?)",
        ["tooltip_row_edit"] = "ផ្លាស់ប្តូរពុម្ពអក្សរសម្រាប់ {0}",
        ["a11y_apply"] = "អនុវត្តពុម្ពអក្សរប្រព័ន្ធ",
        ["a11y_settings"] = "បើកការកំណត់",
        ["a11y_shortcuts"] = "បើកផ្លូវកាត់ក្ដារចុច",
        ["a11y_close_modal"] = "បិទប្រអប់",
        ["a11y_hide_hints"] = "លាក់របារផ្លូវកាត់ក្ដារចុច",

        // Main List & Preview Inspector
        ["col_element"] = "ធាតុប្រព័ន្ធ",
        ["col_font"] = "ពុម្ពអក្សរដែលបានកំណត់",
        ["elements_count"] = "{0} ធាតុ",
        ["unsaved_changes"] = "មិនទាន់អនុវត្ត {0}",
        ["all_synced"] = "ត្រូវគ្នានឹង Windows",
        ["live_preview_label"] = "មើលជាមុនផ្ទាល់",
        ["preview_en_label"] = "គំរូភាសាអង់គ្លេស",
        ["preview_km_label"] = "គំរូអក្សរខ្មែរ Unicode",
        ["preview_sample_en"] = "The quick brown fox jumps over the lazy dog 0123456789",
        ["preview_sample_km"] = "ពុម្ពអក្សរខ្មែរ សួស្តីកម្ពុជា — ក្ដីស្រឡាញ់ ឆ្នាំ២០២៦ ០១២៣៤៥៦៧៨៩",
        ["spec_family"] = "គ្រួសារ",
        ["spec_size"] = "ទំហំ",
        ["spec_style"] = "រចនាប័ទ្ម",
        ["glyph_ok_title"] = "គាំទ្រអក្សរខ្មែរ Unicode ពេញលេញ",
        ["glyph_ok_msg"] = "{0} មានតួអក្សរខ្មែរសំខាន់ៗគ្រប់គ្រាន់ (ក, ជើង ្, ែ, ០)។",
        ["glyph_warn_title"] = "មិនមានតួអក្សរខ្មែរផ្ទាល់ទេ",
        ["glyph_warn_msg"] = "{0} មិនមានតួអក្សរខ្មែរផ្ទាល់ឡើយ ហើយនឹងប្រើពុម្ពអក្សរជំនួសរបស់ Windows។",
        ["inspector_tip"] = "ចុចពីរដងលើធាតុ ឬចុច Enter ដើម្បីជ្រើសរើសពុម្ពអក្សរ។ ចុច Ctrl+S ដើម្បីអនុវត្ត។",

        // Hints Bar
        ["hint_pick"] = "ជ្រើស",
        ["hint_apply"] = "អនុវត្ត",
        ["hint_all"] = "ទាំងអស់",
        ["hint_shortcuts"] = "ផ្លូវកាត់",
        ["hint_hide"] = "លាក់របារ",

        // Notifications
        ["info_title"] = "ព័ត៌មាន",
        ["info_select"] = "សូមជ្រើសរើសធាតុពីបញ្ជី។",
        ["select_font_for"] = "ជ្រើសរើសពុម្ពអក្សរសម្រាប់ {0}",
        ["select_font_all"] = "ជ្រើសរើសពុម្ពអក្សរសម្រាប់ធាតុទាំងអស់",
        ["success"] = "បានអនុវត្តពុម្ពអក្សរ",
        ["success_msg"] = "ពុម្ពអក្សរត្រូវបានអនុវត្តដោយជោគជ័យ។ សូមចាប់ផ្ដើមកម្មវិធីឡើងវិញ ឬចាកចេញហើយចូលម្ដងទៀតដើម្បីមើលការផ្លាស់ប្តូរ។",
        ["error"] = "បរាជ័យក្នុងការអនុវត្ត",
        ["error_msg"] = "មិនអាចអនុវត្តពុម្ពអក្សរប្រព័ន្ធបានទេ។ សូមពិនិត្យសិទ្ធិប្រើប្រាស់ហើយព្យាយាមម្តងទៀត។",
        ["reloaded_title"] = "បានផ្ទុកឡើងវិញ",
        ["reloaded_msg"] = "បានផ្ទុកពុម្ពអក្សរប្រព័ន្ធ Windows បច្ចុប្បន្នឡើងវិញ។",

        // Font Picker Dialog
        ["search_fonts"] = "ស្វែងរកពុម្ពអក្សរ...",
        ["filter_all"] = "ពុម្ពអក្សរទាំងអស់",
        ["filter_khmer"] = "ខ្មែរ & AgentOS",
        ["fonts_count"] = "{0} ពុម្ពអក្សរ",
        ["font_family"] = "គ្រួសារពុម្ពអក្សរ",
        ["font_size"] = "ទំហំ (pt)",
        ["font_weight"] = "កម្រាស់",
        ["font_italic"] = "ទ្រេត",
        ["preview"] = "មើលជាមុន",
        ["dialog_ok"] = "ជ្រើសរើស",
        ["dialog_cancel"] = "បោះបង់",
        ["dialog_apply"] = "អនុវត្ត",
        ["weight_light"] = "ស្តើង (Light)",
        ["weight_regular"] = "ធម្មតា (Regular)",
        ["weight_semibold"] = "មធ្យម (SemiBold)",
        ["weight_bold"] = "ដិត (Bold)",

        // Settings Dialog
        ["settings_title"] = "ការកំណត់",
        ["settings_nav_appearance"] = "រូបរាង",
        ["settings_nav_fonts"] = "ពុម្ពអក្សរ & ខ្មែរ",
        ["settings_nav_about"] = "អំពីកម្មវិធី",
        ["settings_lang_footer"] = "ភាសា៖ ខ្មែរ",
        ["settings_lang_header"] = "ភាសាបង្ហាញ",
        ["settings_lang_desc"] = "ប្ដូរភាសាកម្មវិធីរវាងភាសាខ្មែរ និងភាសាអង់គ្លេស។",
        ["settings_theme_header"] = "រូបរាងកម្មវិធី (Theme)",
        ["settings_theme_desc"] = "ធ្វើសមកាលកម្មតាមប្រព័ន្ធ Windows ឬជ្រើសរបៀបភ្លឺ / ងងឹត។",
        ["theme_system"] = "លំនាំដើមប្រព័ន្ធ (System)",
        ["theme_dark"] = "ងងឹត (Dark)",
        ["theme_light"] = "ភ្លឺ (Light)",
        ["settings_hints_header"] = "របារផ្លូវកាត់ក្ដារចុច",
        ["settings_hints_desc"] = "បង្ហាញរបារផ្លូវកាត់ក្ដារចុចនៅផ្នែកខាងក្រោម (Ctrl+Shift+H)។",
        ["settings_primary_font_header"] = "ពុម្ពអក្សរចម្បង (Primary Font)",
        ["settings_primary_font_desc"] = "ពុម្ពអក្សរលំនាំដើមសម្រាប់អក្សរឡាតាំង និងផ្ទៃកម្មវិធី (លំនាំដើម៖ Segoe UI)។",
        ["settings_khmer_font_header"] = "ពុម្ពអក្សរខ្មែរ (Khmer Font)",
        ["settings_khmer_font_desc"] = "ពុម្ពអក្សរខ្មែរ Unicode លំនាំដើមសម្រាប់កម្មវិធីទាំងមូល (លំនាំដើម៖ AgentosUI)។",
        ["settings_font_size_header"] = "ទំហំពុម្ពអក្សរកម្មវិធី",
        ["settings_font_size_desc"] = "ទំហំពុម្ពអក្សរមូលដ្ឋានសម្រាប់ផ្ទៃកម្មវិធី និងរបារចំហៀង (លំនាំដើម៖ 11)។",
        ["settings_khmer_lh_header"] = "កម្ពស់បន្ទាត់ (Line Height)",
        ["settings_khmer_lh_desc"] = "កម្ពស់បន្ទាត់លំនាំដើម 1.25× សម្រាប់តុល្យភាពអក្សរខ្មែរ និងឡាតាំង។",
        ["settings_reset_typography"] = "ស្ដារលំនាំដើម",
        ["settings_glyph_check_header"] = "ផ្ទៀងផ្ទាត់តួអក្សរខ្មែរ Unicode",
        ["settings_glyph_check_desc"] = "ពិនិត្យតួអក្សរស្នូលខ្មែរ (ក U+1780, ជើង ្ U+17D2, ែ U+17C2, ០ U+17E0)។",
        ["settings_sample_header"] = "មើលគំរូពុម្ពអក្សរកម្មវិធីផ្ទាល់",
        ["about_tagline"] = "កម្មវិធីគ្រប់គ្រងពុម្ពអក្សរប្រព័ន្ធ Windows 11 និងកញ្ចប់អក្សរខ្មែរ Unicode",
        ["about_arch"] = "បង្កើតដោយ .NET 10, WinUI 3 (Windows App SDK), Mica backdrop និង Win32 font metrics សម្រាប់ x64 & ARM64។",
        ["about_settings_path"] = "ការកំណត់ត្រូវបានរក្សាទុកក្នុង %LOCALAPPDATA%\\Unifonts\\settings.json",
        ["footer_copyright"] = "រក្សាសិទ្ធិ © ដោយ agentech",
        ["footer_creator"] = "អភិវឌ្ឍដោយ agentos",
        ["english"] = "English",
        ["khmer"] = "ភាសាខ្មែរ (Khmer)",

        // Shortcuts Dialog
        ["shortcuts_title"] = "ផ្លូវកាត់ក្ដារចុច",
        ["shortcuts_group_fonts"] = "ពុម្ពអក្សរប្រព័ន្ធ",
        ["shortcuts_group_app"] = "កម្មវិធី និងការកំណត់",
        ["sc_pick"] = "ជ្រើសរើសពុម្ពអក្សរសម្រាប់ធាតុដែលបានជ្រើស",
        ["sc_apply"] = "អនុវត្តការផ្លាស់ប្តូរទៅ Windows",
        ["sc_reload"] = "ផ្ទុកពុម្ពអក្សរ Windows បច្ចុប្បន្នឡើងវិញ",
        ["sc_change_all"] = "ផ្លាស់ប្តូរពុម្ពអក្សរសម្រាប់ធាតុទាំងអស់",
        ["sc_default"] = "ស្ដារលំនាំដើម Windows (Segoe UI)",
        ["sc_agentos"] = "អនុវត្តពុម្ពអក្សរ AgentOS (AgentosUI)",
        ["sc_hints"] = "បង្ហាញ ឬលាក់របារផ្លូវកាត់ខាងក្រោម",
        ["sc_settings"] = "បើកផ្ទាំងការកំណត់",
        ["sc_cheatsheet"] = "បើកបញ្ជីផ្លូវកាត់ក្ដារចុច",

        // System Element Names & Descriptions
        [Win32FontMetricsService.ElementIcon] = "រូបតំណាង (Icons)",
        [Win32FontMetricsService.ElementMessageBoxes] = "ប្រអប់សារ (Message Boxes)",
        [Win32FontMetricsService.ElementTooltips] = "ព័ត៌មានជំនួយ (Tooltips)",
        [Win32FontMetricsService.ElementMenus] = "ម៉ឺនុយ (Menus)",
        [Win32FontMetricsService.ElementTitleBars] = "របារចំណងជើង (Title Bars)",
        [Win32FontMetricsService.ElementPaletteTitles] = "ចំណងជើងបន្ទះ (Palette Titles)",
        [$"desc_{Win32FontMetricsService.ElementIcon}"] = "ស្លាករូបតំណាងលើផ្ទៃតុ និង File Explorer",
        [$"desc_{Win32FontMetricsService.ElementMessageBoxes}"] = "ប្រអប់សារប្រព័ន្ធ និងការជូនដំណឹងបញ្ជាក់",
        [$"desc_{Win32FontMetricsService.ElementTooltips}"] = "សារជំនួយពេលដាក់កណ្តុរ និងរបារស្ថានភាព",
        [$"desc_{Win32FontMetricsService.ElementMenus}"] = "ម៉ឺនុយចុចស្តាំ និងរបារម៉ឺនុយកម្មវិធី",
        [$"desc_{Win32FontMetricsService.ElementTitleBars}"] = "ចំណងជើងផ្នែកខាងលើនៃបង្អួចកម្មវិធី",
        [$"desc_{Win32FontMetricsService.ElementPaletteTitles}"] = "ចំណងជើងនៃបង្អួចឧបករណ៍តូចៗ",
    };

    public AppLanguage CurrentLanguage { get; set; } = AppLanguage.Khmer;

    public string Get(string key) => Get(key, CurrentLanguage);

    public static string Get(string key, AppLanguage language)
    {
        var table = language == AppLanguage.Khmer ? Km : En;
        return table.TryGetValue(key, out string? value) ? value : key;
    }

    public string Format(string key, params object[] args) =>
        string.Format(Get(key), args);

    public static string Format(string key, AppLanguage language, params object[] args) =>
        string.Format(Get(key, language), args);

    public void Toggle()
    {
        CurrentLanguage = CurrentLanguage == AppLanguage.Khmer
            ? AppLanguage.English
            : AppLanguage.Khmer;
    }
}
