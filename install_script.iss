#ifndef MyAppVersion
  #define MyAppVersion "5.6"
#endif

; Supported values for MyArch: "x64", "arm64", or "universal" (bundles both x64 and ARM64)
#ifndef MyArch
  #define MyArch "universal"
#endif

#ifndef MyPublishDirX64
  #define MyPublishDirX64 "publish\win-x64"
#endif

#ifndef MyPublishDirArm64
  #define MyPublishDirArm64 "publish\win-arm64"
#endif

#ifndef MyPublishDir
  #if MyArch == "arm64"
    #define MyPublishDir MyPublishDirArm64
  #else
    #define MyPublishDir MyPublishDirX64
  #endif
#endif

#ifndef MyWordAddInDirX64
  #define MyWordAddInDirX64 "publish\word-addin-x64"
#endif

#ifndef MyWordAddInDirArm64
  #define MyWordAddInDirArm64 "publish\word-addin-arm64"
#endif

#ifndef MyWordAddInDir
  #if MyArch == "arm64"
    #define MyWordAddInDir MyWordAddInDirArm64
  #else
    #define MyWordAddInDir MyWordAddInDirX64
  #endif
#endif

#define FontSha1(str FileName) GetSHA1OfFile(AddBackslash(SourcePath) + "fonts\" + FileName)

[Setup]
; Unique AppId
AppId={{60D54F89-5ED4-4A3E-8C2B-7E9F1A3C8B2D}}
AppName=Unifonts
AppVersion={#MyAppVersion}
AppVerName=Unifonts {#MyAppVersion}
DefaultDirName={autopf}\Unifonts {#MyAppVersion}
DefaultGroupName=Unifonts {#MyAppVersion}
OutputDir=dist
OutputBaseFilename=Unifonts-{#MyAppVersion}-win-{#MyArch}
DisableProgramGroupPage=yes
LanguageDetectionMethod=locale
AppPublisher=agentech (developed by agentos)
WizardStyle=modern
AppContact=https://www.facebook.com/agentosroza
AppSupportPhone=010961629
CloseApplications=force
RestartApplications=no
VersionInfoVersion={#MyAppVersion}
VersionInfoCompany=agentech
VersionInfoDescription=Unifonts - Developed by agentos
VersionInfoCopyright=Copyright © by agentech — Developed by agentos
VersionInfoProductName=Unifonts
VersionInfoProductVersion={#MyAppVersion}
AppCopyright=Copyright © by agentech — Developed by agentos
SetupIconFile=Window11FontChanger\Assets\AppIcon.ico
UninstallDisplayIcon={app}\Unifonts\Unifonts.exe
Compression=lzma2/max
SolidCompression=yes
#if MyArch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#elif MyArch == "x64"
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#else
ArchitecturesAllowed=x64compatible arm64
ArchitecturesInstallIn64BitMode=x64compatible arm64
#endif

[Tasks]
Name: "wordaddin"; Description: "Install Unifont Khmer Proofing && Dictionary Add-in for Microsoft Word (44k RAC Dictionary, Live Suggestions, Lunar Calendar)"; GroupDescription: "Microsoft Word Integration:"
Name: "khmerpro"; Description: "Install KhmerPro Keyboard Layout (Khmer Mac / Unicode Keyboard)"; GroupDescription: "Keyboard Layout:"

[Files]
; WinUI 3 Unifonts application (self-contained)
#if MyArch == "universal"
Source: "{#MyPublishDirX64}\*"; DestDir: "{app}\Unifonts"; Flags: ignoreversion recursesubdirs createallsubdirs restartreplace uninsrestartdelete; Check: not IsARM64
Source: "{#MyPublishDirArm64}\*"; DestDir: "{app}\Unifonts"; Flags: ignoreversion recursesubdirs createallsubdirs restartreplace uninsrestartdelete; Check: IsARM64
#else
Source: "{#MyPublishDir}\*"; DestDir: "{app}\Unifonts"; Flags: ignoreversion recursesubdirs createallsubdirs restartreplace uninsrestartdelete
#endif

; Khmer Proofing & Dictionary Add-in for Microsoft Word (self-contained .NET 10 COM Host + 44k RAC Dictionary)
#if MyArch == "universal"
Source: "{#MyWordAddInDirX64}\*"; DestDir: "{app}\WordAddIn"; Flags: ignoreversion recursesubdirs createallsubdirs restartreplace uninsrestartdelete; Tasks: wordaddin; Check: not IsARM64
Source: "{#MyWordAddInDirArm64}\*"; DestDir: "{app}\WordAddIn"; Flags: ignoreversion recursesubdirs createallsubdirs restartreplace uninsrestartdelete; Tasks: wordaddin; Check: IsARM64
#else
Source: "{#MyWordAddInDir}\*"; DestDir: "{app}\WordAddIn"; Flags: ignoreversion recursesubdirs createallsubdirs restartreplace uninsrestartdelete; Tasks: wordaddin
#endif
Source: "KhmerWordAddIn\Register-KhmerWordAddIn.ps1"; DestDir: "{app}\WordAddIn"; Flags: ignoreversion restartreplace uninsrestartdelete; Tasks: wordaddin

; Guides and reference images
Source: "How_to_type_Khmer_Unicode.ver1.1km.pdf"; DestDir: "{app}"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "khmermackey.png"; DestDir: "{app}"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "FontKhmer.png"; DestDir: "{app}"; Flags: ignoreversion restartreplace uninsrestartdelete

; Keyboard layout files
Source: "khmermac\Khmerpro_amd64.msi"; DestDir: "{app}\khmermac"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "khmermac\Khmerpro_i386.msi"; DestDir: "{app}\khmermac"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "khmermac\Khmerpro_ia64.msi"; DestDir: "{app}\khmermac"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "khmermac\setup.exe"; DestDir: "{app}\khmermac"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "khmermac\amd64\Khmerpro.dll"; DestDir: "{app}\khmermac\amd64"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "khmermac\i386\Khmerpro.dll"; DestDir: "{app}\khmermac\i386"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "khmermac\ia64\Khmerpro.dll"; DestDir: "{app}\khmermac\ia64"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "khmermac\wow64\Khmerpro.dll"; DestDir: "{app}\khmermac\wow64"; Flags: ignoreversion restartreplace uninsrestartdelete

; AgentosUI fonts
Source: "fonts\AgentosUI.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Agentos UI"; MinVersion: 0,6.2
Source: "fonts\AgentosUI-Bold.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Agentos UI Bold"; MinVersion: 0,6.2
Source: "fonts\AgentosUI-Extralight.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Agentos UI Extralight"; MinVersion: 0,6.2
Source: "fonts\AgentosUI-Light.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Agentos UI Light"; MinVersion: 0,6.2
Source: "fonts\AgentosUINumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Agentos UI NumKh"; MinVersion: 0,6.2
Source: "fonts\AgentosUI-Semibold.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Agentos UI Semibold"; MinVersion: 0,6.2

; AgKhmerChrongUI fonts
Source: "fonts\AgKhmerChrongUI.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Chrong UI"; MinVersion: 0,6.2
Source: "fonts\AgKhmerChrongUI-Bold.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Chrong UI Bold"; MinVersion: 0,6.2
Source: "fonts\AgKhmerChrongUI-Light.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Chrong UI Light"; MinVersion: 0,6.2
Source: "fonts\AgKhmerChrongUINumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Chrong UI NumKh"; MinVersion: 0,6.2

; AgKhmerDangrekUI fonts
Source: "fonts\AgKhmerDangrekUI.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Dangrek UI"; MinVersion: 0,6.2
Source: "fonts\AgKhmerDangrekUI-Bold.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Dangrek UI Bold"; MinVersion: 0,6.2
Source: "fonts\AgKhmerDangrekUI-Light.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Dangrek UI Light"; MinVersion: 0,6.2
Source: "fonts\AgKhmerDangrekUINumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Dangrek UI NumKh"; MinVersion: 0,6.2

; AgKhmerFreehand fonts
Source: "fonts\AgKhmerFreehand.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Freehand"; MinVersion: 0,6.2
Source: "fonts\AgKhmerFreehand-Bold.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Freehand Bold"; MinVersion: 0,6.2
Source: "fonts\AgKhmerFreehand-Light.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Freehand Light"; MinVersion: 0,6.2
Source: "fonts\AgKhmerFreehandNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Freehand NumKh"; MinVersion: 0,6.2

; AgKhmerKhlaUI fonts
Source: "fonts\AgKhmerKhlaUI.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Khla UI"; MinVersion: 0,6.2
Source: "fonts\AgKhmerKhlaUI-Bold.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Khla UI Bold"; MinVersion: 0,6.2
Source: "fonts\AgKhmerKhlaUI-Light.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Khla UI Light"; MinVersion: 0,6.2
Source: "fonts\AgKhmerKhlaUINumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer Khla UI NumKh"; MinVersion: 0,6.2

; AgKhmerMN fonts
Source: "fonts\AgKhmerMN.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer MN"; MinVersion: 0,6.2
Source: "fonts\AgKhmerMN-Bold.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer MN Bold"; MinVersion: 0,6.2
Source: "fonts\AgKhmerMN-Light.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer MN Light"; MinVersion: 0,6.2
Source: "fonts\AgKhmerMNNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer MN NumKh"; MinVersion: 0,6.2

; AgKhmerUI fonts
Source: "fonts\AgKhmerUI.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer UI"; MinVersion: 0,6.2
Source: "fonts\AgKhmerUI-Bold.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer UI Bold"; MinVersion: 0,6.2
Source: "fonts\AgKhmerUI-Light.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer UI Light"; MinVersion: 0,6.2
Source: "fonts\AgKhmerUINumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "AgKhmer UI NumKh"; MinVersion: 0,6.2

; Barcode font
Source: "fonts\code128.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Code 128"; MinVersion: 0,6.2

; KhmerOS base fonts
Source: "fonts\KhmerOS.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS"; MinVersion: 0,6.2
Source: "fonts\KhmerOSNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS NumKh"; MinVersion: 0,6.2
Source: "fonts\KhmerOSSystem.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS System"; MinVersion: 0,6.2
Source: "fonts\KhmerOSSystemNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS System NumKh"; MinVersion: 0,6.2
Source: "fonts\KhmerOSContent.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Content"; MinVersion: 0,6.2
Source: "fonts\KhmerOSContentNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Content NumKh"; MinVersion: 0,6.2

; KhmerOS Apsara
Source: "fonts\KhmerOSApsara.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Apsara"; MinVersion: 0,6.2
Source: "fonts\KhmerOSApsaraNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Apsara NumKh"; MinVersion: 0,6.2

; KhmerOS Battambang
Source: "fonts\KhmerOSBattambang.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Battambang"; MinVersion: 0,6.2
Source: "fonts\KhmerOSBattambangNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Battambang NumKh"; MinVersion: 0,6.2

; KhmerOS Bokor
Source: "fonts\KhmerOSBokor.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Bokor"; MinVersion: 0,6.2
Source: "fonts\KhmerOSBokorNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Bokor NumKh"; MinVersion: 0,6.2

; KhmerOS Classic
Source: "fonts\KhmerOSClassic.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Classic"; MinVersion: 0,6.2
Source: "fonts\KhmerOSClassicNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Classic NumKh"; MinVersion: 0,6.2

; KhmerOS Fasthand
Source: "fonts\KhmerOSFasthand.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Fasthand"; MinVersion: 0,6.2
Source: "fonts\KhmerOSFasthandNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Fasthand NumKh"; MinVersion: 0,6.2

; KhmerOS Freehand
Source: "fonts\KhmerOSFreehand.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Freehand"; MinVersion: 0,6.2
Source: "fonts\KhmerOSFreehandNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Freehand NumKh"; MinVersion: 0,6.2

; KhmerOS Kien Svay
Source: "fonts\KhmerOSKienSvay.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Kien Svay"; MinVersion: 0,6.2
Source: "fonts\KhmerOSKienSvayNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Kien Svay NumKh"; MinVersion: 0,6.2

; KhmerOS Metal Chrieng
Source: "fonts\KhmerOSMetalChrieng.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Metal Chrieng"; MinVersion: 0,6.2
Source: "fonts\KhmerOSMetalChriengNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Metal Chrieng NumKh"; MinVersion: 0,6.2

; KhmerOS Muol
Source: "fonts\KhmerOSMuol.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Muol"; MinVersion: 0,6.2
Source: "fonts\KhmerOSMuolNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Muol NumKh"; MinVersion: 0,6.2
Source: "fonts\KhmerOSMuolLight.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Muol Light"; MinVersion: 0,6.2
Source: "fonts\KhmerOSMuolLightNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Muol Light NumKh"; MinVersion: 0,6.2
Source: "fonts\KhmerOSMuolPali.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Muol Pali"; MinVersion: 0,6.2
Source: "fonts\KhmerOSMuolPaliNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Muol Pali NumKh"; MinVersion: 0,6.2

; KhmerOS Niroth
Source: "fonts\KhmerOSNiroth.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Niroth"; MinVersion: 0,6.2
Source: "fonts\KhmerOSNirothNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Niroth NumKh"; MinVersion: 0,6.2

; KhmerOS Siemreap
Source: "fonts\KhmerOSSiemreap.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Siemreap"; MinVersion: 0,6.2
Source: "fonts\KhmerOSSiemreapNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Siemreap NumKh"; MinVersion: 0,6.2

; KhmerOS Wat Phnom
Source: "fonts\KhmerOSWatPhnom.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Wat Phnom"; MinVersion: 0,6.2
Source: "fonts\KhmerOSWatPhnomNumKh.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsrestartdelete; FontInstall: "Khmer OS Wat Phnom NumKh"; MinVersion: 0,6.2

; System font override files (registered via [Registry] and backed up/restored via [Code] — do NOT use FontInstall here so uninstall never unregisters Windows system fonts)
Source: "fonts\KhmerUI_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('KhmerUI_0.ttf', '{#FontSha1("KhmerUI_0.ttf")}')
Source: "fonts\KhmerUIb_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('KhmerUIb_0.ttf', '{#FontSha1("KhmerUIb_0.ttf")}')
Source: "fonts\KhmerUIl_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('KhmerUIl_0.ttf', '{#FontSha1("KhmerUIl_0.ttf")}')
Source: "fonts\leelauib_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('leelauib_0.ttf', '{#FontSha1("leelauib_0.ttf")}')
Source: "fonts\LeelawUI_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('LeelawUI_0.ttf', '{#FontSha1("LeelawUI_0.ttf")}')
Source: "fonts\LeelUIsl_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('LeelUIsl_0.ttf', '{#FontSha1("LeelUIsl_0.ttf")}')
Source: "fonts\segoeui_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('segoeui_0.ttf', '{#FontSha1("segoeui_0.ttf")}')
Source: "fonts\segoeuib_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('segoeuib_0.ttf', '{#FontSha1("segoeuib_0.ttf")}')
Source: "fonts\segoeuil_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('segoeuil_0.ttf', '{#FontSha1("segoeuil_0.ttf")}')
Source: "fonts\segoeuisl_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('segoeuisl_0.ttf', '{#FontSha1("segoeuisl_0.ttf")}')
Source: "fonts\seguisb_0.ttf"; DestDir: "{commonfonts}"; Flags: overwritereadonly ignoreversion restartreplace uninsneveruninstall; Check: ShouldInstallSystemFont('seguisb_0.ttf', '{#FontSha1("seguisb_0.ttf")}')
Source: "fonts\Tacteing.ttf"; DestDir: "{commonfonts}"; Flags: onlyifdoesntexist restartreplace uninsneveruninstall; FontInstall: "Tacteing"
Source: "fonts\TahomaNumKh-Regular.ttf"; DestDir: "{commonfonts}"; Flags: onlyifdoesntexist restartreplace uninsneveruninstall; FontInstall: "Tahoma NumKh Regular"

[Registry]
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "DaunPenh (TrueType)"; ValueData: "KhmerUI_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\FontSubstitutes"; ValueType: string; ValueName: "DaunPenh"; ValueData: "Khmer UI"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\FontSubstitutes"; ValueType: string; ValueName: "Khmer UI"; ValueData: "Khmer UI"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\FontSubstitutes"; ValueType: string; ValueName: "Khmer UI Bold"; ValueData: "Khmer UI Bold"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Leelawadee UI (TrueType)"; ValueData: "LeelawUI_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Leelawadee UI Bold (TrueType)"; ValueData: "leelauib_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Leelawadee UI Light (TrueType)"; ValueData: "LeelUIsl_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Leelawadee UI Semilight (TrueType)"; ValueData: "LeelUIsl_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Khmer UI (TrueType)"; ValueData: "KhmerUI_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Khmer UI Bold (TrueType)"; ValueData: "KhmerUIb_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Khmer UI Light (TrueType)"; ValueData: "KhmerUIl_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Segoe UI (TrueType)"; ValueData: "segoeui_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Segoe UI Bold (TrueType)"; ValueData: "segoeuib_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Segoe UI Light (TrueType)"; ValueData: "segoeuil_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Segoe UI Semibold (TrueType)"; ValueData: "seguisb_0.ttf"
Root: "HKLM"; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\Fonts"; ValueType: string; ValueName: "Segoe UI Semilight (TrueType)"; ValueData: "segoeuisl_0.ttf"

; Unifont Khmer Proofing & Dictionary Word COM Add-in registration (HKLM + HKCU for reliable Click-to-Run Word loading, clean uninstall)
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}\InprocServer32"; ValueType: string; ValueData: "{app}\WordAddIn\KhmerWordAddIn.comhost.dll"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}\ProgID"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn"; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\Unifonts.KhmerWordAddIn"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\Unifonts.KhmerWordAddIn\CLSID"; ValueType: string; ValueData: "{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A201}"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn.ReviewPane"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A201}\InprocServer32"; ValueType: string; ValueData: "{app}\WordAddIn\KhmerWordAddIn.comhost.dll"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A201}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A201}\ProgID"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn.ReviewPane"; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\Unifonts.KhmerWordAddIn.ReviewPane"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn.ReviewPane"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\Unifonts.KhmerWordAddIn.ReviewPane\CLSID"; ValueType: string; ValueData: "{{69F87C44-8E22-4B79-9D7A-1035E6A1A201}"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A202}"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn.DictionaryPane"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A202}\InprocServer32"; ValueType: string; ValueData: "{app}\WordAddIn\KhmerWordAddIn.comhost.dll"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A202}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A202}\ProgID"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn.DictionaryPane"; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\Unifonts.KhmerWordAddIn.DictionaryPane"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn.DictionaryPane"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Classes\Unifonts.KhmerWordAddIn.DictionaryPane\CLSID"; ValueType: string; ValueData: "{{69F87C44-8E22-4B79-9D7A-1035E6A1A202}"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Microsoft\Office\Word\Addins\Unifonts.KhmerWordAddIn"; ValueType: string; ValueName: "FriendlyName"; ValueData: "Unifont Khmer Proofing & Dictionary"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Microsoft\Office\Word\Addins\Unifonts.KhmerWordAddIn"; ValueType: string; ValueName: "Description"; ValueData: "Khmer spell checker, live suggestion badges, 44k RAC dictionary, and lunar calendar for Microsoft Word."; Tasks: wordaddin
Root: "HKLM"; Subkey: "Software\Microsoft\Office\Word\Addins\Unifonts.KhmerWordAddIn"; ValueType: dword; ValueName: "LoadBehavior"; ValueData: "3"; Tasks: wordaddin

; Also register under HKCU so any prior user-level entry points to the installed WordAddIn and Word loads it immediately
Root: "HKCU"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKCU"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}\InprocServer32"; ValueType: string; ValueData: "{app}\WordAddIn\KhmerWordAddIn.comhost.dll"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKCU"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Tasks: wordaddin
Root: "HKCU"; Subkey: "Software\Classes\CLSID\{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}\ProgID"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn"; Tasks: wordaddin
Root: "HKCU"; Subkey: "Software\Classes\Unifonts.KhmerWordAddIn"; ValueType: string; ValueData: "Unifonts.KhmerWordAddIn"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKCU"; Subkey: "Software\Classes\Unifonts.KhmerWordAddIn\CLSID"; ValueType: string; ValueData: "{{69F87C44-8E22-4B79-9D7A-1035E6A1A200}"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKCU"; Subkey: "Software\Microsoft\Office\Word\Addins\Unifonts.KhmerWordAddIn"; ValueType: string; ValueName: "FriendlyName"; ValueData: "Unifont Khmer Proofing & Dictionary"; Flags: uninsdeletekey; Tasks: wordaddin
Root: "HKCU"; Subkey: "Software\Microsoft\Office\Word\Addins\Unifonts.KhmerWordAddIn"; ValueType: string; ValueName: "Description"; ValueData: "Khmer spell checker, live suggestion badges, 44k RAC dictionary, and lunar calendar for Microsoft Word."; Tasks: wordaddin
Root: "HKCU"; Subkey: "Software\Microsoft\Office\Word\Addins\Unifonts.KhmerWordAddIn"; ValueType: dword; ValueName: "LoadBehavior"; ValueData: "3"; Tasks: wordaddin

[Icons]
Name: "{group}\Unifonts"; Filename: "{app}\Unifonts\Unifonts.exe"; IconFilename: "{app}\Unifonts\Assets\AppIcon.ico"
Name: "{group}\How to type Khmer"; Filename: "{app}\How_to_type_Khmer_Unicode.ver1.1km.pdf"
Name: "{group}\Khmer Keyboard Layout"; Filename: "{app}\khmermackey.png"
Name: "{group}\Khmer Fonts Preview"; Filename: "{app}\FontKhmer.png"
Name: "{group}\Uninstall"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Unifonts"; Filename: "{app}\Unifonts\Unifonts.exe"; IconFilename: "{app}\Unifonts\Assets\AppIcon.ico"

[Run]
Filename: "{app}\khmermac\setup.exe"; StatusMsg: "Installing KhmerPro Keyboard Layout..."; Flags: waituntilterminated; Tasks: khmerpro; Check: not IsKhmerProInstalled
Filename: "{app}\Unifonts\Unifonts.exe"; Description: "Launch Unifonts"; Flags: postinstall nowait skipifsilent
Filename: "https://web.facebook.com/profile.php?id=61594875583287"; Description: "Open Application Website"; Flags: shellexec postinstall unchecked

[UninstallRun]
Filename: "https://web.facebook.com/profile.php?id=61594875583287"; Flags: shellexec; RunOnceId: "OpenWebsite"

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Code]
const
  FONTS_REG_KEY = 'SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts';
  SUBST_REG_KEY = 'SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes';
  UNINSTALL_REG_KEY = 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall';
  KHMERPRO_PRODUCT_CODE = '{88EA24D3-8329-4F2A-B97C-D00453B523EB}';
  WM_FONTCHANGE = $001D;

var
  UninstallPrepDone: Boolean;
  FontCacheStopped: Boolean;

function AddFontResourceW(lpFileName: string): Integer;
  external 'AddFontResourceW@gdi32.dll stdcall';

function ForceCloseProcess(const ExeName: string): Boolean;
var
  ResultCode: Integer;
begin
  Result :=
    Exec(
      ExpandConstant('{sys}\taskkill.exe'),
      '/F /IM ' + ExeName + ' /T',
      '',
      SW_HIDE,
      ewWaitUntilTerminated,
      ResultCode
    ) and (ResultCode = 0);
end;

procedure ForceCloseLockingApps(IncludeWord: Boolean);
var
  ClosedAny: Boolean;
begin
  ClosedAny := ForceCloseProcess('Unifonts.exe');
  if IncludeWord then
  begin
    if ForceCloseProcess('WINWORD.EXE') then
      ClosedAny := True;
  end;
  if ClosedAny then
    Sleep(400);
end;

procedure StopFontCacheService();
var
  ResultCode: Integer;
begin
  if Exec(
       ExpandConstant('{sys}\sc.exe'),
       'stop FontCache',
       '',
       SW_HIDE,
       ewWaitUntilTerminated,
       ResultCode
     ) and (ResultCode = 0) then
  begin
    FontCacheStopped := True;
    Sleep(400);
  end;
end;

procedure StartFontCacheService();
var
  ResultCode: Integer;
begin
  if not FontCacheStopped then
    Exit;

  FontCacheStopped := False;
  Exec(
    ExpandConstant('{sys}\sc.exe'),
    'start FontCache',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode
  );
end;

function ShouldInstallSystemFont(const FileName, ExpectedSha1: string): Boolean;
var
  DestPath: string;
begin
  Result := True;
  DestPath := AddBackslash(ExpandConstant('{commonfonts}')) + FileName;
  if FileExists(DestPath) then
  begin
    try
      // Skip overwriting an active locked system font when its content is already identical
      if CompareText(GetSHA1OfFile(DestPath), ExpectedSha1) = 0 then
        Result := False;
    except
      Result := True;
    end;
  end;
end;

function IsMsiProductInstalled(const ProductCode: string): Boolean;
var
  SubKey: string;
begin
  SubKey := UNINSTALL_REG_KEY + '\' + ProductCode;
  Result :=
    RegKeyExists(HKLM64, SubKey) or
    RegKeyExists(HKLM32, SubKey) or
    RegKeyExists(HKCU, SubKey);
end;

function IsKhmerProInstalled(): Boolean;
begin
  Result :=
    IsMsiProductInstalled(KHMERPRO_PRODUCT_CODE) and
    FileExists(ExpandConstant('{sys}\Khmerpro.dll'));
end;

procedure UninstallMsiByProductCode(const ProductCode: string);
var
  ResultCode: Integer;
begin
  if ProductCode = '' then
    Exit;

  Exec(
    ExpandConstant('{sys}\msiexec.exe'),
    '/x ' + ProductCode + ' /qn /norestart',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode
  );
end;

procedure UninstallMsiByFile(const MsiPath: string);
var
  ResultCode: Integer;
begin
  if not FileExists(MsiPath) then
    Exit;

  Exec(
    ExpandConstant('{sys}\msiexec.exe'),
    '/x "' + MsiPath + '" /qn /norestart',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode
  );
end;

procedure UninstallKhmerProFromRegRoot(RootKey: Integer);
var
  SubKeys: TArrayOfString;
  I: Integer;
  SubKeyPath, DisplayName: string;
begin
  if not RegGetSubkeyNames(RootKey, UNINSTALL_REG_KEY, SubKeys) then
    Exit;

  for I := 0 to GetArrayLength(SubKeys) - 1 do
  begin
    SubKeyPath := UNINSTALL_REG_KEY + '\' + SubKeys[I];
    if RegQueryStringValue(RootKey, SubKeyPath, 'DisplayName', DisplayName) then
    begin
      if Pos('khmerpro', LowerCase(DisplayName)) > 0 then
      begin
        if (Length(SubKeys[I]) > 2) and (SubKeys[I][1] = '{') and (SubKeys[I][Length(SubKeys[I])] = '}') then
          UninstallMsiByProductCode(SubKeys[I]);
      end;
    end;
  end;
end;

procedure UninstallKhmerProKeyboard();
begin
  // 1. Uninstall the known bundled KhmerPro Keyboard MSI ProductCode silently
  if IsMsiProductInstalled(KHMERPRO_PRODUCT_CODE) then
    UninstallMsiByProductCode(KHMERPRO_PRODUCT_CODE);

  // 2. Also remove any other installed KhmerPro Keyboard MSI entries found in Uninstall registry keys
  UninstallKhmerProFromRegRoot(HKLM64);
  UninstallKhmerProFromRegRoot(HKLM32);
  UninstallKhmerProFromRegRoot(HKCU);

  // 3. Fallback: if Khmerpro.dll is still present, attempt MSI uninstall using the local package before removal
  if FileExists(ExpandConstant('{sys}\Khmerpro.dll')) then
  begin
    if FileExists(ExpandConstant('{app}\khmermac\Khmerpro_amd64.msi')) then
      UninstallMsiByFile(ExpandConstant('{app}\khmermac\Khmerpro_amd64.msi'))
    else if FileExists(ExpandConstant('{app}\khmermac\Khmerpro_i386.msi')) then
      UninstallMsiByFile(ExpandConstant('{app}\khmermac\Khmerpro_i386.msi'));
  end;
end;

procedure PrepareAppsForUninstall();
begin
  if UninstallPrepDone then
    Exit;
  UninstallPrepDone := True;
  ForceCloseLockingApps(True);
  StopFontCacheService();
end;

function GetBackupDir(): string;
begin
  Result := ExpandConstant('{app}\SystemFontBackup');
end;

function GetBackupFontsDir(): string;
begin
  Result := GetBackupDir() + '\Fonts';
end;

function GetBackupIniFile(): string;
begin
  Result := GetBackupDir() + '\font_registry_backup.ini';
end;

procedure BackupFontFileIfExists(const FileName: string);
var
  SrcPath, DstPath: string;
begin
  if FileName = '' then
    Exit;

  SrcPath := AddBackslash(ExpandConstant('{commonfonts}')) + ExtractFileName(FileName);
  DstPath := AddBackslash(GetBackupFontsDir()) + ExtractFileName(FileName);

  if FileExists(SrcPath) and (not FileExists(DstPath)) then
    FileCopy(SrcPath, DstPath, True);
end;

procedure BackupRegFontValue(const RegSubKey, SectionName, ValueName: string);
var
  CurrentValue: string;
  IniFile: string;
begin
  IniFile := GetBackupIniFile();
  if RegQueryStringValue(HKEY_LOCAL_MACHINE, RegSubKey, ValueName, CurrentValue) then
  begin
    SetIniString(SectionName, ValueName + '|Exists', '1', IniFile);
    SetIniString(SectionName, ValueName + '|Value', CurrentValue, IniFile);
    if RegSubKey = FONTS_REG_KEY then
      BackupFontFileIfExists(CurrentValue);
  end
  else
  begin
    SetIniString(SectionName, ValueName + '|Exists', '0', IniFile);
    SetIniString(SectionName, ValueName + '|Value', '', IniFile);
  end;
end;

procedure BackupAllSystemFonts();
begin
  // Preserve the original Windows backup on reinstall/upgrade
  if FileExists(GetBackupIniFile()) then
    Exit;

  ForceDirectories(GetBackupFontsDir());

  // Back up all original Windows system font files and any existing _0 overrides
  BackupFontFileIfExists('KhmerUI.ttf');
  BackupFontFileIfExists('KhmerUIb.ttf');
  BackupFontFileIfExists('daunpenh.ttf');
  BackupFontFileIfExists('LeelawUI.ttf');
  BackupFontFileIfExists('LeelaUIb.ttf');
  BackupFontFileIfExists('LeelUIsl.ttf');
  BackupFontFileIfExists('segoeui.ttf');
  BackupFontFileIfExists('segoeuib.ttf');
  BackupFontFileIfExists('segoeuil.ttf');
  BackupFontFileIfExists('segoeuisl.ttf');
  BackupFontFileIfExists('seguisb.ttf');


  // Back up HKLM\...\Fonts entries
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'DaunPenh (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Leelawadee UI (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Leelawadee UI Bold (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Leelawadee UI Light (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Leelawadee UI Semilight (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Khmer UI (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Khmer UI Bold (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Khmer UI Light (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI Bold (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI Light (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI Semibold (TrueType)');
  BackupRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI Semilight (TrueType)');

  // Back up HKLM\...\FontSubstitutes entries
  BackupRegFontValue(SUBST_REG_KEY, 'FontSubstitutes', 'DaunPenh');
  BackupRegFontValue(SUBST_REG_KEY, 'FontSubstitutes', 'Khmer UI');
  BackupRegFontValue(SUBST_REG_KEY, 'FontSubstitutes', 'Khmer UI Bold');
end;

procedure RestoreBackedUpFontFiles();
var
  FindRec: TFindRec;
  BackupFontsDir, FontsDir, SrcPath, DstPath: string;
begin
  BackupFontsDir := GetBackupFontsDir();
  FontsDir := AddBackslash(ExpandConstant('{commonfonts}'));

  if not DirExists(BackupFontsDir) then
    Exit;

  if FindFirst(AddBackslash(BackupFontsDir) + '*.ttf', FindRec) then
  begin
    try
      repeat
        if (FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY) = 0 then
        begin
          SrcPath := AddBackslash(BackupFontsDir) + FindRec.Name;
          DstPath := FontsDir + FindRec.Name;
          if not FileExists(DstPath) then
            FileCopy(SrcPath, DstPath, True);
        end;
      until not FindNext(FindRec);
    finally
      FindClose(FindRec);
    end;
  end;
end;

procedure RestoreRegFontValue(const RegSubKey, SectionName, ValueName, StockFallback: string);
var
  IniFile, ExistedFlag, OrigValue, FontsDir, TargetFile: string;
begin
  IniFile := GetBackupIniFile();
  FontsDir := AddBackslash(ExpandConstant('{commonfonts}'));

  if FileExists(IniFile) then
  begin
    ExistedFlag := GetIniString(SectionName, ValueName + '|Exists', '', IniFile);
    OrigValue := GetIniString(SectionName, ValueName + '|Value', '', IniFile);

    if (ExistedFlag = '1') and (OrigValue <> '') then
    begin
      RegWriteStringValue(HKEY_LOCAL_MACHINE, RegSubKey, ValueName, OrigValue);
      if RegSubKey = FONTS_REG_KEY then
      begin
        TargetFile := FontsDir + ExtractFileName(OrigValue);
        if FileExists(TargetFile) then
          AddFontResourceW(TargetFile);
      end;
      Exit;
    end
    else if ExistedFlag = '0' then
    begin
      if StockFallback <> '' then
      begin
        TargetFile := FontsDir + StockFallback;
        if FileExists(TargetFile) then
        begin
          RegWriteStringValue(HKEY_LOCAL_MACHINE, RegSubKey, ValueName, StockFallback);
          if RegSubKey = FONTS_REG_KEY then
            AddFontResourceW(TargetFile);
          Exit;
        end;
      end;
      RegDeleteValue(HKEY_LOCAL_MACHINE, RegSubKey, ValueName);
      Exit;
    end;
  end;

  // Fallback if no backup INI exists (e.g., upgrading from an older version)
  if StockFallback <> '' then
  begin
    TargetFile := FontsDir + StockFallback;
    if FileExists(TargetFile) then
    begin
      RegWriteStringValue(HKEY_LOCAL_MACHINE, RegSubKey, ValueName, StockFallback);
      if RegSubKey = FONTS_REG_KEY then
        AddFontResourceW(TargetFile);
    end;
  end
  else
    RegDeleteValue(HKEY_LOCAL_MACHINE, RegSubKey, ValueName);
end;

procedure RestoreAllSystemFonts();
begin
  // 1. Restore any missing backed-up .ttf files to C:\Windows\Fonts
  RestoreBackedUpFontFiles();

  // 2. Restore HKLM\...\Fonts registry mappings to their backed-up values (or Windows stock defaults)
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'DaunPenh (TrueType)', 'daunpenh.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Leelawadee UI (TrueType)', 'LeelawUI.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Leelawadee UI Bold (TrueType)', 'LeelaUIb.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Leelawadee UI Light (TrueType)', '');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Leelawadee UI Semilight (TrueType)', 'LeelUIsl.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Khmer UI (TrueType)', 'KhmerUI.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Khmer UI Bold (TrueType)', 'KhmerUIb.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Khmer UI Light (TrueType)', '');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI (TrueType)', 'segoeui.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI Bold (TrueType)', 'segoeuib.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI Light (TrueType)', 'segoeuil.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI Semibold (TrueType)', 'seguisb.ttf');
  RestoreRegFontValue(FONTS_REG_KEY, 'Fonts', 'Segoe UI Semilight (TrueType)', 'segoeuisl.ttf');

  // 3. Restore HKLM\...\FontSubstitutes entries (or remove ones added by this installer)
  RestoreRegFontValue(SUBST_REG_KEY, 'FontSubstitutes', 'DaunPenh', '');
  RestoreRegFontValue(SUBST_REG_KEY, 'FontSubstitutes', 'Khmer UI', '');
  RestoreRegFontValue(SUBST_REG_KEY, 'FontSubstitutes', 'Khmer UI Bold', '');

  // 4. Notify Windows that the system font table changed
  SendBroadcastNotifyMessage(WM_FONTCHANGE, 0, 0);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = wpReady then
    ForceCloseLockingApps(WizardIsTaskSelected('wordaddin') or DirExists(ExpandConstant('{app}\WordAddIn')));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  ForceCloseLockingApps(WizardIsTaskSelected('wordaddin') or DirExists(ExpandConstant('{app}\WordAddIn')));
  StopFontCacheService();
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
    BackupAllSystemFonts()
  else if CurStep = ssPostInstall then
  begin
    StartFontCacheService();
    SendBroadcastNotifyMessage(WM_FONTCHANGE, 0, 0);
  end;
end;

procedure DeinitializeSetup();
begin
  StartFontCacheService();
end;

procedure InitializeUninstallProgressForm();
begin
  PrepareAppsForUninstall();
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    PrepareAppsForUninstall();
    UninstallKhmerProKeyboard();
    RestoreAllSystemFonts();
  end
  else if CurUninstallStep = usPostUninstall then
  begin
    StartFontCacheService();
    SendBroadcastNotifyMessage(WM_FONTCHANGE, 0, 0);
    if DirExists(GetBackupDir()) then
      DelTree(GetBackupDir(), True, True, True);
    RemoveDir(ExpandConstant('{app}'));
  end;
end;

procedure DeinitializeUninstall();
begin
  StartFontCacheService();
end;

function UninstallNeedRestart(): Boolean;
begin
  // Prompt user to reboot after uninstall finishes so restored Windows system fonts take full effect
  Result := True;
end;
