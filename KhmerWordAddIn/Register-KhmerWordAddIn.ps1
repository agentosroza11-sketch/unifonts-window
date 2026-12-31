<#
.SYNOPSIS
    Registers or unregisters the Unifonts Khmer Word COM Add-in (KhmerWordAddIn.comhost.dll)
    for Microsoft Word under HKCU (no Administrator privileges required) or HKLM (-AllUsers).

.EXAMPLE
    .\Register-KhmerWordAddIn.ps1
    Registers the built x64 KhmerWordAddIn for the current user in Microsoft Word.

.EXAMPLE
    .\Register-KhmerWordAddIn.ps1 -Unregister
    Cleanly removes the COM and Word Add-in registry entries.
#>
[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",

    [ValidateSet("x64", "x86", "ARM64")]
    [string]$Platform = "x64",

    [string]$ComHostPath = "",

    [switch]$AllUsers,
    [switch]$Unregister
)

$ErrorActionPreference = "Stop"

$AddInGuid = "{69F87C44-8E22-4B79-9D7A-1035E6A1A200}"
$ReviewPaneGuid = "{69F87C44-8E22-4B79-9D7A-1035E6A1A201}"
$DictPaneGuid = "{69F87C44-8E22-4B79-9D7A-1035E6A1A202}"

$AddInProgId = "Unifonts.KhmerWordAddIn"
$ReviewProgId = "Unifonts.KhmerWordAddIn.ReviewPane"
$DictProgId = "Unifonts.KhmerWordAddIn.DictionaryPane"

$RootHive = if ($AllUsers) { "HKLM:" } else { "HKCU:" }
$ClassesBase = "$RootHive\Software\Classes"
$WordAddinKey = "$RootHive\Software\Microsoft\Office\Word\Addins\$AddInProgId"

if ($Unregister) {
    Write-Host "Unregistering Unifonts Khmer Word Add-in from $RootHive..." -ForegroundColor Yellow
    foreach ($key in @(
        $WordAddinKey,
        "$ClassesBase\CLSID\$AddInGuid",
        "$ClassesBase\CLSID\$ReviewPaneGuid",
        "$ClassesBase\CLSID\$DictPaneGuid",
        "$ClassesBase\$AddInProgId",
        "$ClassesBase\$ReviewProgId",
        "$ClassesBase\$DictProgId"
    )) {
        if (Test-Path $key) {
            Remove-Item -Path $key -Recurse -Force
        }
    }
    Write-Host "Unregistered cleanly." -ForegroundColor Green
    return
}

if (-not $ComHostPath) {
    $ComHostPath = Join-Path $PSScriptRoot "bin\$Platform\$Configuration\net10.0-windows\KhmerWordAddIn.comhost.dll"
    if (-not (Test-Path $ComHostPath)) {
        $ComHostPath = Join-Path $PSScriptRoot "bin\$Platform\Debug\net10.0-windows\KhmerWordAddIn.comhost.dll"
    }
}

$ComHostPath = (Resolve-Path $ComHostPath).Path
if (-not (Test-Path $ComHostPath)) {
    throw "Could not find KhmerWordAddIn.comhost.dll at: $ComHostPath. Build KhmerWordAddIn first."
}

function Register-ComClass {
    param([string]$Guid, [string]$ProgId, [string]$DllPath)

    $clsidKey = "$ClassesBase\CLSID\$Guid"
    $inprocKey = "$clsidKey\InprocServer32"
    $progIdKey = "$clsidKey\ProgID"
    $progKey = "$ClassesBase\$ProgId"
    $progClsidKey = "$progKey\CLSID"

    New-Item -Path $inprocKey -Force | Out-Null
    Set-ItemProperty -Path $clsidKey -Name "(default)" -Value $ProgId
    Set-ItemProperty -Path $inprocKey -Name "(default)" -Value $DllPath
    Set-ItemProperty -Path $inprocKey -Name "ThreadingModel" -Value "Both"

    New-Item -Path $progIdKey -Force | Out-Null
    Set-ItemProperty -Path $progIdKey -Name "(default)" -Value $ProgId

    New-Item -Path $progClsidKey -Force | Out-Null
    Set-ItemProperty -Path $progKey -Name "(default)" -Value $ProgId
    Set-ItemProperty -Path $progClsidKey -Name "(default)" -Value $Guid
}

Write-Host "Registering Unifonts Khmer Word Add-in ($ComHostPath) under $RootHive..." -ForegroundColor Cyan

Register-ComClass -Guid $AddInGuid -ProgId $AddInProgId -DllPath $ComHostPath
Register-ComClass -Guid $ReviewPaneGuid -ProgId $ReviewProgId -DllPath $ComHostPath
Register-ComClass -Guid $DictPaneGuid -ProgId $DictProgId -DllPath $ComHostPath

New-Item -Path $WordAddinKey -Force | Out-Null
Set-ItemProperty -Path $WordAddinKey -Name "FriendlyName" -Value "Unifonts Khmer Proofing & Toolkit"
Set-ItemProperty -Path $WordAddinKey -Name "Description" -Value "Khmer spell checker, live suggestion badges, ZWSP word-wrap fixer, Unicode/Coeng repair, Limon converter, and lunar calendar for Microsoft Word."
Set-ItemProperty -Path $WordAddinKey -Name "LoadBehavior" -Value 3 -Type DWord

Write-Host "Registered successfully! Restart Microsoft Word to see the 'Unifont' Ribbon tab." -ForegroundColor Green
