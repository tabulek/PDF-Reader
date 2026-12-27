; Instalator PDF Reader. Instaluje tylko dla biezacego uzytkownika - bez hasla administratora.
#define Nazwa "PDF Reader"
; nazwa do wersji 1.1.0; aktualizacja usuwa jej skroty i wpis
#define StaraNazwa "Czytnik PDF"
#define Wersja "1.2.1"
#define Exe "CzytnikPDF.exe"
#define ProgId "CzytnikPDF.Dokument"

[Setup]
AppId={{7E0B5C0A-3C1E-4B52-9D53-2A6C1C7F4E11}
AppName={#Nazwa}
AppVersion={#Wersja}
AppVerName={#Nazwa} {#Wersja}
VersionInfoVersion={#Wersja}
DefaultDirName={autopf}\{#Nazwa}
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\..\produkcja\aplikacja
OutputBaseFilename=PDF_Reader_Setup_{#Wersja}
ShowLanguageDialog=yes
SetupIconFile=..\grafika\app.ico
UninstallDisplayIcon={app}\{#Exe}
UninstallDisplayName={#Nazwa}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
ChangesAssociations=yes
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
pl.Pulpit=Skrót na pulpicie
en.Pulpit=Desktop shortcut
pl.Menu=Polecenia „Otwórz w PDF Reader” i „Czytaj na głos” w menu prawego przycisku myszy
en.Menu=“Open in PDF Reader” and “Read aloud” in the right-click menu
pl.Typ=Dokument PDF
en.Typ=PDF document
pl.Opis=Czytanie, edycja i drukowanie dokumentów PDF
en.Opis=Read, edit and print PDF documents
pl.Otworz=Otwórz w PDF Reader
en.Otworz=Open in PDF Reader
pl.Glos=Czytaj na głos
en.Glos=Read aloud
pl.Domyslny=Ustaw jako domyślny program do plików PDF (otworzy Ustawienia Windows)
en.Domyslny=Set as the default app for PDF files (opens Windows Settings)
pl.Uruchom=Uruchom PDF Reader
en.Uruchom=Start PDF Reader

[Tasks]
Name: "pulpit"; Description: "{cm:Pulpit}"
Name: "menu"; Description: "{cm:Menu}"

[Files]
Source: "..\bin\{#Exe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\{#Exe}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\pdfium.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\LICENCJE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\biblioteki\licencje\*"; DestDir: "{app}\licencje"; Flags: ignoreversion
Source: "..\grafika\dokument_czerwony.ico"; DestDir: "{app}"; Flags: ignoreversion

; Nowa nazwa pliku ikony wymusza odswiezenie - Windows pamieta stare ikony po sciezce.
[InstallDelete]
Type: files; Name: "{app}\dokument.ico"
Type: files; Name: "{autoprograms}\{#StaraNazwa}.lnk"
Type: files; Name: "{autodesktop}\{#StaraNazwa}.lnk"

[Icons]
Name: "{autoprograms}\{#Nazwa}"; Filename: "{app}\{#Exe}"; AppUserModelID: "CzytnikPDF.App"
Name: "{autodesktop}\{#Nazwa}"; Filename: "{app}\{#Exe}"; AppUserModelID: "CzytnikPDF.App"; Tasks: pulpit

[Registry]
; typ dokumentu
Root: HKA; Subkey: "Software\Classes\{#ProgId}"; ValueType: string; ValueData: "{cm:Typ}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\{#ProgId}"; ValueType: string; ValueName: "AppUserModelID"; ValueData: "CzytnikPDF.App"
Root: HKA; Subkey: "Software\Classes\{#ProgId}\DefaultIcon"; ValueType: string; ValueData: "{app}\dokument_czerwony.ico"
Root: HKA; Subkey: "Software\Classes\{#ProgId}\shell\open\command"; ValueType: string; ValueData: """{app}\{#Exe}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\{#ProgId}\shell\print\command"; ValueType: string; ValueData: """{app}\{#Exe}"" /drukuj ""%1"""
; lista "Otworz za pomoca"
Root: HKA; Subkey: "Software\Classes\.pdf\OpenWithProgids"; ValueType: string; ValueName: "{#ProgId}"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#Exe}"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "{#Nazwa}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Applications\{#Exe}\SupportedTypes"; ValueType: string; ValueName: ".pdf"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\{#Exe}\shell\open\command"; ValueType: string; ValueData: """{app}\{#Exe}"" ""%1"""
; Ustawienia > Aplikacje domyslne
Root: HKA; Subkey: "Software\CzytnikPDF"; Flags: uninsdeletekey
; jezyk programu, dopoki uzytkownik nie wybierze innego w menu (patrz Lang.cs)
Root: HKA; Subkey: "Software\CzytnikPDF"; ValueType: string; ValueName: "Jezyk"; ValueData: "{language}"
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: none; ValueName: "{#StaraNazwa}"; Flags: deletevalue
Root: HKA; Subkey: "Software\CzytnikPDF\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "{#Nazwa}"
Root: HKA; Subkey: "Software\CzytnikPDF\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "{cm:Opis}"
Root: HKA; Subkey: "Software\CzytnikPDF\Capabilities"; ValueType: string; ValueName: "ApplicationIcon"; ValueData: "{app}\{#Exe},0"
Root: HKA; Subkey: "Software\CzytnikPDF\Capabilities\FileAssociations"; ValueType: string; ValueName: ".pdf"; ValueData: "{#ProgId}"
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "{#Nazwa}"; ValueData: "Software\CzytnikPDF\Capabilities"; Flags: uninsdeletevalue
; uruchamianie przez Win+R
Root: HKA; Subkey: "Software\Microsoft\Windows\CurrentVersion\App Paths\{#Exe}"; ValueType: string; ValueData: "{app}\{#Exe}"; Flags: uninsdeletekey
; menu prawego przycisku myszy
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Otworz"; ValueType: string; ValueData: "{cm:Otworz}"; Tasks: menu; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Otworz"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#Exe},0"; Tasks: menu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Otworz\command"; ValueType: string; ValueData: """{app}\{#Exe}"" ""%1"""; Tasks: menu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Glos"; ValueType: string; ValueData: "{cm:Glos}"; Tasks: menu; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Glos"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#Exe},0"; Tasks: menu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Glos\command"; ValueType: string; ValueData: """{app}\{#Exe}"" /glos ""%1"""; Tasks: menu

[Run]
Filename: "ms-settings:defaultapps?registeredAppUser=PDF%20Reader"; Description: "{cm:Domyslny}"; Flags: postinstall shellexec nowait skipifsilent
Filename: "{app}\{#Exe}"; Description: "{cm:Uruchom}"; Flags: postinstall nowait skipifsilent

[UninstallDelete]
Type: files; Name: "{userappdata}\CzytnikPDF\ustawienia.txt"
Type: dirifempty; Name: "{userappdata}\CzytnikPDF"
