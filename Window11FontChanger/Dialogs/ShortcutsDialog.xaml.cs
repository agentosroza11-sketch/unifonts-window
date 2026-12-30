using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Window11FontChanger.Services;

namespace Window11FontChanger.Dialogs;

public sealed record ShortcutItem(string Keys, string Description);

public sealed partial class ShortcutsDialog : ContentDialog
{
    public ShortcutsDialog(
        LocalizationService loc,
        XamlRoot xamlRoot,
        ElementTheme theme)
    {
        InitializeComponent();

        XamlRoot = xamlRoot;
        RequestedTheme = theme;

        DialogTitleText.Text = loc.Get("shortcuts_title");
        CloseButtonText = loc.Get("btn_close");
        AutomationProperties.SetName(ModalCloseButton, loc.Get("a11y_close_modal"));

        GroupFontsHeader.Text = loc.Get("shortcuts_group_fonts");
        GroupAppHeader.Text = loc.Get("shortcuts_group_app");

        FontFamily = loc.CurrentLanguage == AppLanguage.Khmer
            ? new FontFamily("AgentosUI, Leelawadee UI, Segoe UI Variable, Segoe UI")
            : new FontFamily("Segoe UI Variable, Segoe UI");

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
            new("Ctrl + Shift + H", loc.Get("sc_hints")),
            new("Ctrl + ,", loc.Get("sc_settings")),
            new("Ctrl + Shift + ?", loc.Get("sc_cheatsheet")),
        };
    }

    private void OnModalCloseClick(object sender, RoutedEventArgs e)
    {
        Hide();
    }
}
