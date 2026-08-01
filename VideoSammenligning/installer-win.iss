[Setup]
AppName=TronderTV Videosammenligning
AppVersion=1.0.0
AppPublisher=TronderTV
DefaultDirName={autopf}\TronderTV Videosammenligning
DefaultGroupName=TronderTV
OutputDir=dist
OutputBaseFilename=VideoSammenligning-Setup-Windows
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern

[Files]
Source: "bin\Release\net8.0\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\TronderTV Videosammenligning"; Filename: "{app}\VideoSammenligning.exe"
Name: "{group}\Avinstaller TronderTV Videosammenligning"; Filename: "{uninstallexe}"
Name: "{commondesktop}\TronderTV Videosammenligning"; Filename: "{app}\VideoSammenligning.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Opprett snarvei pa skrivebordet"; GroupDescription: "Snarveier:"

[Run]
Filename: "{app}\VideoSammenligning.exe"; Description: "Start TronderTV Videosammenligning"; Flags: nowait postinstall skipifsilent
