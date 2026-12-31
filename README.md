# Unifonts (v5.6)

A modern **Windows 11 Fluent Design** desktop utility built with **C#**, **.NET 10**, and **WinUI 3 (Windows App SDK)** to customize Windows system fonts, bundled with the **Khmer Unicode** font collection, Khmer keyboard layout installer, and the **Unifonts Khmer Proofing & Dictionary Add-in for Microsoft Word**.

---

## Features

- **Native Windows 11 UI (WinUI 3 + Mica)**: Built with standard WinUI 3 Fluent Design controls — `TitleBar` integrated with a responsive `NavigationView` shell (wide, compact, and minimal phone-width modes), `MicaBackdrop`, native `CommandBar` with automatic overflow, `InfoBadge` pending change indicator, and stock `ContentDialog`s.
- **Full System Font Customization**: Reads and applies Windows system fonts via `SystemParametersInfoW` (`NONCLIENTMETRICSW` and `LOGFONTW`) for all 6 Windows UI elements:
  - **Font Icon**
  - **Font Message boxes**
  - **Font Tooltips**
  - **Font Menus**
  - **Font Title Bars**
  - **Font Palette Titles**
- **Live Bilingual Inspector & Khmer Glyph Verification**: Inspect the selected element with live **English** and **Khmer (`ភាសាខ្មែរ`)** previews, configurable Khmer line height (`1.45×` default so stacked Coeng subscripts never clip), and real-time Khmer Unicode glyph checks (`ក` U+1780, Coeng `្` U+17D2, `ែ` U+17C2, `០` U+17E0).
- **Font Explorer**: Browse all installed Windows fonts with a virtualized list, instant live search, Khmer & AgentOS filter, custom preview text input, real-time Khmer Unicode glyph check, and one-click assignment to all or individual system elements.
- **Native Settings Page (`Ctrl+,`)**:
  - **Appearance**: Live **Khmer (default) / English** display language switcher and **System Default / Light / Dark** app theme sync (live-updating with Windows `UISettings.ColorValuesChanged` and high-contrast support).
  - **Fonts & Khmer**: Expandable Khmer preview line-height control (`1.2× – 2.0×`) with live Khmer sample preview.
  - **Help & About**: Keyboard Shortcuts dialog (`Ctrl+Shift+?`), settings folder launcher, version & architecture details, and Agentech / AgentOS credits.
  - Settings automatically persist in `%LOCALAPPDATA%\Unifonts\settings.json`.
- **One-Click Presets**:
  - **AgentOS**: Switch all elements to `AgentosUI`.
  - **Default**: Restore Windows 11 default (`Segoe UI`, 9 pt).
  - **Change All**: Apply a single custom font to all 6 elements at once.
- **Native x64 & ARM64 Support**: Built, published, and packaged natively for both `win-x64` and `win-arm64` (plus a universal installer that auto-detects the PC's architecture).

---

## Included Khmer Unicode Pack

The installer bundles:
- **Unifonts** (self-contained WinUI 3 app, no separate runtime required)
- **Khmer Proofing & Dictionary Add-in for Microsoft Word** (`KhmerWordAddIn` — native `.NET 10` COM add-in with live above-cursor `Agentos UI` suggestion badges, full 44k RAC Khmer dictionary, spell & grammar review pane, ZWSP word-wrap fixer, Coeng/Unicode repair, Limon → Unicode converter, Numbers → Khmer Words, and official Cambodian lunar date & letterhead inserter)
- **Khmer Unicode & AgentOS TrueType fonts** (`fonts/`) — AgentosUI, AgKhmer series, Khmer OS series, and system fallback fonts
- **Khmer Keyboard Layout** (`khmermac/`) + typing guide (`How_to_type_Khmer_Unicode.ver1.1km.pdf`)

### Included Fonts Preview

![Khmer Fonts Preview](FontKhmer.png)

### Khmer Keyboard Layout

![Khmer Keyboard Layout](khmermackey.png)

---

## Downloads (GitHub Releases)

Every push to `main` or `v*` tag automatically builds and attaches the following release assets via GitHub Actions:

| Package | Target | Description |
| --- | --- | --- |
| `Unifonts-5.6-win-universal.exe` | x64 & ARM64 | All-in-one installer (auto-detects architecture, includes Word Add-in) |
| `Unifonts-5.6-win-x64.exe` | x64 | Windows x64 installer (includes Word Add-in) |
| `Unifonts-5.6-win-arm64.exe` | ARM64 | Windows ARM64 installer (includes Word Add-in) |
| `Unifonts-5.6.0-Portable-win-x64.zip` | x64 | Portable self-contained app |
| `Unifonts-5.6.0-Portable-win-arm64.zip` | ARM64 | Portable self-contained app |

---

## Requirements

- Windows 10 (build 19041+) or Windows 11 (`x64` or `ARM64`)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (for building from source)
- [Inno Setup 6](https://jrsoftware.org/isinfo.php) (optional, for building installers locally)

---

## Build & Run

### Debug Build & Run (x64)

```powershell
dotnet build Window11FontChanger\Window11FontChanger.csproj -p:Platform=x64 -r win-x64
.\Window11FontChanger\bin\x64\Debug\net10.0-windows10.0.26100.0\win-x64\Unifonts.exe
```

### Debug Build (ARM64)

```powershell
dotnet build Window11FontChanger\Window11FontChanger.csproj -p:Platform=ARM64 -r win-arm64
```

### Publish Self-Contained Release (x64 & ARM64)

```powershell
dotnet publish Window11FontChanger\Window11FontChanger.csproj -c Release -p:Platform=x64 -r win-x64 -p:SelfContained=true -p:WindowsAppSDKSelfContained=true -p:PublishDir="$PWD\publish\win-x64\"
dotnet publish Window11FontChanger\Window11FontChanger.csproj -c Release -p:Platform=ARM64 -r win-arm64 -p:SelfContained=true -p:WindowsAppSDKSelfContained=true -p:PublishDir="$PWD\publish\win-arm64\"
```

---

## Building the Installer (Inno Setup 6)

After publishing `publish\win-x64` and `publish\win-arm64`, compile [install_script.iss](install_script.iss) with `ISCC.exe`:

```powershell
# Universal Installer (bundles both x64 and ARM64)
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyArch=universal /DMyAppVersion=5.6 /DMyPublishDirX64=publish\win-x64 /DMyPublishDirArm64=publish\win-arm64 /DMyWordAddInDirX64=publish\word-addin-x64 /DMyWordAddInDirArm64=publish\word-addin-arm64 install_script.iss

# x64-only Installer
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyArch=x64 /DMyAppVersion=5.6 /DMyPublishDir=publish\win-x64 /DMyWordAddInDir=publish\word-addin-x64 install_script.iss

# ARM64-only Installer
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyArch=arm64 /DMyAppVersion=5.6 /DMyPublishDir=publish\win-arm64 /DMyWordAddInDir=publish\word-addin-arm64 install_script.iss
```

Compiled installers are written to `dist/`.

---

## Project Structure

```text
├── Window11FontChanger/       # WinUI 3 C# desktop application (.NET 10)
│   ├── Assets/                # Fluent AppIcon.ico and AppLogo.png
│   ├── Dialogs/               # FontPickerDialog, ShortcutsDialog
│   ├── Models/                # FontSpec, FontElementItem, FontFamilyItem
│   ├── Pages/                 # SystemFontsPage, FontExplorerPage, SettingsPage
│   ├── Properties/            # win-x64 and win-arm64 publish profiles
│   └── Services/              # FontSessionService, Win32FontMetricsService, LocalizationService, AppSettingsService
├── KhmerProofing.Core/        # Pure C# Khmer NLP, 44k RAC dictionary, SymSpell, Lunar Calendar
├── KhmerWordAddIn/            # Native .NET 10 COM Add-in for Microsoft Word (Agentos UI)
├── Tests/                     # Automated xUnit test suite for KhmerProofing.Core
├── fonts/                     # Khmer Unicode & AgentOS TrueType font pack
├── khmermac/                  # Khmer keyboard layout installer
├── .github/workflows/         # Automated x64, ARM64 & Universal CI/CD pipeline
└── install_script.iss         # Inno Setup 6 installer script (v5.6)
```

---

## Credits

Copyright © by **agentech** — Developed by **agentos**
