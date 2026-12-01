param([string]$OutDir = (Join-Path (Split-Path $PSScriptRoot -Parent | Split-Path -Parent) 'outputs\OpenLock'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$wpf = Join-Path $framework 'WPF'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$sources = @('Native.cs','Security.cs','Lang.cs','LanguagePicker.cs','InputGuard.cs','Locker.cs','Program.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
$refs = @('PresentationCore.dll','PresentationFramework.dll','WindowsBase.dll') | ForEach-Object { '/reference:' + (Join-Path $wpf $_) }
$arguments = @('/nologo','/target:winexe','/platform:x64','/optimize+','/warn:4','/codepage:65001',('/out:' + (Join-Path $OutDir 'OpenLock.exe')),('/win32manifest:' + (Join-Path $PSScriptRoot 'app.manifest')),('/resource:' + (Join-Path $PSScriptRoot 'Main.xaml') + ',Main.xaml'),('/resource:' + (Join-Path $PSScriptRoot 'Prompt.xaml') + ',Prompt.xaml'),'/reference:System.dll','/reference:System.Core.dll','/reference:System.Xaml.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.Security.dll') + $refs + $sources
& $compiler $arguments
if ($LASTEXITCODE -ne 0) { throw 'Derleme başarısız.' }
$config = Join-Path $PSScriptRoot 'OpenLock.exe.config'
if (-not (Test-Path -LiteralPath $config)) { $config = Join-Path $PSScriptRoot 'AcikKilit.exe.config' }
Copy-Item -LiteralPath $config -Destination (Join-Path $OutDir 'OpenLock.exe.config') -Force
Write-Output (Join-Path $OutDir 'OpenLock.exe')
