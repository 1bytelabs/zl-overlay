; ZL Overlay - instalador (Inno Setup 6)
; Compilar: ISCC.exe ZLOverlay.iss   (antes, gerar o bin com ..\Iniciar.ps1 -BuildOnly)

#define AppName "ZL Overlay"
#ifndef AppVersion
#define AppVersion "1.0.0"
#endif
#ifndef BuildDir
#define BuildDir "..\bin"
#endif
#define AppExe "ZLOverlay.exe"

[Setup]
AppId={{8F3B2C71-5A9E-4D17-B6C4-2E1F7A9D0C53}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=ZL
AppPublisherURL=
DefaultDirName={autopf}\ZL Overlay
DefaultGroupName=ZL Overlay
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=ZLOverlay-Setup-{#AppVersion}
SetupIconFile=zl-overlay.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
WizardResizable=no
WizardImageFile=wizard-large.bmp
WizardSmallImageFile=wizard-small.bmp
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
ShowLanguageDialog=yes
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
pt.DesktopIcon=Criar atalho na área de trabalho
en.DesktopIcon=Create a desktop shortcut
pt.LaunchApp=Abrir o ZL Overlay agora
en.LaunchApp=Launch ZL Overlay now
pt.PawnStep=Instalando o driver de sensores (PawnIO)...
en.PawnStep=Installing the sensor driver (PawnIO)...
pt.StopApp=Fechando o ZL Overlay em execução...
en.StopApp=Closing the running ZL Overlay...

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#BuildDir}\ZLOverlay.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\ZLOverlay.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\PresentMon.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\sensors\*"; DestDir: "{app}\sensors"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#BuildDir}\PawnIO_setup.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall
Source: "{#BuildDir}\ui\*"; DestDir: "{app}\ui"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#BuildDir}\Microsoft.Web.WebView2.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\Microsoft.Web.WebView2.WinForms.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "zl-overlay.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\ZL Overlay"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\zl-overlay.ico"
Name: "{group}\Desinstalar ZL Overlay"; Filename: "{uninstallexe}"
Name: "{autodesktop}\ZL Overlay"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\zl-overlay.ico"; Tasks: desktopicon

[Run]
Filename: "{tmp}\PawnIO_setup.exe"; Parameters: "-install -silent"; StatusMsg: "{cm:PawnStep}"; Flags: waituntilterminated; Check: PawnNeeded
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
; Remove a tarefa de "Iniciar com o Windows" criada pelo próprio app para todos os usuários.
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -Command ""Get-ScheduledTask | Where-Object TaskName -like 'ZL Overlay - *' | Unregister-ScheduledTask -Confirm:$false"""; Flags: runhidden waituntilterminated; RunOnceId: "RemoveStartupTasks"

[Code]
// O PawnIO só é instalado se ainda não estiver presente (mesma verificação do Iniciar.ps1).
function PawnNeeded(): Boolean;
var
  Version: String;
begin
  Result := True;
  if RegQueryStringValue(HKLM, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO', 'DisplayVersion', Version) then
    Result := CompareStr(Version, '2.2.0') < 0;
end;

