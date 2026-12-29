#ifndef AppVersion
  #error AppVersion must be supplied by build-installer.ps1
#endif
#ifndef PayloadRoot
  #error PayloadRoot must be supplied by build-installer.ps1
#endif
; The FFmpeg build shared by installed Warm Butter apps. Keep in step with SharedFfmpegBuild in src\MediaTools.cs.
#define FfmpegBuild "9.0.2-btbn-2026-10-27"
#define SharedFfmpegKey "Software\WarmButter\SharedFiles\FFmpeg\" + FfmpegBuild
#ifndef FfmpegRoot
  #error FfmpegRoot must be supplied by build-installer.ps1
#endif
[Setup]
AppId={{B3A7C1E4-5D92-4F68-8E1A-2C6D90F7A354}
AppName=FrameGrabber
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
AppPublisher=Warm Butter Design
AppUpdatesURL=https://github.com/dgoldwas/FrameGrabber/releases
DefaultDirName={autopf}\WarmButter\FrameGrabber
UsePreviousAppDir=no
DefaultGroupName=WarmButter
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts
OutputBaseFilename=FrameGrabber-{#AppVersion}-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\assets\FrameGrabber.ico
UninstallDisplayIcon={app}\FrameGrabber.exe
CloseApplications=yes

[InstallDelete]
; Releases before the WarmButter folder installed to Program Files\FrameGrabber. Remove that copy when upgrading.
Type: filesandordirs; Name: "{autopf}\FrameGrabber"
; FFmpeg now comes from the shared _Common folder below. Earlier releases suggested putting a copy beside
; FrameGrabber.exe; remove it so the app folder holds no FFmpeg of its own.
Type: files; Name: "{app}\ffmpeg.exe"
Type: files; Name: "{app}\ffprobe.exe"
; Earlier releases put the Start Menu shortcut directly in Programs; it now lives in the WarmButter folder.
Type: files; Name: "{autoprograms}\FrameGrabber.lnk"

[Files]
; FrameGrabber.exe is a framework-dependent single-file exe that runs on the .NET 8 Desktop Runtime in
; C:\Program Files\dotnet, which [Code] below installs first when it is missing. Earlier versions installed a
; self-contained single-file exe with the same name, so an upgrade leaves nothing else behind in {app}.
Source: "{#PayloadRoot}\FrameGrabber.exe"; DestDir: "{app}"; Flags: ignoreversion
; Shared with other Warm Butter apps. Windows counts the apps using each file (SharedDLLs); the last uninstall removes it.
Source: "{#FfmpegRoot}\*"; DestDir: "{autopf}\WarmButter\_Common\FFmpeg\{#FfmpegBuild}"; Flags: sharedfile uninsnosharedfileprompt; Check: CountSharedFfmpeg


[Registry]
; Marks that FrameGrabber is already counted among the apps using this FFmpeg build (see CountSharedFfmpeg).
Root: HKLM64; Subkey: "{#SharedFfmpegKey}"; ValueType: dword; ValueName: "FrameGrabber"; ValueData: 1; Flags: uninsdeletevalue uninsdeletekeyifempty

[UninstallDelete]
Type: dirifempty; Name: "{autopf}\WarmButter\_Common\FFmpeg\{#FfmpegBuild}"
Type: dirifempty; Name: "{autopf}\WarmButter\_Common\FFmpeg"
Type: dirifempty; Name: "{autopf}\WarmButter\_Common"
; Shared with other Warm Butter apps. Setup only removes a folder it created itself, and another app may have created this one.
Type: dirifempty; Name: "{autoprograms}\WarmButter"

[Icons]
Name: "{autoprograms}\WarmButter\FrameGrabber"; Filename: "{app}\FrameGrabber.exe"
Name: "{autodesktop}\FrameGrabber"; Filename: "{app}\FrameGrabber.exe"; Tasks: desktopicon

[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\FrameGrabber.exe"; Description: "Launch FrameGrabber"; Flags: nowait postinstall skipifsilent

[Code]
// Windows counts the apps using each shared file, but Inno Setup adds one on every install, so reinstalls and
// updates would inflate the count and the last uninstall would leave FFmpeg behind. Install (and count) the shared
// files only the first time FrameGrabber installs this build, or if they have gone missing. Later installs append to the
// same uninstall log, which keeps that first count, so uninstalling still subtracts exactly one.
function CountSharedFfmpeg: Boolean;
begin
  Result := not RegValueExists(HKLM64, '{#SharedFfmpegKey}', 'FrameGrabber')
    or not FileExists(ExpandConstant('{autopf}\WarmButter\_Common\FFmpeg\{#FfmpegBuild}\ffmpeg.exe'));
end;

// The Microsoft .NET 8 Desktop Runtime, shared by every installed Warm Butter .NET app.
// This section is the same in each of their installers.
const
  DotNetRuntimeUrl = 'https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe';
  DotNetRuntimeFile = 'windowsdesktop-runtime-8-win-x64.exe';
  DotNetRuntimeHelp = 'https://dotnet.microsoft.com/download/dotnet/8.0';

var
  DotNetProgressPage: TOutputProgressWizardPage;

function IsDotNetDesktopRuntime8Installed: Boolean;
var
  FindRec: TFindRec;
begin
  Result := False;
  if FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\8.*'), FindRec) then
  begin
    try
      repeat
        if FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0 then
        begin
          Result := True;
          Break;
        end;
      until not FindNext(FindRec);
    finally
      FindClose(FindRec);
    end;
  end;
end;

function OnDownloadProgress(const Url, FileName: String; const Progress, ProgressMax: Int64): Boolean;
begin
  if (DotNetProgressPage <> nil) and (ProgressMax > 0) then
    DotNetProgressPage.SetProgress(Integer(Progress div 1024), Integer(ProgressMax div 1024));
  Result := True;
end;

procedure InitializeWizard;
begin
  DotNetProgressPage := CreateOutputProgressPage('Installing the Microsoft .NET 8 Desktop Runtime',
    'FrameGrabber needs it to run. It is shared with other apps and installed once.');
end;

function DotNetRuntimeMissingMessage(const Reason: String): String;
begin
  Result := 'FrameGrabber needs the Microsoft .NET 8 Desktop Runtime, which could not be installed (' + Reason + '). ' +
    'Download it from ' + DotNetRuntimeHelp + ' (".NET Desktop Runtime", Windows x64), install it, then run this Setup again.';
end;

function InstallDotNetDesktopRuntime8(var NeedsRestart: Boolean): String;
var
  Installer: String;
  ResultCode: Integer;
begin
  Result := '';
  try
    DownloadTemporaryFile(DotNetRuntimeUrl, DotNetRuntimeFile, '', @OnDownloadProgress);
  except
    Result := DotNetRuntimeMissingMessage('the download failed: ' + GetExceptionMessage);
  end;
  if Result <> '' then Exit;
  Installer := ExpandConstant('{tmp}\' + DotNetRuntimeFile);
  DotNetProgressPage.SetText('Installing the .NET 8 Desktop Runtime...', '');
  DotNetProgressPage.SetProgress(0, 0);
  if not Exec(Installer, '/install /quiet /norestart', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Result := DotNetRuntimeMissingMessage('its installer could not be started: ' + SysErrorMessage(ResultCode))
  // 1638: a newer 8.x is already installed. 3010: installed, but Windows needs a restart to finish.
  else if ResultCode = 3010 then
    NeedsRestart := True
  else if (ResultCode <> 0) and (ResultCode <> 1638) then
    Result := DotNetRuntimeMissingMessage('its installer exited with code ' + IntToStr(ResultCode));
  if (Result = '') and not IsDotNetDesktopRuntime8Installed then
    Result := DotNetRuntimeMissingMessage('it is still missing after its installer finished');
end;

// Runs before any file is installed. A non-empty result stops Setup with that message, so FrameGrabber is never
// installed without a runtime to start it. Works in /SILENT and /VERYSILENT too (the self-updater uses /SILENT).
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if IsDotNetDesktopRuntime8Installed then Exit;
  DotNetProgressPage.SetText('Downloading the .NET 8 Desktop Runtime from Microsoft...', '');
  DotNetProgressPage.SetProgress(0, 0);
  DotNetProgressPage.Show;
  try
    Result := InstallDotNetDesktopRuntime8(NeedsRestart);
  finally
    DotNetProgressPage.Hide;
  end;
end;
