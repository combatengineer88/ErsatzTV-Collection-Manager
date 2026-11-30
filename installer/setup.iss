[Setup]
AppId=ErsatzTVCollectionManager
AppName=ErsatzTV Collection Manager
AppVersion=1.1.0
DefaultDirName={localappdata}\Programs\ErsatzTV Collection Manager
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=ErsatzTVCollectionManager-Setup
Compression=lzma2
SolidCompression=yes
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\ErsatzTV Collection Manager"; Filename: "{app}\ErsatzTVCollectionManager.exe"
[Run]
Filename: "{app}\ErsatzTVCollectionManager.exe"; Description: "Launch application"; Flags: nowait postinstall skipifsilent
