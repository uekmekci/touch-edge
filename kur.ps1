# Touch Edge'i bu kullanıcıya kurar: exe'yi kopyalar, Başlat menüsüne ve masaüstüne kısayol koyar, çalıştırır.
# Programın eski adı Kenar'dı; eski kurulum varsa kaldırılır.
$ErrorActionPreference = 'Stop'
$hedef = Join-Path $env:LOCALAPPDATA 'Programs\TouchEdge'
$calistir = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
Get-Process TouchEdge, Kenar -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
$baslangictaydi = $null -ne (Get-ItemProperty $calistir).Kenar
Remove-ItemProperty $calistir -Name Kenar -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:LOCALAPPDATA 'Programs\Kenar') -Recurse -Force -ErrorAction SilentlyContinue
$kisayollar = (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'), [Environment]::GetFolderPath('Desktop')
$kisayollar | ForEach-Object { Remove-Item (Join-Path $_ 'Kenar.lnk') -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Force $hedef | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'yayin\TouchEdge.exe') $hedef -Force
$exe = Join-Path $hedef 'TouchEdge.exe'
$kabuk = New-Object -ComObject WScript.Shell
$kisayollar | ForEach-Object { $k = $kabuk.CreateShortcut((Join-Path $_ 'Touch Edge.lnk')); $k.TargetPath = $exe; $k.Save() }
if ($baslangictaydi) { Set-ItemProperty $calistir -Name TouchEdge -Value "`"$exe`" --arka" }
Start-Process $exe
Start-Sleep -Seconds 3
Get-Process TouchEdge | Select-Object Id, Path, Responding | Format-List
(Get-ItemProperty $calistir).TouchEdge
