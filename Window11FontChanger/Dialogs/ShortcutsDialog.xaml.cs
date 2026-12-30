using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Window11FontChanger.Services;

namespace Window11FontChanger.Dialogs;

public sealed record ShortcutItem(string Keys, string Description);

public sealed partial class ShortcutsDialog : ContentDialog
{
    public ShortcutsDialog(
        LocalizationService loc,
        FontFamily uiFontFamily,
        double uiFontDipSize,
        XamlRoot xamlRoot,
        ElementTheme theme)
    {
        InitializeComponent();

        XamlRoot = xamlRoot;
        RequestedTheme = theme;

        Title = loc.Get("shortcuts_title");
        CloseButtonText = loc.Get("btn_close");
        FontFamily = uiFontFamily;
        FontSize = uiFontDipSize;

        GroupFontsHeader.Text = loc.Get("shortcuts_group_fonts");
        GroupAppHeader.Text = loc.Get("shortcuts_group_app");

        FontsShortcutsList.ItemsSource = new List<ShortcutItem>
        {
            new("Enter", loc.Get("sc_pick")),
            new("Ctrl + S", loc.Get("sc_apply")),
            new("Ctrl + R", loc.Get("sc_reload")),
            new("Ctrl + Shift + A", loc.Get("sc_change_all")),
            new("Ctrl + Shift + D", loc.Get("sc_default")),
            new("Ctrl + Shift + O", loc.Get("sc_agentos")),
        };

        AppShortcutsList.ItemsSource = new List<ShortcutItem>
        {
            new("Ctrl + ,", loc.Get("sc_settings")),
            new("Ctrl + Shift + ?", loc.Get("sc_cheatsheet")),
        };
    }
}
