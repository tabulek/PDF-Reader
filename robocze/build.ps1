# Buduje program i instalator. Uruchom: powershell -ExecutionPolicy Bypass -File robocze\build.ps1
# Wymaga tylko .NET Framework 4.8 (jest w Windows) i Inno Setup 6.
param([switch]$BezInstalatora)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$src = Join-Path $here 'aplikacja'
$out = Join-Path $here 'bin'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force $out | Out-Null

$refs = "$fw\WPF\PresentationFramework.dll", "$fw\WPF\PresentationCore.dll", "$fw\WPF\WindowsBase.dll", "$fw\WPF\System.Speech.dll", "$fw\System.Xaml.dll", "$fw\System.Drawing.dll"
$common = @('/nologo', '/codepage:65001', '/optimize+', '/platform:x64', '/warn:4', "/win32manifest:$src\app.manifest") +
    ($refs | ForEach-Object { "/reference:$_" }) +
    ('Theme.xaml', 'Main.xaml', 'Print.xaml' | ForEach-Object { "/resource:$src\$_,$_" }) + "/resource:$here\grafika\app.ico,app.ico"

$sources = Get-ChildItem $src -Filter *.cs | ForEach-Object FullName
& "$fw\csc.exe" @common /target:winexe "/win32icon:$here\grafika\app.ico" "/out:$out\CzytnikPDF.exe" $sources
if ($LASTEXITCODE) { throw 'Kompilacja programu nie powiodla sie.' }
Copy-Item "$src\app.config" "$out\CzytnikPDF.exe.config" -Force
Copy-Item "$here\biblioteki\pdfium.dll" $out -Force
Copy-Item "$here\biblioteki\LICENCJE.txt" $out -Force
Write-Host "Program: $out\CzytnikPDF.exe"
if ($BezInstalatora) { return }

$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Brak Inno Setup 6. Pobierz z jrsoftware.org albo: winget install JRSoftware.InnoSetup' }
& $iscc /Qp "$here\instalator\instalator.iss"
if ($LASTEXITCODE) { throw 'Budowanie instalatora nie powiodlo sie.' }
Get-ChildItem (Join-Path (Split-Path $here) 'produkcja\aplikacja') | ForEach-Object { "{0}  ({1:N1} MB)" -f $_.FullName, ($_.Length / 1MB) }
