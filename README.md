# Unifonts (v5.3)

A modern **Windows 11 Fluent Design** desktop utility built with **C#**, **.NET 10**, and **WinUI 3 (Windows App SDK)** to customize Windows system fonts, bundled with the **Khmer Unicode** font collection and Khmer keyboard layout installer.

---

## Features

- **Native Windows 11 UI (WinUI 3 + Mica)**: Clean Fluent Design interface with Mica backdrop, custom title bar, redesigned Fluent app icon, and responsive layout.
- **Full System Font Customization**: Reads and applies Windows system fonts via `SystemParametersInfoW` (`NONCLIENTMETRICSW` and `LOGFONTW`) for all 6 Windows UI elements:
  - **Font Icon**
  - **Font Message boxes**
  - **Font Tooltips**
  - **Font Menus**
  - **Font Title Bars**
  - **Font Palette Titles**
- **Live Font Picker**: Search installed fonts, adjust size (`6–36 pt`), weight (`Light`, `Regular`, `SemiBold`, `Bold`), and `Italic`, with live **English** and **Khmer (`ភាសាខ្មែរ`)** preview text.
- **One-Click Presets**:
  - **Default**: Restore Windows 11 default (`Segoe UI`, 9 pt).
  - **AgentOS**: Switch all elements to `AgentosUI`.
  - **Change All**: Apply a single custom font to all 6 elements at once.
- **Light & Dark Mode + Bilingual UI**: Equal-sized header buttons for instant **Light / Dark** theme switching and **English (`EN`) / Khmer (`ខ្មែរ`)** language switching.
- **Native x64 & ARM64 Support**: Built, published, and packaged natively for both `win-x64` and `win-arm64` (plus a universal installer that auto-detects the PC's architecture).

---

## Included Khmer Unicode Pack

The installer bundles:
- **Unifonts** (self-contained WinUI 3 app, no separate runtime required)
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
| `Unifonts-5.3-win-universal.exe` | x64 & ARM64 | All-in-one installer (auto-detects architecture) |
| `Unifonts-5.3-win-x64.exe` | x64 | Windows x64 installer |
| `Unifonts-5.3-win-arm64.exe` | ARM64 | Windows ARM64 installer |
| `Unifonts-5.3.0-Portable-win-x64.zip` | x64 | Portable self-contained app |
| `Unifonts-5.3.0-Portable-win-arm64.zip` | ARM64 | Portable self-contained app |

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
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyArch=universal /DMyAppVersion=5.3 /DMyPublishDirX64=publish\win-x64 /DMyPublishDirArm64=publish\win-arm64 install_script.iss

# x64-only Installer
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyArch=x64 /DMyAppVersion=5.3 /DMyPublishDir=publish\win-x64 install_script.iss

# ARM64-only Installer
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyArch=arm64 /DMyAppVersion=5.3 /DMyPublishDir=publish\win-arm64 install_script.iss
```

Compiled installers are written to `dist/`.

---

## Project Structure

```text
├── Window11FontChanger/       # WinUI 3 C# desktop application (.NET 10)
│   ├── Assets/                # Fluent AppIcon.ico and AppLogo.png
│   ├── Dialogs/               # FontPickerDialog (live EN/KM preview)
│   ├── Models/                # FontSpec and FontElementItem
│   ├── Properties/            # win-x64 and win-arm64 publish profiles
│   └── Services/              # Win32FontMetricsService & LocalizationService
├── fonts/                     # Khmer Unicode & AgentOS TrueType font pack
├── khmermac/                  # Khmer keyboard layout installer
├── .github/workflows/         # Automated x64, ARM64 & Universal CI/CD pipeline
└── install_script.iss         # Inno Setup 6 installer script (v5.3)
```

---

## Credits

Developed by **agentos** · Copyright @ by **agentech**
# Unifonts
# unifonts
# unifonts
