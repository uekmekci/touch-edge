# Touch Edge'in bellek kullanımını ölçer: arka planda açılış, ayarlar penceresi, program seçici, pencere kapandıktan sonra.
# Seçiciyi açmak için sol üst köşeye "Program veya bağlantı aç" seçilir; ayar dosyası önce yedeklenir, sonda geri konur.
# Kullanım: powershell -File bellek.ps1 [exe yolu]   (varsayılan: yayin\TouchEdge.exe)
param([string]$Exe = (Join-Path $PSScriptRoot 'yayin\TouchEdge.exe'))
Add-Type -Namespace B -Name U -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool PostMessage(System.IntPtr h, int m, System.IntPtr w, System.IntPtr l);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool GetClientRect(System.IntPtr h, out RECT r);
[DllImport("user32.dll")] public static extern bool ClientToScreen(System.IntPtr h, ref POINT p);
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h);
[DllImport("user32.dll")] public static extern void mouse_event(int f, int dx, int dy, int d, System.IntPtr e);
public struct RECT { public int L, T, R, B; }
public struct POINT { public int X, Y; }
'@
[void][B.U]::SetProcessDPIAware()
function Olc($ad) {
    $p = Get-Process TouchEdge -ErrorAction Stop | Select-Object -First 1
    $p.Refresh()
    '{0,-28} calisma kumesi {1,4} MB   ozel {2,4} MB' -f $ad, [int]($p.WorkingSet64 / 1MB), [int]($p.PrivateMemorySize64 / 1MB)
}
function Tikla($h, $x, $y) {   # x, y: pencerenin 96 dpi ölçüsündeki konumu (Ayarlar.cs'teki koordinatlar)
    $r = New-Object B.U+RECT; [void][B.U]::GetClientRect($h, [ref]$r); $o = $r.R / 800
    $pt = New-Object B.U+POINT; $pt.X = [int]($x * $o); $pt.Y = [int]($y * $o); [void][B.U]::ClientToScreen($h, [ref]$pt)
    [void][B.U]::SetForegroundWindow($h); Start-Sleep -Milliseconds 300
    [void][B.U]::SetCursorPos($pt.X, $pt.Y); [B.U]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); [B.U]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 500
}
$ayar = Join-Path $env:APPDATA 'TouchEdge\ayar.json'
$yedek = "$ayar.olcum-yedegi"
Copy-Item $ayar $yedek -Force
try {
    Get-Process TouchEdge -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep 1
    Start-Process $Exe '--arka'; Start-Sleep 6; Olc 'arka planda (pencere yok)'
    Start-Process $Exe; Start-Sleep 4; Olc 'ayarlar penceresi acik'
    $h = (Get-Process TouchEdge | Select-Object -First 1).MainWindowHandle
    Tikla $h 95 73                       # sol üst köşe
    Tikla $h 600 (104 + 5 * 38 + 17)     # "Program veya bağlantı aç": hedef boş olduğu için seçici açılır
    Start-Sleep 4; Olc 'program secici acik'
    [void][B.U]::PostMessage($h, 0x10, [IntPtr]::Zero, [IntPtr]::Zero)   # WM_CLOSE
    Start-Sleep 5; Olc 'pencere kapandiktan sonra'
    Start-Sleep 10; Olc '15 sn sonra'
}
finally {
    Get-Process TouchEdge -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep 1
    Move-Item $yedek $ayar -Force
    Start-Process $Exe '--arka'     # ölçümden önce çalıştığı gibi arka planda bırak
}
