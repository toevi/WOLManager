# Draws the WOL Manager icon: a monitor with a green power symbol on a blue tile ("wake a computer").
# Replaces the old ico.ico, which was an unlicensed stock preview with a watermark.
# Small sizes (under 32 px) drop the monitor and keep a bold power symbol, which stays readable.
# Run: powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
# Writes: ico.ico (exe, window, tray, installer), Assets\AppIcon-<size>.png (README, Store listing)
# and packaging\Assets\* (MSIX tiles and logos).
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$assets = Join-Path $root 'Assets'
New-Item -ItemType Directory -Force $assets | Out-Null

function C([string]$hex) { [Drawing.ColorTranslator]::FromHtml($hex) }

function RoundRect([double]$x, [double]$y, [double]$w, [double]$h, [double]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc([single]$x, [single]$y, [single]$d, [single]$d, 180, 90)
    $p.AddArc([single]($x + $w - $d), [single]$y, [single]$d, [single]$d, 270, 90)
    $p.AddArc([single]($x + $w - $d), [single]($y + $h - $d), [single]$d, [single]$d, 0, 90)
    $p.AddArc([single]$x, [single]($y + $h - $d), [single]$d, [single]$d, 90, 90)
    $p.CloseFigure()
    return $p
}

# Power symbol: an open ring with a bar through the gap, centred on cx,cy.
function Power($g, [double]$cx, [double]$cy, [double]$r, [double]$stroke, [Drawing.Color]$color) {
    $pen = New-Object Drawing.Pen $color, ([single]$stroke)
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $g.DrawArc($pen, [single]($cx - $r), [single]($cy - $r), [single](2 * $r), [single](2 * $r), -55, 290)
    $g.DrawLine($pen, [single]$cx, [single]($cy - $r * 1.25), [single]$cx, [single]($cy - $r * 0.15))
    $pen.Dispose()
}

function Draw([int]$size) {
    $k = 4
    $S = $size * $k
    $big = New-Object Drawing.Bitmap $S, $S
    $g = [Drawing.Graphics]::FromImage($big)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([Drawing.Color]::Transparent)

    # Blue tile, lighter at the top
    $inset = $S * 0.03
    $tile = RoundRect $inset $inset ($S - 2 * $inset) ($S - 2 * $inset) ($S * 0.2)
    $grad = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.PointF 0, 0), (New-Object Drawing.PointF 0, $S), (C '#3A8DF0'), (C '#173F7C')
    $g.FillPath($grad, $tile)

    if ($size -lt 32) {
        Power $g ($S * 0.5) ($S * 0.54) ($S * 0.25) ($S * 0.12) ([Drawing.Color]::White)
    }
    else {
        $white = New-Object Drawing.SolidBrush ([Drawing.Color]::White)
        # Monitor: white bezel, dark screen
        $sx = $S * 0.17; $sy = $S * 0.19; $sw = $S * 0.66; $sh = $S * 0.47
        $g.FillPath($white, (RoundRect $sx $sy $sw $sh ($S * 0.06)))
        $b = $S * 0.045
        $g.FillPath((New-Object Drawing.SolidBrush (C '#0D2547')), (RoundRect ($sx + $b) ($sy + $b) ($sw - 2 * $b) ($sh - 2 * $b) ($S * 0.035)))
        # Stand
        $g.FillRectangle($white, [single]($S * 0.45), [single]($sy + $sh - 1), [single]($S * 0.10), [single]($S * 0.10))
        $g.FillPath($white, (RoundRect ($S * 0.31) ($S * 0.745) ($S * 0.38) ($S * 0.06) ($S * 0.03)))
        # Green power symbol on the screen, with a soft glow
        $cx = $S * 0.5; $cy = $sy + $sh / 2 + $S * 0.015
        Power $g $cx $cy ($S * 0.125) ($S * 0.075) ([Drawing.Color]::FromArgb(70, 74, 222, 128))
        Power $g $cx $cy ($S * 0.125) ($S * 0.048) (C '#4ADE80')
        $white.Dispose()
    }
    $g.Dispose()

    $small = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($small)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($big, 0, 0, $size, $size)
    $g.Dispose(); $big.Dispose()
    return $small
}

# Icon centred on a transparent canvas of any shape (MSIX tiles and logos)
function Place([int]$w, [int]$h, [double]$fill) {
    $side = [int][Math]::Round([Math]::Min($w, $h) * $fill)
    $icon = Draw $side
    $canvas = New-Object Drawing.Bitmap $w, $h
    $g = [Drawing.Graphics]::FromImage($canvas)
    $g.Clear([Drawing.Color]::Transparent)
    $g.DrawImage($icon, [int](($w - $side) / 2), [int](($h - $side) / 2), $side, $side)
    $g.Dispose(); $icon.Dispose()
    return $canvas
}
function SaveAsset([string]$name, [int]$w, [int]$h, [double]$fill) {
    $b = Place $w $h $fill; $b.Save((Join-Path $msixAssets $name), [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
}

# MSIX visual assets (packaging\Assets), names with resource qualifiers resolved by resources.pri
$msixAssets = Join-Path $root 'packaging\Assets'
New-Item -ItemType Directory -Force $msixAssets | Out-Null
foreach ($scale in 100, 125, 150, 200, 400) {
    $f = $scale / 100
    SaveAsset "Square44x44Logo.scale-$scale.png" ([int](44 * $f)) ([int](44 * $f)) 1.0
    SaveAsset "Square150x150Logo.scale-$scale.png" ([int](150 * $f)) ([int](150 * $f)) 0.66
    SaveAsset "Wide310x150Logo.scale-$scale.png" ([int](310 * $f)) ([int](150 * $f)) 0.66
    SaveAsset "StoreLogo.scale-$scale.png" ([int](50 * $f)) ([int](50 * $f)) 1.0
}
foreach ($t in 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256) {
    SaveAsset "Square44x44Logo.targetsize-$t.png" $t $t 1.0
    SaveAsset "Square44x44Logo.targetsize-${t}_altform-unplated.png" $t $t 1.0
    SaveAsset "Square44x44Logo.targetsize-${t}_altform-lightunplated.png" $t $t 1.0
}

foreach ($t in 256, 512) {
    $b = Draw $t; $b.Save((Join-Path $assets "AppIcon-$t.png"), [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
}

# Classic BMP (DIB) entry: older readers (Inno Setup, .NET Framework, some shell paths) misread PNG entries.
function Dib([Drawing.Bitmap]$b) {
    $n = $b.Width
    $m = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $m
    $w.Write([uint32]40); $w.Write([int32]$n); $w.Write([int32]($n * 2)); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]0); $w.Write([uint32]0); $w.Write([int32]0); $w.Write([int32]0); $w.Write([uint32]0); $w.Write([uint32]0)
    for ($y = $n - 1; $y -ge 0; $y--) {          # bottom-up BGRA
        for ($x = 0; $x -lt $n; $x++) { $c = $b.GetPixel($x, $y); $w.Write([byte]$c.B); $w.Write([byte]$c.G); $w.Write([byte]$c.R); $w.Write([byte]$c.A) }
    }
    $maskRow = [int]([Math]::Ceiling($n / 32.0) * 4)  # AND mask, all zero (alpha does the work)
    $w.Write((New-Object byte[] ($maskRow * $n)))
    $w.Flush(); return , $m.ToArray()
}

# .ico: BMP entries up to 128 px, PNG for 256 px (the usual layout)
$sizes = 16, 20, 24, 32, 40, 48, 64, 96, 128, 256
$entries = foreach ($t in $sizes) {
    $b = Draw $t
    if ($t -ge 256) { $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); $bytes = $m.ToArray() } else { $bytes = Dib $b }
    $b.Dispose(); , $bytes
}
$fs = [IO.File]::Create((Join-Path $root 'ico.ico')); $w = New-Object IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $w.Write([byte]($sizes[$i] % 256)); $w.Write([byte]($sizes[$i] % 256)); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$entries[$i].Length); $w.Write([uint32]$offset); $offset += $entries[$i].Length
}
foreach ($e in $entries) { $w.Write([byte[]]$e) }
$w.Dispose()
Write-Host "ico.ico + Assets\AppIcon-256/512.png written"
