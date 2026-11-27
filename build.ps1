# Biên dịch VN_LichAm.exe bằng csc.exe có sẵn trong .NET Framework 4 của Windows.
# Chạy: powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$goc = $PSScriptRoot
$src = Join-Path $goc 'src'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$gac = "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL"
$ico = Join-Path $src 'app.ico'

if (-not (Test-Path $ico)) {
    # Tạo icon chương trình (tờ lịch có chữ "Âm") gồm nhiều cỡ, ghi dạng PNG trong file .ico
    Add-Type -AssemblyName System.Drawing
    $sizes = 16, 24, 32, 48, 64, 256
    $frames = foreach ($n in $sizes) {
        $bmp = New-Object Drawing.Bitmap $n, $n
        $g = [Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
        $r = [float]($n * 0.18)
        $path = New-Object Drawing.Drawing2D.GraphicsPath
        $w = [float]($n - 1)
        $path.AddArc(0, 0, $r * 2, $r * 2, 180, 90); $path.AddArc($w - $r * 2, 0, $r * 2, $r * 2, 270, 90)
        $path.AddArc($w - $r * 2, $w - $r * 2, $r * 2, $r * 2, 0, 90); $path.AddArc(0, $w - $r * 2, $r * 2, $r * 2, 90, 90)
        $path.CloseFigure()
        $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::White)), $path)
        $g.SetClip($path)
        $g.FillRectangle((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(200, 45, 35))), 0, 0, $n, [int]($n * 0.32))
        $g.ResetClip()
        $g.DrawPath((New-Object Drawing.Pen ([Drawing.Color]::FromArgb(150, 30, 25)), ([float][Math]::Max(1, $n / 32))), $path)
        $f = New-Object Drawing.Font 'Segoe UI Semibold', ([float]($n * 0.42)), ([Drawing.GraphicsUnit]::Pixel)
        $sf = New-Object Drawing.StringFormat; $sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
        $rect = New-Object Drawing.RectangleF 0, ([float]($n * 0.30)), ([float]$n), ([float]($n * 0.70))
        $g.DrawString([string][char]0x00C2 + 'm', $f, (New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(40, 40, 40))), $rect, $sf)
        $g.Dispose()
        $ms = New-Object IO.MemoryStream
        $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
        , $ms.ToArray()
    }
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
}

$exe = Join-Path $goc 'VN_LichAm.exe'
$files = Get-ChildItem $src -Filter *.cs | ForEach-Object FullName
& $csc /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 `
    "/out:$exe" "/win32icon:$ico" "/win32manifest:$src\app.manifest" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    "/r:$gac\UIAutomationClient\v4.0_4.0.0.0__31bf3856ad364e35\UIAutomationClient.dll" `
    "/r:$gac\UIAutomationTypes\v4.0_4.0.0.0__31bf3856ad364e35\UIAutomationTypes.dll" `
    "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" `
    $files
if ($LASTEXITCODE -ne 0) { throw 'Biên dịch lỗi' }
Write-Host "Đã tạo $exe"
