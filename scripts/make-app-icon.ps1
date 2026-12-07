# 生成 report-engine 应用图标：品牌蓝圆角底 + 白色报表页 + 蓝色横线
# 输出 1024 PNG 母版 + 多帧 ICO（16/24/32/48/64/128 用未压缩 32bpp DIB，256 用 PNG）
param(
    [string]$OutDir = "D:\report-engine\ReportEngine.Designer.Wpf\Assets"
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

if (-not (Test-Path $OutDir)) { New-Item -ItemType Directory -Path $OutDir | Out-Null }

function New-Master {
    param([int]$Size)
    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $s = $Size / 1024.0

    # 圆角底（品牌蓝渐变）
    $r = 220 * $s
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc(0, 0, $d, $d, 180, 90)
    $path.AddArc($Size - $d, 0, $d, $d, 270, 90)
    $path.AddArc($Size - $d, $Size - $d, $d, $d, 0, 90)
    $path.AddArc(0, $Size - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $rect = New-Object System.Drawing.Rectangle(0, 0, $Size, $Size)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(255, 46, 134, 255), [System.Drawing.Color]::FromArgb(255, 14, 78, 190), 55)
    $g.FillPath($brush, $path)
    $brush.Dispose()

    # 白色报表页（带折角）
    $px = 250 * $s; $py = 190 * $s; $pw = 524 * $s; $ph = 644 * $s
    $fold = 130 * $s
    $page = New-Object System.Drawing.Drawing2D.GraphicsPath
    $page.AddLine($px, $py, $px + $pw - $fold, $py)
    $page.AddLine($px + $pw - $fold, $py, $px + $pw, $py + $fold)
    $page.AddLine($px + $pw, $py + $fold, $px + $pw, $py + $ph)
    $page.AddLine($px + $pw, $py + $ph, $px, $py + $ph)
    $page.AddLine($px, $py + $ph, $px, $py)
    $page.CloseFigure()
    $g.FillPath([System.Drawing.Brushes]::White, $page)

    # 折角
    $corner = New-Object System.Drawing.Drawing2D.GraphicsPath
    $corner.AddLine($px + $pw - $fold, $py, $px + $pw - $fold, $py + $fold)
    $corner.AddLine($px + $pw - $fold, $py + $fold, $px + $pw, $py + $fold)
    $corner.CloseFigure()
    $cornerBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 190, 216, 255))
    $g.FillPath($cornerBrush, $corner)
    $cornerBrush.Dispose()

    # 蓝色标题条 + 三条数据线（32px 下仍可辨的粗笔画）
    $ink = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 24, 92, 214))
    $x0 = $px + (60 * $s)
    $g.FillRectangle($ink, $x0, ($py + (90 * $s)), (250 * $s), (78 * $s))
    $y1 = $py + (260 * $s); $y2 = $py + (380 * $s); $y3 = $py + (500 * $s)
    $w1 = 404 * $s; $w2 = 404 * $s; $w3 = 260 * $s
    $g.FillRectangle($ink, $x0, $y1, $w1, (62 * $s))
    $g.FillRectangle($ink, $x0, $y2, $w2, (62 * $s))
    $g.FillRectangle($ink, $x0, $y3, $w3, (62 * $s))
    $ink.Dispose()

    $g.Dispose()
    return $bmp
}

function New-Frame {
    param([System.Drawing.Bitmap]$Master, [int]$Size)
    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.DrawImage($Master, (New-Object System.Drawing.Rectangle(0, 0, $Size, $Size)))
    $g.Dispose()
    return $bmp
}

function Get-DibBytes {
    param([System.Drawing.Bitmap]$Bmp)
    $w = $Bmp.Width; $h = $Bmp.Height
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    # BITMAPINFOHEADER（高度 = 2h：XOR + AND 掩码）
    $bw.Write([uint32]40); $bw.Write([int32]$w); $bw.Write([int32]($h * 2))
    $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]0)
    $bw.Write([uint32]($w * $h * 4)); $bw.Write([int32]0); $bw.Write([int32]0)
    $bw.Write([uint32]0); $bw.Write([uint32]0)
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $data = $Bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $stride = $data.Stride
    $raw = New-Object byte[] ($stride * $h)
    [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $raw, 0, $raw.Length)
    $Bmp.UnlockBits($data)
    for ($y = $h - 1; $y -ge 0; $y--) {
        $bw.Write($raw, $y * $stride, $w * 4)
    }
    # AND 掩码（全 0，alpha 由 32bpp 提供），每行 4 字节对齐
    $maskRow = [int]([Math]::Ceiling($w / 8.0))
    $maskRow = [int]([Math]::Ceiling($maskRow / 4.0) * 4)
    $mask = New-Object byte[] ($maskRow * $h)
    $bw.Write($mask, 0, $mask.Length)
    $bw.Flush()
    $bytes = $ms.ToArray()
    $bw.Dispose(); $ms.Dispose()
    return $bytes
}

$master = New-Master -Size 1024
$masterPng = Join-Path $env:TEMP "report-engine-1024.png"
$master.Save($masterPng, [System.Drawing.Imaging.ImageFormat]::Png)

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = @()
foreach ($sz in $sizes) {
    $f = New-Frame -Master $master -Size $sz
    if ($sz -eq 256) {
        $ms = New-Object System.IO.MemoryStream
        $f.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $frames += [pscustomobject]@{ Size = $sz; Data = $ms.ToArray(); Png = $true }
        $ms.Dispose()
    } else {
        $frames += [pscustomobject]@{ Size = $sz; Data = (Get-DibBytes -Bmp $f); Png = $false }
    }
    $f.Dispose()
}

$icoPath = Join-Path $OutDir "report-engine.ico"
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($fr in $frames) {
    $dim = if ($fr.Size -ge 256) { 0 } else { $fr.Size }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim)
    $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$fr.Data.Length); $bw.Write([uint32]$offset)
    $offset += $fr.Data.Length
}
foreach ($fr in $frames) { $bw.Write($fr.Data, 0, $fr.Data.Length) }
$bw.Flush(); $bw.Close(); $fs.Close()
$master.Dispose()

"ICO: $icoPath ($((Get-Item $icoPath).Length) bytes)"
"PNG: $masterPng"
