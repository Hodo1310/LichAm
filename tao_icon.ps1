# Vẽ icon chương trình src\app.ico: tấm lịch bo góc, trăng lưỡi liềm và chữ "Âm lịch" nhỏ.
# Vẽ bản lớn rồi thu nhỏ cho từng cỡ để nét mịn. Cỡ dưới 48 bỏ chữ, chỉ giữ hình trăng cho rõ.
# Chạy: powershell -ExecutionPolicy Bypass -File tao_icon.ps1 [-Kieu A|B|C] [-Xem <file png xem thử>] [-KhongGhi]
param([string]$Kieu = 'A', [string]$Xem, [switch]$KhongGhi)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ico = Join-Path $PSScriptRoot 'src\app.ico'

function Mau($hex, $a = 255) { $c = [Drawing.ColorTranslator]::FromHtml($hex); [Drawing.Color]::FromArgb($a, $c) }
function Diem([float]$x, [float]$y) { New-Object Drawing.PointF $x, $y }

function BoGoc([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); $p
}

function HinhTron([float]$cx, [float]$cy, [float]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $p.AddEllipse($cx - $r, $cy - $r, 2 * $r, 2 * $r); $p
}

# Bảng màu từng kiểu: nền trên, nền dưới, dải đầu lịch (rỗng là không có), trăng, chữ
$BANG_MAU = @{
    A = @{ Nen1 = '#FFFFFF'; Nen2 = '#F1F1F4'; Dai1 = '#FF6B6B'; Dai2 = '#E0435A'; Trang1 = '#FF8A7A'; Trang2 = '#E0435A'; Chu = '#4A4A55'; Vien = '#00000018' }
    B = @{ Nen1 = '#FFB199'; Nen2 = '#FF6F91'; Dai1 = '';        Dai2 = '';        Trang1 = '#FFFFFF'; Trang2 = '#FFE9EF'; Chu = '#FFFFFF'; Vien = '' }
    C = @{ Nen1 = '#2B3A67'; Nen2 = '#141B33'; Dai1 = '';        Dai2 = '';        Trang1 = '#FFE7A3'; Trang2 = '#F5B942'; Chu = '#E9ECF5'; Vien = '' }
}

function VeBanLon([int]$N, [hashtable]$k, [bool]$coChu) {
    $bmp = New-Object Drawing.Bitmap $N, $N
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAlias'; $g.Clear([Drawing.Color]::Transparent)

    $le = $N * 0.04; $w = $N - 2 * $le
    $nen = BoGoc $le $le $w $w ($w * 0.22)
    # Bóng đổ rất nhẹ dưới tấm lịch
    foreach ($i in 1..5) {
        $b = BoGoc $le ($le + $N * 0.004 * $i) $w $w ($w * 0.22)
        $g.FillPath((New-Object Drawing.SolidBrush (Mau '#000000' 6)), $b)
    }
    $g.FillPath((New-Object Drawing.Drawing2D.LinearGradientBrush ((Diem 0 0), (Diem 0 $N), (Mau $k.Nen1), (Mau $k.Nen2))), $nen)

    $giua = 0.5
    if ($k.Dai1) {
        # Dải màu đầu tấm lịch và hai khoen
        $g.SetClip($nen)
        $g.FillRectangle((New-Object Drawing.Drawing2D.LinearGradientBrush ((Diem 0 0), (Diem $N 0), (Mau $k.Dai1), (Mau $k.Dai2))), 0, 0, $N, $N * 0.27)
        $g.ResetClip()
        foreach ($x in 0.33, 0.67) {
            $g.FillPath((New-Object Drawing.SolidBrush (Mau '#FFFFFF' 235)), (BoGoc ($N * ($x - 0.025)) ($N * 0.085) ($N * 0.05) ($N * 0.10) ($N * 0.025)))
        }
        $giua = 0.60
    }
    if ($k.Vien) {
        $c = [Drawing.ColorTranslator]::FromHtml('#' + $k.Vien.Substring(1, 6)); $a = [Convert]::ToInt32($k.Vien.Substring(7, 2), 16)
        $g.DrawPath((New-Object Drawing.Pen ([Drawing.Color]::FromArgb($a, $c)), ($N * 0.006)), $nen)
    }

    # Trăng lưỡi liềm thon: hình tròn trừ hình tròn lệch lên góc phải
    if ($coChu) { $cy = $N * ($giua - 0.07); $R = $N * ($(if ($k.Dai1) { 0.17 } else { 0.21 })) }
    else        { $cy = $N * $giua;          $R = $N * ($(if ($k.Dai1) { 0.24 } else { 0.30 })) }
    $cx = $N * 0.5 - $R * 0.12
    $trang = New-Object Drawing.Region (HinhTron $cx $cy $R)
    $trang.Exclude((HinhTron ($cx + $R * 0.42) ($cy - $R * 0.30) ($R * 0.86)))
    $g.FillRegion((New-Object Drawing.Drawing2D.LinearGradientBrush ((Diem ($cx - $R) ($cy - $R)), (Diem ($cx + $R) ($cy + $R)), (Mau $k.Trang1), (Mau $k.Trang2))), $trang)
    # Ngôi sao nhỏ trong lòng trăng
    $g.FillPath((New-Object Drawing.SolidBrush (Mau $k.Trang2 210)), (HinhTron ($cx + $R * 0.62) ($cy - $R * 0.05) ($R * 0.09)))

    if ($coChu) {
        $f = New-Object Drawing.Font 'Segoe UI', ([float]($N * 0.105)), ([Drawing.GraphicsUnit]::Pixel)
        $sf = New-Object Drawing.StringFormat; $sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
        $y = $(if ($k.Dai1) { $N * 0.83 } else { $N * 0.78 })
        $g.DrawString("$([char]0x00C2)m l$([char]0x1ECB)ch", $f, (New-Object Drawing.SolidBrush (Mau $k.Chu)), (New-Object Drawing.RectangleF 0, ($y - $N * 0.1), $N, ($N * 0.2)), $sf)
    }
    $g.Dispose(); $bmp
}

function ThuNho($nguon, [int]$n) {
    $bmp = New-Object Drawing.Bitmap $n, $n
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingQuality = 'HighQuality'
    $att = New-Object Drawing.Imaging.ImageAttributes; $att.SetWrapMode('TileFlipXY')
    $g.DrawImage($nguon, (New-Object Drawing.Rectangle 0, 0, $n, $n), 0, 0, $nguon.Width, $nguon.Height, 'Pixel', $att)
    $g.Dispose(); $bmp
}

function TaoAnh([hashtable]$k) {
    $coChu = VeBanLon 1024 $k $true
    $khongChu = VeBanLon 1024 $k $false
    $anh = @{}
    foreach ($n in 256, 128, 64, 48, 40, 32, 24, 20, 16) { $anh[$n] = ThuNho ($(if ($n -ge 48) { $coChu } else { $khongChu })) $n }
    $anh
}

function GhiIco($anh) {
    $sizes = @($anh.Keys | Sort-Object)
    $frames = foreach ($n in $sizes) { $ms = New-Object IO.MemoryStream; $anh[$n].Save($ms, [Drawing.Imaging.ImageFormat]::Png); , $ms.ToArray() }
    $out = New-Object IO.MemoryStream
    $bw = New-Object IO.BinaryWriter $out
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $n = $sizes[$i]; $d = $frames[$i]
        $bw.Write([byte]($n % 256)); $bw.Write([byte]($n % 256)); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$d.Length); $bw.Write([uint32]$offset)
        $offset += $d.Length
    }
    foreach ($d in $frames) { $bw.Write($d) }
    [IO.File]::WriteAllBytes($ico, $out.ToArray())
    Write-Host "Đã tạo $ico"
}

$cacKieu = $(if ($Xem -and $Kieu -eq '*') { 'A', 'B', 'C' } else { , $Kieu })
$bo = [ordered]@{}
foreach ($t in $cacKieu) { $bo[$t] = TaoAnh $BANG_MAU[$t] }
if (-not $KhongGhi -and $Kieu -ne '*') { GhiIco $bo[$Kieu] }

if ($Xem) {
    # Ảnh xem thử: mỗi kiểu một hàng, nền sáng bên trái, nền tối bên phải
    $W = 1240; $hang = 260
    $v = New-Object Drawing.Bitmap $W, ($hang * $bo.Count)
    $g = [Drawing.Graphics]::FromImage($v); $g.TextRenderingHint = 'AntiAlias'
    $fNhan = New-Object Drawing.Font 'Segoe UI Semibold', 22, ([Drawing.GraphicsUnit]::Pixel)
    $i = 0
    foreach ($t in $bo.Keys) {
        $y0 = $i * $hang; $anh = $bo[$t]
        foreach ($nen in 0, 1) {
            $x0 = $nen * $W / 2
            $g.FillRectangle((New-Object Drawing.SolidBrush (Mau ($(if ($nen) { '#202020' } else { '#F3F3F3' })))), $x0, $y0, $W / 2, $hang)
            $g.DrawString("M$([char]0x1EAB)u $t", $fNhan, (New-Object Drawing.SolidBrush (Mau ($(if ($nen) { '#BBBBBB' } else { '#666666' })))), $x0 + 12, $y0 + 8)
            $g.DrawImage($anh[256].Clone(), $x0 + 20, $y0 + 40, 200, 200)
            $x = $x0 + 240
            foreach ($n in 64, 48, 32, 24, 16) { $g.DrawImage($anh[$n], [int]$x, [int]($y0 + 140 - $n / 2), $n, $n); $x += $n + 22 }
        }
        $i++
    }
    $g.Dispose(); $v.Save($Xem, [Drawing.Imaging.ImageFormat]::Png)
    Write-Host "Ảnh xem thử: $Xem"
}
