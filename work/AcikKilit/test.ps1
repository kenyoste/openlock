$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
$testOutput = Join-Path $PSScriptRoot 'test-output'
New-Item -ItemType Directory -Force -Path $testOutput | Out-Null
$sources = @('Native.cs','Security.cs','Lang.cs','LanguagePicker.cs','InputGuard.cs','Locker.cs','Program.cs','Tests.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
$refs = @('PresentationCore.dll','PresentationFramework.dll','WindowsBase.dll') | ForEach-Object { '/reference:' + (Join-Path $wpf $_) }
$arguments = @('/nologo','/target:exe','/platform:x64','/main:AcikKilit.Tests','/codepage:65001',('/out:' + (Join-Path $testOutput 'AcikKilit.Tests.exe')),('/resource:' + (Join-Path $PSScriptRoot 'Main.xaml') + ',Main.xaml'),('/resource:' + (Join-Path $PSScriptRoot 'Prompt.xaml') + ',Prompt.xaml'),'/reference:System.dll','/reference:System.Core.dll','/reference:System.Xaml.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.Security.dll') + $refs + $sources
& (Join-Path $framework 'csc.exe') $arguments
if ($LASTEXITCODE -ne 0) { throw 'Test derlemesi başarısız.' }
& (Join-Path $testOutput 'AcikKilit.Tests.exe')
if ($LASTEXITCODE -ne 0) { throw 'Testler başarısız.' }
