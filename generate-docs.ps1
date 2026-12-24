<#
.SYNOPSIS
    Regenerates the screenshots of the wiki by driving a real DevToys instance.

.DESCRIPTION
    Builds the extension, restarts DevToys with it and with the remote debugging port, takes the screenshots
    (tools/ColorSubjector.DocsGenerator), then closes DevToys.
    Any running DevToys is closed first. The DevToys settings, the installed copy of the extension, set aside meanwhile,
    and the clipboard (text, files or image) are restored at the end.

.EXAMPLE
    .\generate-docs.ps1

.EXAMPLE
    .\generate-docs.ps1 -Language fr-FR -Theme Light -ImagesPath C:\Temp\captures
#>
[CmdletBinding()]
param(
    # Path of DevToys.exe. Default: the variable used to debug the extension, then the PATH.
    [string] $DevToysPath = $env:DevToysGuiDebugEntryPoint,

    # Folder receiving the PNG files. Default: images/ in the wiki repository cloned next to this one.
    [string] $ImagesPath,

    # Language of the interface (en-US or fr-FR).
    [ValidateSet('en-US', 'fr-FR')]
    [string] $Language = 'en-US',

    [ValidateSet('Dark', 'Light')]
    [string] $Theme = 'Dark',

    [int] $Port = 9222
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms

$project = Join-Path $PSScriptRoot 'tools\ColorSubjector.DocsGenerator\ColorSubjector.DocsGenerator.csproj'
$generator = Join-Path $PSScriptRoot 'tools\ColorSubjector.DocsGenerator\bin\Release\net8.0\ColorSubjector.DocsGenerator.dll'
$extensionFolder = Join-Path $PSScriptRoot 'src\ColorSubjector.DevToys\bin\Release\net8.0'
$settingsFile = Join-Path $env:LOCALAPPDATA 'DevToys-preview\settings.ini'
$settingsBackup = "$settingsFile.docs-backup"

# DevToys would load an installed copy next to the build, and the duplicate breaks its smart detection.
$installedExtension = Join-Path $env:LOCALAPPDATA 'DevToys-preview\Plugins\ColorSubjector.DevToys'
$installedBackup = Join-Path $env:LOCALAPPDATA 'DevToys-preview\ColorSubjector.DevToys.docs-backup'

# Copied before DevToys starts: its smart detection suggests the tool and fills in the color.
$sampleColor = '#3b82f6'

function Stop-DevToys {
    foreach ($process in @(Get-Process -Name DevToys -ErrorAction SilentlyContinue)) {
        [void] $process.CloseMainWindow()
        if (-not $process.WaitForExit(8000)) {
            $process.Kill()
            $process.WaitForExit()
        }
    }

    # A remaining browser process would be reused by the next instance, without the debugging port.
    $deadline = (Get-Date).AddSeconds(10)
    while ((Get-Date) -lt $deadline -and
           (Get-CimInstance Win32_Process -Filter "Name = 'msedgewebview2.exe' AND CommandLine LIKE '%DevToys.WebView2%'")) {
        Start-Sleep -Milliseconds 300
    }
}

function Test-DebugPort {
    try {
        [void] (Invoke-RestMethod "http://127.0.0.1:$Port/json/version" -TimeoutSec 1)
        return $true
    }
    catch { return $false }
}

# Replaces the user preferences by the defaults of the tool, in the requested language and theme, maximizes the window
# and hides the recently used tools of the sidebar.
function Set-DocumentationSettings {
    if (Test-Path $settingsBackup) {
        Write-Warning 'The previous run was interrupted: using the settings it had saved.'
    }
    elseif (Test-Path $settingsFile) {
        Copy-Item $settingsFile $settingsBackup
    }

    $lines = @()
    if (Test-Path $settingsBackup) {
        $lines = @([IO.File]::ReadAllLines($settingsBackup) |
            Where-Object { $_ -notmatch '^(ColorSubjector\.|DevToys\.Core\.(Language|Theme|MainWindowMaximized|RecentTool\d+)=)' })
    }
    $lines += "DevToys.Core.Language=$Language", "DevToys.Core.Theme=$Theme", 'DevToys.Core.MainWindowMaximized=True'
    [void] (New-Item -ItemType Directory -Force (Split-Path $settingsFile))
    [IO.File]::WriteAllLines($settingsFile, [string[]] $lines)
}

# Sets the installed copy aside; one left there by an interrupted run is already in place.
function Hide-InstalledExtension {
    if (Test-Path $installedExtension) {
        if (Test-Path $installedBackup) { throw "Both $installedExtension and $installedBackup exist: remove the outdated one." }
        Move-Item $installedExtension $installedBackup
    }
}

if (-not $DevToysPath) {
    $DevToysPath = (Get-Command DevToys.exe -ErrorAction SilentlyContinue).Source
}
if (-not $DevToysPath -or -not (Test-Path $DevToysPath)) {
    throw 'DevToys.exe was not found: use -DevToysPath, or set the DevToysGuiDebugEntryPoint variable.'
}

# Not a parameter default: Windows PowerShell leaves $PSScriptRoot empty there when run with -File.
if (-not $ImagesPath) { $ImagesPath = Join-Path $PSScriptRoot '..\ColorSubjector.wiki\images' }
$ImagesPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ImagesPath)

Write-Host 'Building the extension and the generator...'
& dotnet build $project -c Release -v quiet --nologo
if ($LASTEXITCODE -ne 0) { throw 'The build failed.' }

# Kept in memory only: the clipboard may hold sensitive data.
$clipboard = [Windows.Forms.Clipboard]
$savedFiles = if ($clipboard::ContainsFileDropList()) { , $clipboard::GetFileDropList() }
$savedImage = if ($clipboard::ContainsImage()) { $clipboard::GetImage() }
$savedText = if ($clipboard::ContainsText()) { $clipboard::GetText() }
$savedVariables = @{
    WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS
    EXTRAPLUGIN                           = $env:EXTRAPLUGIN
}

try {
    Write-Host 'Restarting DevToys...'
    Stop-DevToys
    if (Test-DebugPort) { throw "The port $Port is used by another program: use -Port." }
    Set-DocumentationSettings
    Hide-InstalledExtension
    Set-Clipboard -Value $sampleColor

    $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = "--remote-debugging-port=$Port"
    $env:EXTRAPLUGIN = $extensionFolder
    [void] (Start-Process $DevToysPath -PassThru)

    $deadline = (Get-Date).AddSeconds(30)
    while (-not (Test-DebugPort)) {
        if ((Get-Date) -gt $deadline) { throw "DevToys did not open the port $Port within 30 seconds." }
        Start-Sleep -Milliseconds 300
    }

    & dotnet $generator $Port $ImagesPath $Language $Theme $sampleColor
    if ($LASTEXITCODE -ne 0) { throw "The documentation generator failed (exit code $LASTEXITCODE)." }
    Write-Host "Screenshots written to $ImagesPath" -ForegroundColor Green
}
finally {
    Stop-DevToys
    if (Test-Path $settingsBackup) { Move-Item $settingsBackup $settingsFile -Force }
    if ((Test-Path $installedBackup) -and -not (Test-Path $installedExtension)) {
        Move-Item $installedBackup $installedExtension
    }

    $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = $savedVariables.WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS
    $env:EXTRAPLUGIN = $savedVariables.EXTRAPLUGIN

    if ($savedFiles) { $clipboard::SetFileDropList($savedFiles) }
    elseif ($savedImage) { $clipboard::SetImage($savedImage) }
    elseif ($savedText) { $clipboard::SetText($savedText) }
    else { $clipboard::Clear() }
}
