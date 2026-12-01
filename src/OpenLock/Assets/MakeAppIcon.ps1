param(
    [Parameter(Mandatory = $true)][string]$PngPath,
    [Parameter(Mandatory = $true)][string]$IcoPath
)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$writer = Join-Path $PSScriptRoot 'IcoWriter.cs'
$logoSquare = Join-Path (Split-Path $PSScriptRoot -Parent) 'LogoSquare.cs'
$gen = Join-Path $PSScriptRoot 'IcoWriter.exe'

$cscArgs = @(
    '/nologo',
    '/platform:x64',
    '/optimize+',
    ('/out:' + $gen),
    '/reference:System.Drawing.dll',
    $logoSquare,
    $writer
)
& (Join-Path $framework 'csc.exe') @cscArgs
if ($LASTEXITCODE -ne 0) { throw 'IcoWriter derlenemedi.' }

& $gen (Resolve-Path -LiteralPath $PngPath).Path $IcoPath
if ($LASTEXITCODE -ne 0) { throw 'ICO oluşturulamadı.' }