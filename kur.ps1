# Kenar'ı bu kullanıcıya kurar: exe'yi kopyalar, Başlat menüsüne kısayol koyar, çalıştırır.
$ErrorActionPreference = 'Stop'
$hedef = Join-Path $env:LOCALAPPDATA 'Programs\Kenar'
Get-Process Kenar -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$hedef\*" } | Stop-Process -Force
Start-Sleep -Milliseconds 300
New-Item -ItemType Directory -Force $hedef | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'yayin\Kenar.exe') $hedef -Force
$k = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Kenar.lnk'))
$k.TargetPath = Join-Path $hedef 'Kenar.exe'
$k.Save()
Start-Process $k.TargetPath
Start-Sleep -Seconds 2
Get-Process Kenar | Select-Object Id, Path, Responding, @{n='MB';e={[int]($_.WorkingSet64/1MB)}} | Format-List
