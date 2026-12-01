; Installateur Windows de Sons Of The Forest Trainer (Inno Setup 6.7).
; Compilé par « build.ps1 -Release ».
;
; Ce qu'il fait :
;  - trouve tout seul Sons of the Forest (bibliothèques Steam) ;
;  - installe RedLoader, le chargeur de mods, s'il manque ou s'il est trop ancien
;    (pris sur sa page officielle, empreinte vérifiée) ;
;  - installe le trainer, place son mod dans le jeu et crée les raccourcis.
; Aucun droit d'administrateur n'est demandé.
; Désinstallation : Paramètres Windows > Applications > Sons Of The Forest Trainer.
; Remplace SAM Trainer, son nom jusqu'à la version 1.0.1 : réglages, copies et cache sont repris.
;
; Sans fenêtre :  Sons-Of-The-Forest-Trainer-Setup-1.1.0.exe /SILENT /GAMEDIR="D:\Jeux\Sons Of The Forest"

#define AppName "Sons Of The Forest Trainer"
#define Ident "SonsOfTheForestTrainer"
#define AppExe Ident + ".exe"
#define Repo "https://github.com/TheUnknownMurda/Sons-Of-The-Forest-Trainer"
#define RegKey "Software\" + Ident
; L'ancien nom
#define OldIdent "SamTrainer"
#define OldRegKey "Software\" + OldIdent
#define OldUninstKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\{3FEF0169-9E0C-41A1-AE64-78015D5095AA}_is1"
#ifndef AppVersion
  #define AppVersion "1.1.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\release\app"
#endif
#ifndef OutputName
  #define OutputName "Sons-Of-The-Forest-Trainer-Setup-" + AppVersion
#endif

; RedLoader : la même version et la même empreinte que dans src\SonsOfTheForestTrainer.App\Files.cs
#define RedVersion "0.8.6"
#define RedSha256 "1429bee2fe6a5b1b82bb06a447762b09e9faf077138966fbfe65c687123fd4eb"
#ifndef RedUrl
  #define RedUrl "https://github.com/ToniMacaroni/RedLoader/releases/download/0.8.6/Redloader.zip"
#endif

; Microsoft Edge WebView2 : déjà dans Windows 11 et dans Windows 10 à jour
#ifndef WebGuid
  #define WebGuid "{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
#endif
#ifndef WebUrl
  #define WebUrl "https://go.microsoft.com/fwlink/p/?LinkId=2124703"
#endif

[Setup]
AppId={{87574E2A-66AD-43B4-BC84-E018EF53DE78}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=TheUnknownMurda
AppPublisherURL={#Repo}
AppSupportURL={#Repo}/issues
AppUpdatesURL={#Repo}/releases
AppComments=Trainer et gestionnaire de mods pour Sons of the Forest
AppCopyright=Copyright (c) 2026 TheUnknownMurda
AppMutex={#Ident}.SingleInstance,{#OldIdent}.SingleInstance
SetupMutex={#Ident}.Setup
VersionInfoVersion={#AppVersion}
VersionInfoDescription=Installateur de {#AppName}
DefaultDirName={autopf}\{#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\release
OutputBaseFilename={#OutputName}
SetupIconFile=..\src\SonsOfTheForestTrainer.App\icon.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern dark hidebevels
WizardBackColor=#0d1210
WizardBackImageFile=images\back-100.png,images\back-150.png,images\back-200.png
WizardImageFile=images\wizard-100.png,images\wizard-150.png,images\wizard-200.png
WizardSmallImageFile=images\small-58.png,images\small-87.png,images\small-116.png
Compression=lzma2/ultra64
SolidCompression=yes
ArchiveExtraction=full
SetupLogging=yes
ShowLanguageDialog=no
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[Messages]
WelcomeLabel1=[name]
WelcomeLabel2=Un trainer et gestionnaire de mods qui s'affiche par-dessus le jeu.%n%nL'installation s'occupe de tout :%n%n   •  ton jeu est trouvé dans Steam ;%n   •  RedLoader, le chargeur de mods, est ajouté s'il manque ;%n   •  le mod du trainer est placé dans le jeu.%n%nFerme le jeu avant de continuer.
ClickNext=Clique sur Suivant pour continuer, ou sur Annuler pour quitter.
ExitSetupMessage=L'installation n'est pas terminée.%n%nQuitter quand même ?
WizardSelectTasks=Raccourcis
SelectTasksDesc=Où veux-tu retrouver le trainer ?
SelectTasksLabel2=Il sera dans le menu Démarrer. Tu peux aussi l'avoir sur le Bureau.
WizardReady=Prêt à installer
ReadyLabel1=Voici ce qui va être fait.
ReadyLabel2a=Clique sur Installer, ou sur Précédent pour changer quelque chose.
ReadyLabel2b=Clique sur Installer.
ReadyMemoTasks=Raccourcis :
PreparingDesc=L'installation de [name] se prépare.
InstallingLabel=[name] s'installe, patiente un instant.
FinishedHeadingLabel=C'est installé
FinishedLabel=[name] est installé.
FinishedLabelNoIcons=[name] est installé.
ClickFinish=Clique sur Terminer.
StopDownload=Arrêter le téléchargement ?
SetupAppRunningError=Le trainer est ouvert.%n%nFerme-le, puis clique sur OK pour continuer, ou sur Annuler pour quitter.
UninstallAppRunningError=Le trainer est ouvert.%n%nFerme-le, puis clique sur OK pour continuer, ou sur Annuler pour quitter.
ConfirmUninstall=Désinstaller %1 et retirer son mod du jeu ?%n%nTes réglages et tes copies de sauvegardes sont conservés.
UninstallStatusLabel=%1 est en cours de désinstallation.
UninstalledAll=%1 est désinstallé.
UninstalledMost=%1 est désinstallé.%n%nQuelques fichiers n'ont pas pu être supprimés. Tu peux les supprimer à la main.

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; RedLoader, gardé à la désinstallation : d'autres mods peuvent s'en servir (une question propose de le retirer).
Source: "{tmp}\Redloader.zip"; DestDir: "{code:GameDir}"; Flags: external extractarchive recursesubdirs createallsubdirs ignoreversion uninsneveruninstall; Check: UseRedLoader
; Le mod
Source: "{#SourceDir}\mod\{#Ident}.dll"; DestDir: "{code:GameDir}\Mods"; Flags: ignoreversion; Check: HasGame
Source: "{#SourceDir}\mod\manifest.json"; DestDir: "{code:GameDir}\Mods\{#Ident}"; Flags: ignoreversion; Check: HasGame

[InstallDelete]
; Restes d'une version précédente : tout est réinstallé juste après.
Type: filesandordirs; Name: "{app}\ui"; Check: IsUpgrade
Type: filesandordirs; Name: "{app}\mod"; Check: IsUpgrade
Type: filesandordirs; Name: "{app}\fr"; Check: IsUpgrade
Type: filesandordirs; Name: "{app}\licences"; Check: IsUpgrade
Type: filesandordirs; Name: "{app}\runtimes"; Check: IsUpgrade
Type: files; Name: "{app}\*.dll"; Check: IsUpgrade
Type: files; Name: "{app}\{#Ident}.*.json"; Check: IsUpgrade
; Le mod sous son ancien nom : les deux ne doivent pas être chargés ensemble.
Type: files; Name: "{code:GameDir}\Mods\{#OldIdent}.dll"; Check: HasGame
Type: files; Name: "{code:GameDir}\Mods\{#OldIdent}\manifest.json"; Check: HasGame
Type: dirifempty; Name: "{code:GameDir}\Mods\{#OldIdent}"; Check: HasGame
Type: files; Name: "{code:GameDir}\Mods_disabled\{#OldIdent}.dll"; Check: HasGame
Type: files; Name: "{code:GameDir}\Mods_disabled\{#OldIdent}\manifest.json"; Check: HasGame
Type: dirifempty; Name: "{code:GameDir}\Mods_disabled\{#OldIdent}"; Check: HasGame

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "Trainer pour Sons of the Forest"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "Trainer pour Sons of the Forest"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "{#RegKey}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "{#RegKey}"; ValueType: string; ValueName: "GameDir"; ValueData: "{code:GameDir}"; Flags: uninsdeletekey; Check: HasGame
Root: HKCU; Subkey: "{#RegKey}"; ValueType: string; ValueName: "RedLoader"; ValueData: "{#RedVersion}"; Flags: uninsdeletekey; Check: RedLoaderIsOurs

[Run]
Filename: "{tmp}\MicrosoftEdgeWebview2Setup.exe"; Parameters: "/silent /install"; StatusMsg: "Installation de Microsoft Edge WebView2…"; Check: UseWebView2
Filename: "{app}\{#AppExe}"; Description: "Ouvrir {#AppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Icônes et carte extraites du jeu, données d'affichage : recréées au besoin.
Type: filesandordirs; Name: "{localappdata}\{#Ident}"

[Code]
const
  NL = #13#10;
  GameExe = 'SonsOfTheForest.exe';
  GameFolder = 'Sons Of The Forest';
  RL_OK = 0;
  RL_MISSING = 1;
  RL_OLD = 2;

var
  GamePage: TWizardPage;
  GameEdit: TNewPathEdit;
  GameLabel, RedLabel: TNewStaticText;
  DownloadPage: TDownloadWizardPage;
  SteamPath: String;
  RedLoaderReady, RedLoaderFresh, WebView2Ready: Boolean;
  UninstGame: String;
  UninstRed: Boolean;

{ ── Recherche du jeu ─────────────────────────────────────────── }

function IsGameDir(D: String): Boolean;
begin
  Result := (D <> '') and FileExists(AddBackslash(D) + GameExe);
end;

function GetSteamPath(): String;
var
  S: String;
begin
  if SteamPath = '' then
  begin
    if RegQueryStringValue(HKCU, 'Software\Valve\Steam', 'SteamPath', S) then
      StringChangeEx(S, '/', '\', True)
    else if not RegQueryStringValue(HKLM, 'SOFTWARE\WOW6432Node\Valve\Steam', 'InstallPath', S) then
      S := ExpandConstant('{commonpf32}\Steam');
    SteamPath := S;
  end;
  Result := SteamPath;
end;

function GameIn(Lib: String): String;
begin
  Result := AddBackslash(Lib) + 'steamapps\common\' + GameFolder;
  if not IsGameDir(Result) then
    Result := '';
end;

{ Bibliothèque Steam principale, puis celles de libraryfolders.vdf. }
function SteamGame(): String;
var
  Lines: TArrayOfString;
  I, P: Integer;
  L: String;
begin
  Result := GameIn(GetSteamPath());
  if Result <> '' then Exit;
  if LoadStringsFromFile(AddBackslash(GetSteamPath()) + 'steamapps\libraryfolders.vdf', Lines) then
    for I := 0 to GetArrayLength(Lines) - 1 do
    begin
      L := Trim(Lines[I]);
      if Pos('"path"', L) = 1 then
      begin
        Delete(L, 1, 6);
        P := Pos('"', L);
        if P = 0 then Continue;
        Delete(L, 1, P);
        P := Pos('"', L);
        if P = 0 then Continue;
        L := Copy(L, 1, P - 1);
        StringChangeEx(L, '\\', '\', True);
        Result := GameIn(L);
        if Result <> '' then Exit;
      end;
    end;
end;

function FindGame(): String;
begin
  Result := RemoveBackslashUnlessRoot(ExpandConstant('{param:GAMEDIR|}'));
  if Result <> '' then Exit;
  if RegQueryStringValue(HKCU, '{#RegKey}', 'GameDir', Result) and IsGameDir(Result) then Exit;
  if RegQueryStringValue(HKCU, '{#OldRegKey}', 'GameDir', Result) and IsGameDir(Result) then Exit;
  Result := SteamGame();
end;

function GameDir(Param: String): String;
begin
  Result := RemoveBackslashUnlessRoot(Trim(GameEdit.Text));
end;

function HasGame(): Boolean;
begin
  Result := IsGameDir(GameDir(''));
end;

function IsGameRunning(): Boolean;
var
  Locator, Service, Procs: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Procs := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = ''' + GameExe + '''');
    Result := Procs.Count > 0;
  except
    Result := False;
  end;
end;

{ Attend que le jeu soit fermé. Faux si l'utilisateur annule. }
function WaitGameClosed(): Boolean;
begin
  Result := True;
  while IsGameRunning() do
    if SuppressibleMsgBox('Sons of the Forest est ouvert.' + NL + NL + 'Ferme le jeu, puis clique sur Réessayer.',
      mbInformation, MB_RETRYCANCEL, IDCANCEL) = IDCANCEL then
    begin
      Result := False;
      Exit;
    end;
end;

{ ── Ancien nom (SAM Trainer) ─────────────────────────────────── }

{ Son désinstallateur, vide s'il n'est pas installé. }
function OldUninstaller(): String;
begin
  if not RegQueryStringValue(HKCU, '{#OldUninstKey}', 'UninstallString', Result) then
    Result := '';
  Result := RemoveQuotes(Result);
  if not FileExists(Result) then
    Result := '';
end;

{ Remplace SAM Trainer : ce qui doit être gardé est repris, puis il est désinstallé sans question. }
procedure ReplaceOld();
var
  Exe, Before, After, S: String;
  Code, I: Integer;
begin
  { RedLoader ajouté par SAM Trainer : la désinstallation proposera toujours de le retirer. }
  if RegQueryStringValue(HKCU, '{#OldRegKey}', 'RedLoader', S) then
    RegWriteStringValue(HKCU, '{#RegKey}', 'RedLoader', S);
  { Son désinstallateur efface le cache d'icônes et la carte : on les déplace avant. }
  Before := ExpandConstant('{localappdata}\{#OldIdent}\cache');
  After := ExpandConstant('{localappdata}\{#Ident}\cache');
  if DirExists(Before) and not DirExists(After) and ForceDirectories(ExtractFileDir(After)) then
    RenameFile(Before, After);
  Exe := OldUninstaller();
  if Exe = '' then Exit;
  if Exec(Exe, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, Code) then
  begin
    Log(Format('Ancienne version désinstallée, code %d', [Code]));
    for I := 1 to 100 do
    begin
      if not FileExists(Exe) then Break;
      Sleep(100);
    end;
  end;
end;

{ ── RedLoader et WebView2 ────────────────────────────────────── }

function RedLoaderPresent(D: String): Boolean;
begin
  Result := FileExists(AddBackslash(D) + '_Redloader\net6\RedLoader.dll');
end;

{ Lit « version » dans _Redloader\info.json. }
function RedLoaderVersion(D: String): String;
var
  S: AnsiString;
  T, C: String;
  P: Integer;
begin
  Result := '';
  if not LoadStringFromFile(AddBackslash(D) + '_Redloader\info.json', S) then Exit;
  T := String(S);
  P := Pos('"version"', T);
  if P = 0 then Exit;
  for P := P + 9 to Length(T) do
  begin
    C := Copy(T, P, 1);
    if Pos(C, '0123456789') > 0 then
      Result := Result + C
    else if (C = '.') and (Result <> '') then
      Result := Result + C
    else if Result <> '' then
      Exit;
  end;
end;

function RedLoaderState(D: String): Integer;
var
  Got, Want: Int64;
begin
  Result := RL_OK;
  if not RedLoaderPresent(D) then
    Result := RL_MISSING
  else if StrToVersion(RedLoaderVersion(D), Got) and StrToVersion('{#RedVersion}', Want) and (ComparePackedVersion(Got, Want) < 0) then
    Result := RL_OLD;
end;

function RedLoaderText(D: String): String;
begin
  case RedLoaderState(D) of
    RL_MISSING: Result := 'RedLoader {#RedVersion} sera téléchargé et installé (37 Mo)';
    RL_OLD: Result := 'RedLoader ' + RedLoaderVersion(D) + ' sera mis à jour en {#RedVersion} (37 Mo)';
  else
    Result := Trim('RedLoader ' + RedLoaderVersion(D)) + ' est déjà installé';
  end;
end;

function UseRedLoader(): Boolean;
begin
  Result := RedLoaderReady;
end;

{ Vrai quand le dossier contient déjà une version installée du trainer. }
function IsUpgrade(): Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\{#AppExe}')) and FileExists(ExpandConstant('{app}\unins000.dat'));
end;

{ Vrai quand c'est nous qui l'avons ajouté : la désinstallation propose alors de le retirer. }
function RedLoaderIsOurs(): Boolean;
begin
  Result := RedLoaderReady and RedLoaderFresh;
end;

function UseWebView2(): Boolean;
begin
  Result := WebView2Ready;
end;

function WebView2Installed(): Boolean;
var
  V: String;
begin
  V := '';
  if not RegQueryStringValue(HKLM32, 'SOFTWARE\Microsoft\EdgeUpdate\Clients\{#WebGuid}', 'pv', V) or (V = '') or (V = '0.0.0.0') then
    if not RegQueryStringValue(HKCU, 'Software\Microsoft\EdgeUpdate\Clients\{#WebGuid}', 'pv', V) then
      V := '';
  Result := (V <> '') and (V <> '0.0.0.0');
end;

function Fetch(Url, Name, Sha256: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  DownloadPage.Clear;
  DownloadPage.Add(Url, Name, Sha256);
  DownloadPage.Show;
  try
    { Une connexion coupée en route ne doit pas arrêter l'installation. }
    for I := 1 to 3 do
    try
      DownloadPage.Download;
      Result := True;
      Break;
    except
      Log(Format('Téléchargement impossible (essai %d) : %s', [I, GetExceptionMessage]));
      if DownloadPage.AbortedByUser then Break;
    end;
  finally
    DownloadPage.Hide;
  end;
end;

{ IDYES : téléchargé. IDNO : on s'en passe. IDCANCEL : on reste sur la page. }
function FetchOrAsk(Url, Name, Sha256, What, Hint: String): Integer;
begin
  repeat
    if Fetch(Url, Name, Sha256) then
    begin
      Result := IDYES;
      Exit;
    end;
    Result := SuppressibleTaskDialogMsgBox(What + ' n''a pas pu être téléchargé', Hint,
      mbError, MB_YESNOCANCEL, ['Réessayer', 'Continuer sans ' + What], 0, IDNO);
  until Result <> IDYES;
end;

{ Télécharge ce qui manque. Faux pour rester sur la page. }
function DownloadMissing(): Boolean;
var
  State, Answer: Integer;
begin
  Result := True;
  RedLoaderReady := False;
  WebView2Ready := False;

  if HasGame() then
  begin
    State := RedLoaderState(GameDir(''));
    if State <> RL_OK then
    begin
      RedLoaderFresh := State = RL_MISSING;
      Answer := FetchOrAsk('{#RedUrl}', 'Redloader.zip', '{#RedSha256}', 'RedLoader',
        'Vérifie ta connexion et ton antivirus. Sans RedLoader, le trainer ne peut pas agir dans le jeu ; il a un bouton pour l''ajouter plus tard.');
      RedLoaderReady := Answer = IDYES;
      Result := Answer <> IDCANCEL;
      if not Result then Exit;
    end;
  end;

  if not WebView2Installed() then
  begin
    Answer := FetchOrAsk('{#WebUrl}', 'MicrosoftEdgeWebview2Setup.exe', '', 'WebView2',
      'Vérifie ta connexion et ton antivirus. Ce composant de Microsoft affiche le trainer, qui proposera sa page de téléchargement s''il manque.');
    WebView2Ready := Answer = IDYES;
    Result := Answer <> IDCANCEL;
  end;
end;

{ ── Pages ────────────────────────────────────────────────────── }

procedure UpdateGameState();
begin
  RedLabel.Caption := '';
  if GameDir('') = '' then
    GameLabel.Caption := 'Jeu introuvable. Indique son dossier, ou laisse vide pour le faire plus tard dans le trainer.'
  else if HasGame() then
  begin
    GameLabel.Caption := '✓  Jeu trouvé';
    if RedLoaderState(GameDir('')) = RL_OK then
      RedLabel.Caption := '✓  ' + RedLoaderText(GameDir(''))
    else
      RedLabel.Caption := '↓  ' + RedLoaderText(GameDir(''));
  end
  else
    GameLabel.Caption := '✗  ' + GameExe + ' n''est pas dans ce dossier.';
end;

procedure GameEditChange(Sender: TObject);
begin
  UpdateGameState();
end;

procedure BrowseClick(Sender: TObject);
var
  D: String;
begin
  D := GameDir('');
  if BrowseForFolder('Choisis le dossier qui contient ' + GameExe + '.', D, False) then
  begin
    { Le dossier parent convient aussi. }
    if not IsGameDir(D) and IsGameDir(AddBackslash(D) + GameFolder) then
      D := AddBackslash(D) + GameFolder;
    GameEdit.Text := D;
  end;
end;

function AddText(Page: TWizardPage; Top: Integer; S: String): TNewStaticText;
begin
  Result := TNewStaticText.Create(Page);
  Result.Parent := Page.Surface;
  Result.AutoSize := False;
  Result.WordWrap := True;
  Result.Top := Top;
  Result.Width := Page.SurfaceWidth;
  Result.Height := ScaleY(34);
  Result.Caption := S;
end;

procedure InitializeWizard();
var
  B: TNewButton;
begin
  GamePage := CreateCustomPage(wpWelcome, 'Dossier du jeu', 'Le mod du trainer se place dans Sons of the Forest.');
  AddText(GamePage, 0, 'Le jeu est cherché tout seul dans Steam. Si le dossier est bon, clique sur Suivant.');

  B := TNewButton.Create(GamePage);
  B.Parent := GamePage.Surface;
  B.Caption := 'Parcourir…';
  B.Width := ScaleX(90);
  B.Height := WizardForm.NextButton.Height;
  B.Left := GamePage.SurfaceWidth - B.Width;
  B.Top := ScaleY(42);
  B.OnClick := @BrowseClick;

  GameEdit := TNewPathEdit.Create(GamePage);
  GameEdit.Parent := GamePage.Surface;
  GameEdit.Left := 0;
  GameEdit.Top := B.Top + (B.Height - GameEdit.Height) div 2;
  GameEdit.Width := B.Left - ScaleX(8);

  GameLabel := AddText(GamePage, B.Top + B.Height + ScaleY(14), '');
  RedLabel := AddText(GamePage, GameLabel.Top + ScaleY(26), '');

  GameEdit.Text := FindGame();
  GameEdit.OnChange := @GameEditChange;
  UpdateGameState();

  DownloadPage := CreateDownloadPage('Téléchargement', 'Récupération de ce qui manque.', nil);
  DownloadPage.ShowBaseNameInsteadOfUrl := True;
end;

function CheckGamePage(): Boolean;
begin
  Result := True;
  if HasGame() then Exit;
  if GameDir('') = '' then
    Result := SuppressibleMsgBox('Sans le dossier du jeu, le mod ne sera pas installé. Tu pourras le faire plus tard depuis le trainer.' +
      NL + NL + 'Continuer ?', mbConfirmation, MB_YESNO, IDYES) = IDYES
  else
  begin
    SuppressibleMsgBox(GameExe + ' n''est pas dans ce dossier.' + NL + NL +
      'Pour le trouver dans Steam : clic droit sur le jeu > Gérer > Parcourir les fichiers locaux.', mbError, MB_OK, IDOK);
    Result := False;
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = GamePage.ID then
    Result := CheckGamePage()
  else if CurPageID = wpReady then
    Result := DownloadMissing();
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
begin
  Result := 'Trainer :' + NewLine + Space + WizardDirValue;
  if HasGame() then
    Result := Result + NewLine + NewLine + 'Mod du trainer :' + NewLine + Space + GameDir('') + '\Mods' +
      NewLine + NewLine + 'Chargeur de mods :' + NewLine + Space + RedLoaderText(GameDir(''))
  else
    Result := Result + NewLine + NewLine + 'Mod du trainer :' + NewLine + Space + 'à installer plus tard depuis le trainer';
  if OldUninstaller() <> '' then
    Result := Result + NewLine + NewLine + 'Ancienne version :' + NewLine + Space + 'SAM Trainer sera remplacé, tes réglages et tes copies sont repris';
  if not WebView2Installed() then
    Result := Result + NewLine + NewLine + 'Affichage :' + NewLine + Space + 'Microsoft Edge WebView2 sera installé';
  if MemoTasksInfo <> '' then
    Result := Result + NewLine + NewLine + MemoTasksInfo;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if HasGame() and not WaitGameClosed() then
    Result := 'Sons of the Forest est ouvert. Ferme le jeu, puis relance l''installation.'
  else
    ReplaceOld();
end;

function FinishedText(): String;
begin
  if not HasGame() then
    Result := 'Ouvre le trainer : il te demandera le dossier du jeu.'
  else
  begin
    Result := '1.  Ouvre le trainer et clique sur Lancer le jeu.' + NL +
      '2.  Charge une partie.' + NL +
      '3.  Appuie sur F8 pour afficher ou cacher le trainer.';
    if not RedLoaderPresent(GameDir('')) then
      Result := Result + NL + NL + 'Il manque encore RedLoader : le trainer a un bouton pour l''installer.'
    else if RedLoaderReady then
      Result := Result + NL + NL + 'RedLoader vient d''être installé : le premier lancement du jeu prend 1 à 3 minutes.';
  end;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = GamePage.ID then
  begin
    UpdateGameState();
    if HasGame() then
      WizardForm.ActiveControl := WizardForm.NextButton
    else
      WizardForm.ActiveControl := GameEdit;
  end
  else if CurPageID = wpFinished then
  begin
    WizardForm.FinishedLabel.Caption := FinishedText();
    WizardForm.RunList.Top := WizardForm.RunList.Top + WizardForm.AdjustLabelHeight(WizardForm.FinishedLabel) + ScaleY(10);
  end;
end;

{ ── Désinstallation ──────────────────────────────────────────── }

function InitializeUninstall(): Boolean;
begin
  Result := WaitGameClosed();
end;

{ Retire le mod, même s'il a été installé après coup depuis le trainer. }
procedure RemoveMod(D: String);
var
  Mods: String;
begin
  if not IsGameDir(D) then Exit;
  Mods := AddBackslash(D) + 'Mods\';
  DeleteFile(Mods + '{#Ident}.dll');
  DeleteFile(Mods + '{#Ident}\manifest.json');
  RemoveDir(Mods + '{#Ident}');
  DeleteFile(Mods + '{#OldIdent}.dll');
  DeleteFile(Mods + '{#OldIdent}\manifest.json');
  RemoveDir(Mods + '{#OldIdent}');
end;

function HasDll(D: String): Boolean;
var
  F: TFindRec;
begin
  Result := FindFirst(AddBackslash(D) + '*.dll', F);
  if Result then FindClose(F);
end;

procedure RemoveRedLoader(D: String);
begin
  if not IsGameDir(D) or not RedLoaderPresent(D) then Exit;
  if HasDll(AddBackslash(D) + 'Mods') or HasDll(AddBackslash(D) + 'Mods_disabled') then Exit;
  if SuppressibleMsgBox('RedLoader, le chargeur de mods, n''est plus utilisé par aucun mod.' + NL + NL +
    'Le retirer aussi du jeu ?', mbConfirmation, MB_YESNO, IDNO) <> IDYES then Exit;
  DelTree(AddBackslash(D) + '_Redloader', True, True, True);
  DeleteFile(AddBackslash(D) + 'version.dll');
  DeleteFile(AddBackslash(D) + 'doorstop_config.ini');
  RemoveDir(AddBackslash(D) + 'Mods');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    if not RegQueryStringValue(HKCU, '{#RegKey}', 'GameDir', UninstGame) then
      UninstGame := '';
    UninstRed := RegValueExists(HKCU, '{#RegKey}', 'RedLoader');
    RemoveMod(UninstGame);
    RemoveMod(SteamGame());
  end
  else if (CurUninstallStep = usPostUninstall) and UninstRed then
    RemoveRedLoader(UninstGame);
end;
