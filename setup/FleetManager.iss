[Setup]
AppName=FleetManager
AppVersion=1.0
DefaultDirName={autopf}\FleetManager
DefaultGroupName=FleetManager
OutputDir=output
OutputBaseFilename=FleetManagerSetup
Compression=lzma
SolidCompression=yes
LicenseFile=
InfoBeforeFile=
InfoAfterFile=
; Privilèges administrateur requis pour l'installation
PrivilegesRequired=admin

[Files]
; Votre application (tous les fichiers publiés)
Source: "publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

; Script SQLite pour référence (optionnel)
Source: "..\Database_SQLite_Schema.sql"; DestDir: "{app}\Database"; Flags: ignoreversion

[Run]
; Lancer l'application après l'installation
Filename: "{app}\FleetManager.exe"; Description: "Lancer FleetManager"; Flags: nowait postinstall skipifsilent

[Icons]
Name: "{group}\FleetManager"; Filename: "{app}\FleetManager.exe"
Name: "{commondesktop}\FleetManager"; Filename: "{app}\FleetManager.exe"
Name: "{group}\Désinstaller FleetManager"; Filename: "{uninstallexe}"

[UninstallDelete]
; Supprimer la base de données SQLite lors de la désinstallation (optionnel)
; Type: files; Name: "{userappdata}\FleetManager\fleet_manager.db"