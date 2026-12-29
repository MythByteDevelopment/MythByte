param(
    [Parameter(Mandatory)][string]$Version,
    [string]$Output = "MythByte-Setup.exe",
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "../..")
$publish = Join-Path $root "publish"
$folder = Join-Path $publish "MythByteLauncher"
$setup = Join-Path $publish $Output

if (-not $SkipPublish) {
    dotnet publish (Join-Path $root "src/MythByte.Launcher/MythByte.Launcher.csproj") -c Release -r win-x64 -p:PublishPackage=true "-p:Version=$Version" -o $folder
    if ($LASTEXITCODE -ne 0) { throw "Publishing the launcher failed." }
}

$makensis = Get-Command makensis -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source
if (-not $makensis) {
    $installed = Join-Path "${env:ProgramFiles(x86)}" "NSIS/makensis.exe"
    if (-not (Test-Path $installed)) {
        choco install nsis --yes --no-progress
        if ($LASTEXITCODE -ne 0) { throw "Installing NSIS failed." }
    }
    $makensis = $installed
}

$fileVersion = ($Version -split "-")[0] + ".0"
$files = Join-Path $folder "*.*"
& $makensis -WX -V2 "-DVERSION=$Version" "-DFILE_VERSION=$fileVersion" "-DFILES=$files" "-DOUTPUT=$setup" (Join-Path $PSScriptRoot "setup.nsi")
if ($LASTEXITCODE -ne 0) { throw "Building the installer failed." }

$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$setup.sha256", "$hash  $Output`n")
Write-Host "Built $setup"
