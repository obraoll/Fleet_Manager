# Arrête les instances Fleet Manager qui verrouillent bin\Debug\...\FleetManager.exe / .dll
# Usage : powershell -ExecutionPolicy Bypass -File tools\stop-fleetmanager.ps1

$ErrorActionPreference = 'SilentlyContinue'
Get-Process -Name 'FleetManager' | Stop-Process -Force
# Hôte dotnet qui aurait encore le dossier de sortie ouvert (rare)
Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" |
    Where-Object { $_.CommandLine -match 'FleetManager' } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force }

Write-Host 'OK : processus Fleet Manager / dotnet associés arrêtés (si présents).'
