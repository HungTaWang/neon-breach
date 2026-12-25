param(
  [string]$Runtime = 'win-x64',
  [string]$OutputDir = 'publish/win-x64'
)

$ErrorActionPreference = 'Stop'

& "$PSScriptRoot\check.ps1"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet publish src/Game.Desktop/Game.Desktop.csproj `
  -c Release `
  -r $Runtime `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o $OutputDir

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$zipPath = Join-Path (Split-Path $OutputDir -Parent) "NeonBreach-$Runtime.zip"
Compress-Archive -Path "$OutputDir\*" -DestinationPath $zipPath -Force
Write-Host "Packaged portable build: $zipPath"
