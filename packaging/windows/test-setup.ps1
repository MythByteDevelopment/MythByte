param([Parameter(Mandatory)][string]$Version)

$ErrorActionPreference = "Stop"
$publish = Resolve-Path (Join-Path $PSScriptRoot "../../publish")
$setup = Join-Path $publish "MythByte-Setup.exe"
$olderSetup = Join-Path $publish "MythByte-Setup-older.exe"
$olderVersion = "0.0.1"

$installed = Join-Path $env:LOCALAPPDATA "Programs/MythByte"
$launcher = Join-Path $installed "MythByte.Launcher.exe"
$game = Join-Path $env:LOCALAPPDATA "MythByte"
$client = Join-Path $game "client/MythByte.Client.exe"
$draft = Join-Path $game "map-editor/drafts/town.json"
$startMenu = Join-Path ([Environment]::GetFolderPath("Programs")) "MythByte.lnk"
$key = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\MythByte"

function Confirm-That([bool]$condition, [string]$message) {
    if (-not $condition) { throw "Failed: $message" }
    Write-Host "OK: $message"
}

function Install([string]$path) {
    $process = Start-Process $path -ArgumentList "/S" -Wait -PassThru
    return $process.ExitCode
}

if ((Test-Path $installed) -or (Test-Path $game)) { throw "MythByte is already installed for this user. Run this test on a clean account." }

& (Join-Path $PSScriptRoot "build-setup.ps1") -Version $olderVersion -Output "MythByte-Setup-older.exe" -SkipPublish

Confirm-That ((Install $olderSetup) -eq 0) "the older version installs"
Confirm-That (Test-Path $launcher) "the launcher is installed"
Confirm-That (Test-Path $startMenu) "the launcher is in the Start menu"
$target = (New-Object -ComObject WScript.Shell).CreateShortcut($startMenu).TargetPath
Confirm-That ((Resolve-Path $target).Path -eq (Resolve-Path $launcher).Path) "the Start menu opens the launcher"
Confirm-That ((Get-ItemProperty $key).DisplayVersion -eq $olderVersion) "Windows lists the older version"

New-Item -ItemType File -Force $client, $draft, (Join-Path $installed "old-file.dll") | Out-Null

$running = [IO.File]::Open($launcher, "Open", "Read", "Read")
Confirm-That ((Install $setup) -eq 2) "an update is refused while the launcher is open"
$running.Dispose()
Confirm-That (Test-Path $launcher) "the refused update leaves the launcher alone"

Confirm-That ((Install $setup) -eq 0) "the new version installs over the older one"
Confirm-That ((Get-ItemProperty $key).DisplayVersion -eq $Version) "Windows lists the new version"
Confirm-That (-not (Test-Path (Join-Path $installed "old-file.dll"))) "files of the older version are gone"
Confirm-That (Test-Path $client) "the installed game is kept"
Confirm-That ((Get-ChildItem $installed -File).Count -le 8) "the launcher folder has at most 8 files"

Start-Process (Join-Path $installed "Uninstall.exe") -ArgumentList "/S" -Wait
for ($i = 0; $i -lt 60 -and ((Test-Path $installed) -or (Test-Path $key)); $i++) { Start-Sleep -Milliseconds 500 }

Confirm-That (-not (Test-Path $installed)) "uninstalling removes the launcher"
Confirm-That (-not (Test-Path $startMenu)) "uninstalling removes the Start menu shortcut"
Confirm-That (-not (Test-Path $key)) "uninstalling removes MythByte from the Windows list"
Confirm-That (-not (Test-Path (Split-Path $client))) "uninstalling removes the game"
Confirm-That (Test-Path $draft) "uninstalling keeps the unsaved maps of the map editor"

Remove-Item $olderSetup, "$olderSetup.sha256"
Remove-Item $game -Recurse
