<#
.SYNOPSIS
    Generates About\Preview.png (630x330): the VFE Classical senator (hero art) on a dark space background on the
    left, the RimPacts preview on the right, separated by a slanted cut, with the title at the bottom.

.DESCRIPTION
    Reads the hero art of VFE Classical and the preview of RimPacts from the workshop (read-only).
    ASCII only on purpose (Windows PowerShell 5.1).
#>
[CmdletBinding()]
param(
    [string]$Hero     = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\294100\2787850474\Textures\UI\HeroArt\NeronNeolithic.png',
    [string]$RimPacts = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\294100\3762723122\About\Preview.png',
    [string]$Out      = ''
)

$ErrorActionPreference = 'Stop'
if (-not $Out) { $Out = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'About\Preview.png' }
Add-Type -AssemblyName System.Drawing

$W = 630; $H = 330
$slant = 44          # horizontal offset between the top and the bottom of the cut
$cut = 318           # x of the middle of the cut

$bmp = New-Object System.Drawing.Bitmap $W, $H
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.InterpolationMode = 'HighQualityBicubic'
$g.TextRenderingHint = 'AntiAlias'
$g.Clear([System.Drawing.Color]::FromArgb(8, 10, 22))

$imgH = [System.Drawing.Image]::FromFile($Hero)
$imgR = [System.Drawing.Image]::FromFile($RimPacts)
try {
    # --- Left: space background and the senator ---------------------------------------------------------
    $left = New-Object System.Drawing.Drawing2D.GraphicsPath
    $left.AddPolygon(@(
        (New-Object System.Drawing.PointF 0, 0),
        (New-Object System.Drawing.PointF ($cut + $slant / 2), 0),
        (New-Object System.Drawing.PointF ($cut - $slant / 2), $H),
        (New-Object System.Drawing.PointF 0, $H)))
    $state = $g.Save()
    $g.SetClip($left)

    # Dark space with a faint warm planet glow at the bottom.
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush ((New-Object System.Drawing.Rectangle 0, 0, $W, $H)), ([System.Drawing.Color]::FromArgb(6, 8, 20)), ([System.Drawing.Color]::FromArgb(24, 18, 34)), 90
    $g.FillRectangle($bg, 0, 0, $W, $H)
    $bg.Dispose()
    $glow = New-Object System.Drawing.Drawing2D.GraphicsPath
    $glow.AddEllipse(-120, 150, 520, 420)
    $pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush $glow
    $pgb.CenterColor = [System.Drawing.Color]::FromArgb(110, 120, 70, 40)
    $pgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 120, 70, 40))
    $g.FillPath($pgb, $glow)
    $pgb.Dispose(); $glow.Dispose()

    # Stars (fixed seed: the image is reproducible).
    $rng = New-Object System.Random 20261202
    for ($i = 0; $i -lt 70; $i++) {
        $sx = $rng.Next(0, 340); $sy = $rng.Next(0, 250); $a = $rng.Next(90, 230); $r = $rng.Next(1, 3)
        $b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb($a, 255, 255, 245))
        $g.FillEllipse($b, $sx, $sy, $r, $r)
        $b.Dispose()
    }

    # The senator (580x620 with transparency), slightly taller than the image so his lower part hides under the title.
    $scale = 0.56
    $hw = [int]($imgH.Width * $scale); $hh = [int]($imgH.Height * $scale)
    $g.DrawImage($imgH, (New-Object System.Drawing.Rectangle (-8), (-6), $hw, $hh))
    $g.Restore($state)
    $left.Dispose()

    # --- Right: the character of RimPacts (source 1600x900, square crop of the right side, without the bottom bar)
    $right = New-Object System.Drawing.Drawing2D.GraphicsPath
    $right.AddPolygon(@(
        (New-Object System.Drawing.PointF ($cut + $slant / 2), 0),
        (New-Object System.Drawing.PointF $W, 0),
        (New-Object System.Drawing.PointF $W, $H),
        (New-Object System.Drawing.PointF ($cut - $slant / 2), $H)))
    $state = $g.Save()
    $g.SetClip($right)
    $dst = New-Object System.Drawing.Rectangle 300, 0, 330, 330
    $g.DrawImage($imgR, $dst, 940, 200, 660, 660, [System.Drawing.GraphicsUnit]::Pixel)
    $g.Restore($state)
    $right.Dispose()
}
finally {
    $imgH.Dispose(); $imgR.Dispose()
}

# Slanted cut line.
$pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(235, 255, 255, 255)), 3
$g.DrawLine($pen, [single]($cut + $slant / 2), 0, [single]($cut - $slant / 2), [single]$H)
$pen.Dispose()

# Dark gradient at the bottom so the title stays readable.
$grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush ((New-Object System.Drawing.Rectangle 0, 170, $W, 160)), ([System.Drawing.Color]::FromArgb(0, 0, 0, 0)), ([System.Drawing.Color]::FromArgb(200, 0, 0, 0)), 90
$g.FillRectangle($grad, 0, 170, $W, 160)
$grad.Dispose()

function Draw-Outlined($g, $text, $fontName, $size, $y) {
    $family = New-Object System.Drawing.FontFamily $fontName
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $fmt = New-Object System.Drawing.StringFormat
    $fmt.Alignment = 'Center'
    $path.AddString($text, $family, [int][System.Drawing.FontStyle]::Bold, [single]$size, (New-Object System.Drawing.RectangleF 0, $y, $W, ($size * 1.6)), $fmt)
    $outline = New-Object System.Drawing.Pen ([System.Drawing.Color]::Black), ([single]($size / 5))
    $outline.LineJoin = 'Round'
    $g.DrawPath($outline, $path)
    $g.FillPath([System.Drawing.Brushes]::White, $path)
    $outline.Dispose(); $path.Dispose(); $family.Dispose()
}

$times = [char]0x00D7
$fontName = 'Arial Rounded MT Bold'
if (-not ((New-Object System.Drawing.Text.InstalledFontCollection).Families | Where-Object { $_.Name -eq $fontName })) { $fontName = 'Arial' }

Draw-Outlined $g ("VFE Classical $times RimPacts") $fontName 33 228
Draw-Outlined $g 'Senators and diplomacy' $fontName 17 282

$g.Dispose()
$dir = Split-Path $Out -Parent
if (-not (Test-Path $dir)) { New-Item -ItemType Directory $dir | Out-Null }
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "Written: $Out"
