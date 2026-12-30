<#
.SYNOPSIS
    Builds Unifonts (x64 / ARM64), Portable ZIPs, and Inno Setup Installers.

.EXAMPLE
    .\build.ps1
    Builds x64, ARM64, Portable ZIPs, and all installers (x64, ARM64, Universal).

.EXAMPLE
    .\build.ps1 -Arch x64 -SkipInstaller
    Publishes x64 and creates the x64 portable ZIP without running Inno Setup.

.EXAMPLE
    .\build.ps1 -Clean
    Cleans publish/ and dist/ before running a full build.
#>
[CmdletBinding()]
param(
    [ValidateSet("all", "x64", "arm64", "universal")]
    [string]$Arch = "all",

    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release",

    [string]$Version = "",

    [switch]$SkipZip,
    [switch]$SkipInstaller,
    [switch]$Clean
)

$ErrorActionPreference = "Stop"

$RootDir = $PSScriptRoot
$CsprojPath = Join-Path $RootDir "Window11FontChanger\Window11FontChanger.csproj"
$IssPath = Join-Path $RootDir "install_script.iss"
$PublishRoot = Join-Path $RootDir "publish"
$DistDir = Join-Path $RootDir "dist"

function Write-Step {
    param([string]$Message)
    Write-Host "`n==> $Message" -ForegroundColor Cyan
}

function Invoke-Checked {
    param(
        [string]$FilePath,
        [string[]]$Arguments
    )
    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Command failed with exit code ${LASTEXITCODE}: $FilePath $($Arguments -join ' ')"
    }
}

# 1. Verify dotnet SDK
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK (dotnet) was not found in PATH. Install .NET 10 SDK first."
}

# 2. Resolve version from .csproj if not passed
if (-not $Version) {
    [xml]$proj = Get-Content $CsprojPath
    $Version = ($proj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1)
    if ($Version) { $Version = $Version.Trim() }
    if (-not $Version) { $Version = "5.4.0" }
}
$NumericVersion = ($Version -split '-')[0]

Write-Host "Unifonts Build Script" -ForegroundColor Green
Write-Host "  Version       : $Version (installer: $NumericVersion)"
Write-Host "  Configuration : $Configuration"
Write-Host "  Target Arch   : $Arch"

# 3. Optional clean
if ($Clean) {
    Write-Step "Cleaning publish/ and dist/"
    if (Test-Path $PublishRoot) { Remove-Item -Recurse -Force $PublishRoot }
    if (Test-Path $DistDir) { Remove-Item -Recurse -Force $DistDir }
}

New-Item -ItemType Directory -Force -Path $DistDir | Out-Null

# Determine which runtimes to publish
$buildX64 = $Arch -in @("all", "x64", "universal")
$buildArm64 = $Arch -in @("all", "arm64", "universal")

$publishX64Dir = Join-Path $PublishRoot "win-x64"
$publishArm64Dir = Join-Path $PublishRoot "win-arm64"

# 4. Publish self-contained binaries
if ($buildX64) {
    Write-Step "Publishing Unifonts (x64, $Configuration)"
    Invoke-Checked -FilePath "dotnet" -Arguments @(
        "publish", $CsprojPath,
        "-c", $Configuration,
        "-p:Platform=x64",
        "-r", "win-x64",
        "-p:SelfContained=true",
        "-p:WindowsAppSDKSelfContained=true",
        "-p:Version=$Version",
        "-p:PublishDir=$publishX64Dir\"
    )
    if (-not (Test-Path (Join-Path $publishX64Dir "Unifonts.exe"))) {
        throw "Missing x64 published executable in $publishX64Dir"
    }
}

if ($buildArm64) {
    Write-Step "Publishing Unifonts (ARM64, $Configuration)"
    Invoke-Checked -FilePath "dotnet" -Arguments @(
        "publish", $CsprojPath,
        "-c", $Configuration,
        "-p:Platform=ARM64",
        "-r", "win-arm64",
        "-p:SelfContained=true",
        "-p:WindowsAppSDKSelfContained=true",
        "-p:Version=$Version",
        "-p:PublishDir=$publishArm64Dir\"
    )
    if (-not (Test-Path (Join-Path $publishArm64Dir "Unifonts.exe"))) {
        throw "Missing ARM64 published executable in $publishArm64Dir"
    }
}

# 5. Create Portable ZIP packages
if (-not $SkipZip) {
    Write-Step "Creating Portable ZIP packages"
    if ($buildX64) {
        $zipX64 = Join-Path $DistDir "Unifonts-$Version-Portable-win-x64.zip"
        Compress-Archive -Path (Join-Path $publishX64Dir "*") -DestinationPath $zipX64 -Force
        Write-Host "  Created: $zipX64"
    }
    if ($buildArm64) {
        $zipArm64 = Join-Path $DistDir "Unifonts-$Version-Portable-win-arm64.zip"
        Compress-Archive -Path (Join-Path $publishArm64Dir "*") -DestinationPath $zipArm64 -Force
        Write-Host "  Created: $zipArm64"
    }
}

# 6. Build Inno Setup 6 installers
if (-not $SkipInstaller) {
    $iscc = @(
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "C:\Program Files\Inno Setup 6\ISCC.exe",
        (Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue)
    ) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1

    if (-not $iscc) {
        Write-Warning "Inno Setup 6 (ISCC.exe) not found. Skipping installer compilation. Install Inno Setup 6 or run with -SkipInstaller."
    }
    else {
        Write-Step "Building Inno Setup 6 installer(s) using $iscc"
        Push-Location $RootDir
        try {
            if ($Arch -in @("all", "x64")) {
                Write-Host "  Compiling x64 installer..."
                Invoke-Checked -FilePath $iscc -Arguments @(
                    "/DMyAppVersion=$NumericVersion",
                    "/DMyArch=x64",
                    "/DMyPublishDir=publish\win-x64",
                    $IssPath
                )
            }
            if ($Arch -in @("all", "arm64")) {
                Write-Host "  Compiling ARM64 installer..."
                Invoke-Checked -FilePath $iscc -Arguments @(
                    "/DMyAppVersion=$NumericVersion",
                    "/DMyArch=arm64",
                    "/DMyPublishDir=publish\win-arm64",
                    $IssPath
                )
            }
            if ($Arch -in @("all", "universal")) {
                Write-Host "  Compiling Universal installer..."
                Invoke-Checked -FilePath $iscc -Arguments @(
                    "/DMyAppVersion=$NumericVersion",
                    "/DMyArch=universal",
                    "/DMyPublishDirX64=publish\win-x64",
                    "/DMyPublishDirArm64=publish\win-arm64",
                    $IssPath
                )
            }
        }
        finally {
            Pop-Location
        }
    }
}

# 7. Summary
Write-Step "Build complete! Output files in dist/:"
Get-ChildItem -Path $DistDir | Select-Object Name, @{Name="SizeMB";Expression={[math]::Round($_.Length / 1MB, 2)}}, LastWriteTime | Format-Table -AutoSize
