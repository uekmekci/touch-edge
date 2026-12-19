# Kenar.ico'yu üretir (16..256 px, her boy ayrı çizilir). Simgeyi değiştirmek için burayı düzenleyip çalıştır.
Add-Type -AssemblyName System.Drawing
function Yuvarlak([single]$x, [single]$y, [single]$g, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath; $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $g - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $g - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); $p
}
$boylar = 256, 64, 48, 32, 24, 16
$pngler = foreach ($s in $boylar) {
    $b = New-Object System.Drawing.Bitmap $s, $s
    $c = [System.Drawing.Graphics]::FromImage($b); $c.SmoothingMode = 'AntiAlias'; $c.PixelOffsetMode = 'HighQuality'
    $govde = Yuvarlak ($s * .04) ($s * .04) ($s * .92) ($s * .92) ($s * .22)
    $zemin = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(0, 0)), ([System.Drawing.PointF]::new(0, $s)), ([System.Drawing.Color]::FromArgb(48, 58, 54)), ([System.Drawing.Color]::FromArgb(12, 16, 15))
    $c.FillPath($zemin, $govde)
    $c.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(90, 255, 255, 255)), ([Math]::Max(1, $s / 64))), $govde)
    $x = $s * .70
    foreach ($k in @(@(.26, 40), @(.17, 70), @(.09, 255))) {     # dıştan içe: parıltı, parıltı, çizgi
        $kalem = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb($k[1], 70, 230, 170)), ($s * $k[0])
        $kalem.StartCap = 'Round'; $kalem.EndCap = 'Round'
        $c.DrawLine($kalem, $x, $s * .27, $x, $s * .73)
    }
    $r = $s * .105
    $c.FillEllipse([System.Drawing.Brushes]::White, $x - $r, $s * .40 - $r, 2 * $r, 2 * $r)
    $c.Dispose()
    $m = New-Object System.IO.MemoryStream; $b.Save($m, [System.Drawing.Imaging.ImageFormat]::Png); , $m.ToArray()
}
$f = [System.IO.File]::Create((Join-Path $PSScriptRoot 'TouchEdge.ico')); $w = New-Object System.IO.BinaryWriter $f
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$boylar.Count)
$konum = 6 + 16 * $boylar.Count
for ($i = 0; $i -lt $boylar.Count; $i++) {
    $w.Write([byte]($boylar[$i] % 256)); $w.Write([byte]($boylar[$i] % 256)); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngler[$i].Length); $w.Write([uint32]$konum)
    $konum += $pngler[$i].Length
}
foreach ($p in $pngler) { $w.Write($p) }
$w.Close()
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'obj\simge-onizleme.png'), $pngler[0])
