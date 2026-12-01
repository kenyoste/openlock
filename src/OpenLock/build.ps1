param(
    [string]$OutDir = (Join-Path (Split-Path $PSScriptRoot -Parent | Split-Path -Parent) 'outputs\OpenLock')
)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$wpf = Join-Path $framework 'WPF'
$views = Join-Path $PSScriptRoot 'Views'
$assets = Join-Path $PSScriptRoot 'Assets'
$fonts = Join-Path $assets 'Fonts'
$fontRegular = Join-Path $fonts 'SpaceGrotesk-Regular.ttf'
$fontBold = Join-Path $fonts 'SpaceGrotesk-Bold.ttf'

if (-not (Test-Path -LiteralPath $fontRegular)) { throw 'Assets\Fonts\SpaceGrotesk-Regular.ttf eksik.' }
if (-not (Test-Path -LiteralPath $fontBold)) { throw 'Assets\Fonts\SpaceGrotesk-Bold.ttf eksik.' }

$logoPng = Join-Path $assets 'logo.png'
if (-not (Test-Path -LiteralPath $logoPng)) { throw 'Assets\logo.png eksik.' }
$appIco = Join-Path $assets 'app.ico'
& (Join-Path $assets 'MakeAppIcon.ps1') -PngPath $logoPng -IcoPath $appIco

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$outAssets = Join-Path $OutDir 'Assets'
$outFonts = Join-Path $outAssets 'Fonts'
New-Item -ItemType Directory -Force -Path $outAssets, $outFonts | Out-Null

$sources = @(
    'Native.cs', 'Security.cs', 'Lang.cs', 'LanguagePicker.cs', 'SessionLog.cs', 'ProcessGuard.cs',
    'AppAssets.cs', 'LogoSquare.cs', 'DataProtectionIO.cs', 'BrandTypography.cs', 'Splash.cs', 'InputGuard.cs', 'Locker.cs', 'Program.cs'
) | ForEach-Object { Join-Path $PSScriptRoot $_ }

$refs = @('PresentationCore.dll', 'PresentationFramework.dll', 'WindowsBase.dll') |
    ForEach-Object { '/reference:' + (Join-Path $wpf $_) }

$arguments = @(
    '/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/warn:4', '/codepage:65001',
    ('/out:' + (Join-Path $OutDir 'OpenLock.exe')),
    ('/win32icon:' + $appIco),
    ('/win32manifest:' + (Join-Path $assets 'app.manifest')),
    ('/resource:' + (Join-Path $views 'Main.xaml') + ',Main.xaml'),
    ('/resource:' + (Join-Path $views 'Prompt.xaml') + ',Prompt.xaml'),
    ('/resource:' + (Join-Path $views 'SplashView.xaml') + ',SplashView.xaml'),
    ('/resource:' + $fontRegular + ',Assets.Fonts.SpaceGrotesk-Regular.ttf'),
    ('/resource:' + $fontBold + ',Assets.Fonts.SpaceGrotesk-Bold.ttf'),
    ('/resource:' + $logoPng + ',Assets.logo.png'),
    '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Xaml.dll',
    '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll', '/reference:System.Security.dll'
) + $refs + $sources

& $compiler $arguments
if ($LASTEXITCODE -ne 0) { throw 'Derleme başarısız.' }

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'OpenLock.exe.config') -Destination (Join-Path $OutDir 'OpenLock.exe.config') -Force
Copy-Item -LiteralPath $fontRegular -Destination (Join-Path $outFonts 'SpaceGrotesk-Regular.ttf') -Force
Copy-Item -LiteralPath $fontBold -Destination (Join-Path $outFonts 'SpaceGrotesk-Bold.ttf') -Force
Copy-Item -LiteralPath $logoPng -Destination (Join-Path $outAssets 'logo.png') -Force
Copy-Item -LiteralPath $appIco -Destination (Join-Path $outAssets 'app.ico') -Force
$legacyFonts = Join-Path $OutDir 'Fonts'
if (Test-Path -LiteralPath $legacyFonts) { Remove-Item -LiteralPath $legacyFonts -Recurse -Force }
Write-Output (Join-Path $OutDir 'OpenLock.exe')