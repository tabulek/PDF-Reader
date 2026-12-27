; Instalator Czytnika PDF. Instaluje tylko dla biezacego uzytkownika - bez hasla administratora.
#define Nazwa "Czytnik PDF"
#define Wersja "1.1.0"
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
OutputBaseFilename=CzytnikPDF_Instalator_{#Wersja}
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

[Tasks]
Name: "pulpit"; Description: "Skrót na pulpicie"
Name: "menu"; Description: "Polecenia „Otwórz w Czytniku PDF” i „Czytaj na głos” w menu prawego przycisku myszy"

[Files]
Source: "..\bin\{#Exe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\{#Exe}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\pdfium.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\LICENCJE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\grafika\dokument_czerwony.ico"; DestDir: "{app}"; Flags: ignoreversion

; Nowa nazwa pliku ikony wymusza odswiezenie - Windows pamieta stare ikony po sciezce.
[InstallDelete]
Type: files; Name: "{app}\dokument.ico"

[Icons]
Name: "{autoprograms}\{#Nazwa}"; Filename: "{app}\{#Exe}"; AppUserModelID: "CzytnikPDF.App"
Name: "{autodesktop}\{#Nazwa}"; Filename: "{app}\{#Exe}"; AppUserModelID: "CzytnikPDF.App"; Tasks: pulpit

[Registry]
; typ dokumentu
Root: HKA; Subkey: "Software\Classes\{#ProgId}"; ValueType: string; ValueData: "Dokument PDF"; Flags: uninsdeletekey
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
Root: HKA; Subkey: "Software\CzytnikPDF\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "{#Nazwa}"
Root: HKA; Subkey: "Software\CzytnikPDF\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Czytanie, edycja i drukowanie dokumentów PDF"
Root: HKA; Subkey: "Software\CzytnikPDF\Capabilities"; ValueType: string; ValueName: "ApplicationIcon"; ValueData: "{app}\{#Exe},0"
Root: HKA; Subkey: "Software\CzytnikPDF\Capabilities\FileAssociations"; ValueType: string; ValueName: ".pdf"; ValueData: "{#ProgId}"
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "{#Nazwa}"; ValueData: "Software\CzytnikPDF\Capabilities"; Flags: uninsdeletevalue
; uruchamianie przez Win+R
Root: HKA; Subkey: "Software\Microsoft\Windows\CurrentVersion\App Paths\{#Exe}"; ValueType: string; ValueData: "{app}\{#Exe}"; Flags: uninsdeletekey
; menu prawego przycisku myszy
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Otworz"; ValueType: string; ValueData: "Otwórz w Czytniku PDF"; Tasks: menu; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Otworz"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#Exe},0"; Tasks: menu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Otworz\command"; ValueType: string; ValueData: """{app}\{#Exe}"" ""%1"""; Tasks: menu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Glos"; ValueType: string; ValueData: "Czytaj na głos"; Tasks: menu; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Glos"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#Exe},0"; Tasks: menu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\CzytnikPDF.Glos\command"; ValueType: string; ValueData: """{app}\{#Exe}"" /glos ""%1"""; Tasks: menu

[Run]
Filename: "ms-settings:defaultapps?registeredAppUser=Czytnik%20PDF"; Description: "Ustaw jako domyślny program do plików PDF (otworzy Ustawienia Windows)"; Flags: postinstall shellexec nowait skipifsilent
Filename: "{app}\{#Exe}"; Description: "Uruchom {#Nazwa}"; Flags: postinstall nowait skipifsilent

[UninstallDelete]
Type: files; Name: "{userappdata}\CzytnikPDF\ustawienia.txt"
Type: dirifempty; Name: "{userappdata}\CzytnikPDF"
