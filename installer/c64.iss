#ifndef AppVersion
  #error AppVersion is required
#endif
[Setup]
AppId={{9C21CEFC-46F6-4813-A921-E1CFD76B6706}
AppName=Sigma C64
AppVersion={#AppVersion}
AppPublisher=fukuyori
DefaultDirName={localappdata}\Programs\SigmaC64
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist\installer
OutputBaseFilename=c64-{#AppVersion}-setup
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\c64.exe
#ifdef EnableSigning
SignTool=c64
SignedUninstaller=yes
#endif
[Files]
Source: "..\dist\release\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Dirs]
Name: "{localappdata}\SigmaC64"
Name: "{localappdata}\SigmaC64\roms"
[Icons]
Name: "{group}\Sigma C64 - Manual"; Filename: "{app}\README.md"; WorkingDir: "{localappdata}\SigmaC64"
[UninstallDelete]
; User ROMs, programs and screen dumps are deliberately retained.
