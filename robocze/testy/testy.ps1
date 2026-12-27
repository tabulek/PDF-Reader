# Uruchamia testy. Uzycie: powershell -ExecutionPolicy Bypass -File robocze\testy\testy.ps1 [-Czesci silnik,okno]
param([string]$Wyniki = (Join-Path $env:TEMP 'CzytnikPDF_testy'), [string]$Czesci = 'silnik,edycja,edytor,jezyk,druk,okno,karty')
$ErrorActionPreference = 'Stop'
$r = Split-Path $PSScriptRoot
$src = "$r\aplikacja"; $fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force $Wyniki | Out-Null
python "$PSScriptRoot\pliki_testowe.py" "$Wyniki\pdf"
if ($LASTEXITCODE) { throw 'Nie udalo sie utworzyc plikow testowych.' }
$refs = "$fw\WPF\PresentationFramework.dll", "$fw\WPF\PresentationCore.dll", "$fw\WPF\WindowsBase.dll", "$fw\WPF\System.Speech.dll", "$fw\System.Xaml.dll", "$fw\System.Drawing.dll" | % { "/reference:$_" }
$res = 'Theme.xaml', 'Main.xaml', 'Print.xaml' | % { "/resource:$src\$_,$_" }
$cs = Get-ChildItem $src -Filter *.cs | % FullName
& "$fw\csc.exe" /nologo /codepage:65001 /platform:x64 /define:TESTY /target:exe "/win32manifest:$src\app.manifest" @refs @res "/resource:$r\grafika\app.ico,app.ico" "/out:$Wyniki\Testy.exe" $cs (Get-ChildItem $PSScriptRoot -Filter *.cs | % FullName)
if ($LASTEXITCODE) { throw 'Kompilacja testow nie powiodla sie.' }
Copy-Item "$r\biblioteki\pdfium.dll" $Wyniki -Force
Copy-Item "$src\app.config" "$Wyniki\Testy.exe.config" -Force
# Niezalezne czesci naraz, kazda na wlasnej kopii plikow.
$lista = $Czesci -split ',' | % {
    New-Item -ItemType Directory -Force "$Wyniki\$_" | Out-Null
    Copy-Item "$Wyniki\pdf" "$Wyniki\$_" -Recurse -Force
    $p = Start-Process "$Wyniki\Testy.exe" -ArgumentList "`"$Wyniki\$_\pdf`"", "`"$Wyniki\$_\zrzuty`"", $_ -NoNewWindow -PassThru -RedirectStandardOutput "$Wyniki\$_\wynik.txt" -RedirectStandardError "$Wyniki\$_\bledy.txt"
    $null = $p.Handle
    [pscustomobject]@{ Nazwa = $_; Proces = $p }
}
$zle = 0
$env:PYTHONIOENCODING = 'utf-8'
python "$PSScriptRoot\sprawdz_tlumaczenia.py"
if ($LASTEXITCODE) { $zle++ }
foreach ($c in $lista) {
    if (-not $c.Proces.WaitForExit(120000)) { $c.Proces.Kill(); "$($c.Nazwa): PRZEKROCZONY CZAS"; $zle++ }
    elseif ($c.Proces.ExitCode) { $zle++ }
    Get-Content "$Wyniki\$($c.Nazwa)\wynik.txt", "$Wyniki\$($c.Nazwa)\bledy.txt"
}
if (',' + $Czesci + ',' -notlike '*,edycja,*') { exit $zle }
# Zapisane pliki sprawdza jeszcze drugi, niezalezny program (MuPDF).
python "$PSScriptRoot\sprawdz_edycje.py" "$Wyniki\edycja\zrzuty"
if ($LASTEXITCODE) { $zle++ }
exit $zle
