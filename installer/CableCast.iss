; Installer CableCast. Si compila con build.ps1 (passa AppVersion e PublishDir).
#ifndef AppVersion
  #define AppVersion "1.1.6"
#endif
#ifndef PublishDir
  #define PublishDir "..\artifacts\publish"
#endif
#define AppName "CableCast"
#define AppExe "CableCast.exe"
#define AppUninstallKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\{6B1D2C0E-4F3A-4E7B-9C55-CA81E0CA57C1}_is1"

[Setup]
AppId={{6B1D2C0E-4F3A-4E7B-9C55-CA81E0CA57C1}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppName}
DefaultDirName={autopf}\{#AppName}
UsePreviousAppDir=yes
UsePreviousGroup=yes
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=..\artifacts
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
SetupIconFile=..\src\CableCast\Resources\app.ico
UninstallDisplayIcon={app}\{#AppExe}
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
WizardStyle=modern
ShowLanguageDialog=yes
CloseApplications=yes

[Languages]
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIconTask}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[CustomMessages]
italian.DesktopIconTask=Crea un collegamento sul desktop
english.DesktopIconTask=Create a desktop shortcut
spanish.DesktopIconTask=Crear un acceso directo en el escritorio
italian.UninstallProgram=Disinstalla %1
english.UninstallProgram=Uninstall %1
spanish.UninstallProgram=Desinstalar %1

[Code]
var
  ExistingVersion: String;
  ExistingUninstallString: String;
  MaintenancePage: TInputOptionWizardPage;
  ReinstallCompleted: Boolean;

procedure StopAdb;
var
  Code: Integer;
  Adb: String;
begin
  Adb := ExpandConstant('{app}\tools\scrcpy\adb.exe');
  if FileExists(Adb) then
    Exec(Adb, 'kill-server', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

function Translate(const Italian, English, Spanish: String): String;
begin
  if ActiveLanguage = 'english' then
    Result := English
  else if ActiveLanguage = 'spanish' then
    Result := Spanish
  else
    Result := Italian;
end;

function NextVersionPart(var Value: String): Integer;
var
  DotPos: Integer;
  Part: String;
begin
  DotPos := Pos('.', Value);
  if DotPos = 0 then
  begin
    Part := Value;
    Value := '';
  end
  else
  begin
    Part := Copy(Value, 1, DotPos - 1);
    Delete(Value, 1, DotPos);
  end;
  Result := StrToIntDef(Part, 0);
end;

function CompareVersions(Left, Right: String): Integer;
var
  LeftPart, RightPart: Integer;
begin
  while (Left <> '') or (Right <> '') do
  begin
    LeftPart := NextVersionPart(Left);
    RightPart := NextVersionPart(Right);
    if LeftPart > RightPart then
    begin
      Result := 1;
      Exit;
    end;
    if LeftPart < RightPart then
    begin
      Result := -1;
      Exit;
    end;
  end;
  Result := 0;
end;

function ReadInstalledValue(const ValueName: String; var Value: String): Boolean;
begin
  Result := RegQueryStringValue(HKLM64, '{#AppUninstallKey}', ValueName, Value);
end;

function InitializeSetup(): Boolean;
var
  Comparison: Integer;
begin
  ExistingVersion := '';
  ExistingUninstallString := '';
  Result := True;
  if not ReadInstalledValue('DisplayVersion', ExistingVersion) then
    Exit;

  ReadInstalledValue('UninstallString', ExistingUninstallString);
  Comparison := CompareVersions('{#AppVersion}', ExistingVersion);
  if Comparison < 0 then
  begin
    Result := MsgBox(
      Translate(
        'È già installata una versione più recente di CableCast (' + ExistingVersion +
          '). Vuoi continuare e installare la versione precedente {#AppVersion}?',
        'A newer version of CableCast (' + ExistingVersion +
          ') is already installed. Do you want to install the older version {#AppVersion}?',
        'Ya hay instalada una versión más reciente de CableCast (' + ExistingVersion +
          '). ¿Quieres instalar la versión anterior {#AppVersion}?'),
      mbConfirmation, MB_YESNO) = IDYES;
  end;
end;

procedure InitializeWizard();
var
  Comparison: Integer;
begin
  if ExistingVersion = '' then
  begin
    WizardForm.WelcomeLabel1.Caption := Translate(
      'Benvenuto nell''installazione di CableCast', 'Welcome to CableCast Setup', 'Te damos la bienvenida al instalador de CableCast');
    WizardForm.WelcomeLabel2.Caption := Translate(
      'Questa procedura installerà CableCast {#AppVersion} sul computer.',
      'This wizard will install CableCast {#AppVersion} on your computer.',
      'Este asistente instalará CableCast {#AppVersion} en el equipo.');
    Exit;
  end;

  Comparison := CompareVersions('{#AppVersion}', ExistingVersion);
  if Comparison > 0 then
  begin
    WizardForm.WelcomeLabel1.Caption := Translate('Aggiornamento di CableCast', 'Updating CableCast', 'Actualización de CableCast');
    WizardForm.WelcomeLabel2.Caption := Translate(
      'CableCast verrà aggiornato dalla versione ' + ExistingVersion +
        ' alla versione {#AppVersion}. Le impostazioni e i profili personali verranno mantenuti.',
      'CableCast will be upgraded from version ' + ExistingVersion +
        ' to version {#AppVersion}. Your settings and profiles will be kept.',
      'CableCast se actualizará de la versión ' + ExistingVersion +
        ' a la versión {#AppVersion}. Se conservarán la configuración y los perfiles.');
  end
  else if Comparison = 0 then
  begin
    WizardForm.WelcomeLabel1.Caption := Translate('Manutenzione di CableCast', 'CableCast maintenance', 'Mantenimiento de CableCast');
    WizardForm.WelcomeLabel2.Caption := Translate(
      'La versione ' + ExistingVersion + ' è già installata. Scegli se riparare l''installazione o reinstallare la versione corrente.',
      'Version ' + ExistingVersion + ' is already installed. Choose to repair the installation or reinstall the current version.',
      'La versión ' + ExistingVersion + ' ya está instalada. Elige reparar la instalación o volver a instalar la versión actual.');
    MaintenancePage := CreateInputOptionPage(wpWelcome,
      Translate('Manutenzione dell''installazione', 'Installation maintenance', 'Mantenimiento de la instalación'),
      Translate('Scegli un''operazione', 'Choose an operation', 'Elige una operación'),
      Translate('In entrambi i casi le impostazioni e i profili personali vengono mantenuti.',
        'Your settings and profiles are kept in either case.',
        'La configuración y los perfiles se conservan en ambos casos.'),
      True, False);
    MaintenancePage.Add(Translate(
      'Ripara l''installazione mantenendo i file personali e le scorciatoie.',
      'Repair the installation while keeping personal files and shortcuts.',
      'Repara la instalación conservando los archivos personales y los accesos directos.'));
    MaintenancePage.Add(Translate(
      'Disinstalla e reinstalla la versione corrente; i dati personali restano conservati.',
      'Uninstall and reinstall the current version; personal data is preserved.',
      'Desinstala y vuelve a instalar la versión actual; se conservan los datos personales.'));
    MaintenancePage.SelectedValueIndex := 0;
  end
  else
  begin
    WizardForm.WelcomeLabel1.Caption := Translate(
      'Installazione di una versione precedente', 'Installing an older version', 'Instalando una versión anterior');
    WizardForm.WelcomeLabel2.Caption := Translate(
      'Stai installando CableCast {#AppVersion} sopra la versione ' + ExistingVersion +
        '. Le impostazioni e i profili personali verranno mantenuti.',
      'You are installing CableCast {#AppVersion} over version ' + ExistingVersion +
        '. Your settings and profiles will be kept.',
      'Vas a instalar CableCast {#AppVersion} sobre la versión ' + ExistingVersion +
        '. Se conservarán la configuración y los perfiles.');
  end;

end;

function UninstallerExecutable(const CommandLine: String): String;
var
  Value: String;
  QuotePos: Integer;
  SpacePos: Integer;
begin
  Value := Trim(CommandLine);
  Result := '';
  if Value = '' then Exit;
  if Value[1] = '"' then
  begin
    Delete(Value, 1, 1);
    QuotePos := Pos('"', Value);
    if QuotePos > 0 then
      Result := Copy(Value, 1, QuotePos - 1);
  end
  else
  begin
    SpacePos := Pos(' ', Value);
    if SpacePos > 0 then
      Result := Copy(Value, 1, SpacePos - 1)
    else
      Result := Value;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Uninstaller: String;
  ResultCode: Integer;
begin
  StopAdb;
  Result := '';
  if ExistingVersion <> '' then
  begin
    if CompareVersions('{#AppVersion}', ExistingVersion) = 0 then
    begin
      if (MaintenancePage.SelectedValueIndex = 1) and not ReinstallCompleted then
      begin
        Uninstaller := UninstallerExecutable(ExistingUninstallString);
        if (Uninstaller = '') or not FileExists(Uninstaller) then
        begin
          Result := Translate(
            'Non è stato possibile trovare il programma di disinstallazione esistente.',
            'The existing uninstaller could not be found.',
            'No se encontró el desinstalador existente.');
          Exit;
        end;
        if not Exec(Uninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '',
          SW_HIDE, ewWaitUntilTerminated, ResultCode) or (ResultCode <> 0) then
        begin
          Result := Translate(
            'La disinstallazione della versione corrente non è riuscita; CableCast non è stata modificata.',
            'Uninstalling the current version failed; CableCast was not changed.',
            'No se pudo desinstalar la versión actual; CableCast no se ha modificado.');
          Exit;
        end;
        ReinstallCompleted := True;
      end;
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then StopAdb;
end;

[UninstallRun]
Filename: "{app}\tools\scrcpy\adb.exe"; Parameters: "kill-server"; Flags: runhidden skipifdoesntexist; RunOnceId: "KillAdb"
