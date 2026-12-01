param(
    [string]$OutDir = (Join-Path $PSScriptRoot 'outputs\OpenLock')
)
$ErrorActionPreference = 'Stop'

$src = Join-Path $PSScriptRoot 'src\OpenLock'
& (Join-Path $src 'build.ps1') -OutDir $OutDir

Write-Host ''
Write-Host 'Derlendi:' (Join-Path $OutDir 'OpenLock.exe')
Write-Host 'Config  :' (Join-Path $OutDir 'OpenLock.exe.config')
Write-Host 'Font    :' (Join-Path $OutDir 'Assets\Fonts\SpaceGrotesk-Regular.ttf')
Write-Host ''
Write-Host 'Download klasörüne kopyalamak için:'
Write-Host "  .\build.ps1 -OutDir (Join-Path `$PSScriptRoot 'download')"