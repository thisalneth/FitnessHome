<#
.SYNOPSIS
    Generates FitnessHome Windows icon and Inno Setup HiDPI small wizard badges from app-icon.png.
.DESCRIPTION
    Produces:
      - src/FitnessHome.Desktop/Resources/images/icon.ico (multi-resolution ICO: 16..256 px)
      - packaging/inno/assets/wizard-small-100.png (55x58 transparent PNG for 100% DPI)
      - packaging/inno/assets/wizard-small-150.png (83x87 transparent PNG for 150% DPI)
      - packaging/inno/assets/wizard-small-200.png (110x116 transparent PNG for 200% DPI)
    Also verifies packaging/inno/assets/wizard-image.png (164x314) is present.
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$appIconPng = Join-Path $repoRoot 'src\FitnessHome.Desktop\Resources\images\app-icon.png'
$outIconPath = Join-Path $repoRoot 'src\FitnessHome.Desktop\Resources\images\icon.ico'
$assetsDir = Join-Path $PSScriptRoot 'assets'
$wizardImagePath = Join-Path $assetsDir 'wizard-image.png'

if (-not (Test-Path $appIconPng)) {
    throw "Source app icon not found: $appIconPng"
}
if (-not (Test-Path $wizardImagePath)) {
    throw "Wizard image not found: $wizardImagePath"
}

New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null

function New-ResizedSquareBitmap {
    param(
        [System.Drawing.Image]$Source,
        [int]$Size
    )

    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.DrawImage($Source, 0, 0, $Size, $Size)
    }
    finally {
        $g.Dispose()
    }
    return $bmp
}

function New-IconFrameBytes {
    param(
        [System.Drawing.Image]$Source,
        [int]$Size
    )

    $bmp = New-ResizedSquareBitmap -Source $Source -Size $Size
    try {
        if ($Size -ge 256) {
            $ms = New-Object System.IO.MemoryStream
            try {
                $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
                return ,$ms.ToArray()
            }
            finally {
                $ms.Dispose()
            }
        }

        # Standard 32-bit BGRA DIB (BITMAPINFOHEADER + bottom-up XOR pixels + 1-bpp AND mask)
        $andRowBytes = [int](([Math]::Ceiling($Size / 32.0)) * 4)
        $xorBytesCount = $Size * $Size * 4
        $andBytesCount = $andRowBytes * $Size

        $ms = New-Object System.IO.MemoryStream
        $bw = New-Object System.IO.BinaryWriter($ms)
        try {
            $bw.Write([uint32]40)
            $bw.Write([int32]$Size)
            $bw.Write([int32]($Size * 2))
            $bw.Write([uint16]1)
            $bw.Write([uint16]32)
            $bw.Write([uint32]0)
            $bw.Write([uint32]($xorBytesCount + $andBytesCount))
            $bw.Write([int32]0)
            $bw.Write([int32]0)
            $bw.Write([uint32]0)
            $bw.Write([uint32]0)

            $rect = New-Object System.Drawing.Rectangle(0, 0, $Size, $Size)
            $bmpData = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try {
                $stride = $bmpData.Stride
                $raw = New-Object byte[] ($stride * $Size)
                [System.Runtime.InteropServices.Marshal]::Copy($bmpData.Scan0, $raw, 0, $raw.Length)
                for ($y = $Size - 1; $y -ge 0; $y--) {
                    $bw.Write($raw, $y * $stride, $Size * 4)
                }
            }
            finally {
                $bmp.UnlockBits($bmpData)
            }

            $andMask = New-Object byte[] $andBytesCount
            $bw.Write($andMask)
            $bw.Flush()
            return ,$ms.ToArray()
        }
        finally {
            $bw.Dispose()
            $ms.Dispose()
        }
    }
    finally {
        $bmp.Dispose()
    }
}

function Write-MultiResIcon {
    param(
        [System.Drawing.Image]$Source,
        [string]$DestinationPath,
        [int[]]$Sizes = @(16, 24, 32, 48, 64, 128, 256)
    )

    $frames = foreach ($s in $Sizes) {
        [PSCustomObject]@{
            Size  = $s
            Bytes = New-IconFrameBytes -Source $Source -Size $s
        }
    }

    $fs = [System.IO.File]::Create($DestinationPath)
    try {
        $bw = New-Object System.IO.BinaryWriter($fs)
        try {
            $bw.Write([uint16]0)
            $bw.Write([uint16]1)
            $bw.Write([uint16]$frames.Count)

            $offset = 6 + (16 * $frames.Count)
            foreach ($frame in $frames) {
                $dimByte = if ($frame.Size -ge 256) { [byte]0 } else { [byte]$frame.Size }
                $bw.Write($dimByte)
                $bw.Write($dimByte)
                $bw.Write([byte]0)
                $bw.Write([byte]0)
                $bw.Write([uint16]1)
                $bw.Write([uint16]32)
                $bw.Write([uint32]$frame.Bytes.Length)
                $bw.Write([uint32]$offset)
                $offset += $frame.Bytes.Length
            }

            foreach ($frame in $frames) {
                $bw.Write([byte[]]$frame.Bytes)
            }
        }
        finally {
            $bw.Dispose()
        }
    }
    finally {
        $fs.Dispose()
    }

    $verify = New-Object System.Drawing.Icon($DestinationPath)
    $verify.Dispose()
}

function Write-WizardSmallBadge {
    param(
        [System.Drawing.Image]$Source,
        [string]$DestinationPath,
        [int]$Width,
        [int]$Height
    )

    $bmp = New-Object System.Drawing.Bitmap($Width, $Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try {
            $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $g.Clear([System.Drawing.Color]::Transparent)

            # Fit square icon centered with subtle 2px margin so rounded badge never clips
            $iconSize = [Math]::Min($Width, $Height) - 2
            $x = [int][Math]::Floor(($Width - $iconSize) / 2.0)
            $y = [int][Math]::Floor(($Height - $iconSize) / 2.0)
            $g.DrawImage($Source, $x, $y, $iconSize, $iconSize)
        }
        finally {
            $g.Dispose()
        }
        $bmp.Save($DestinationPath, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $bmp.Dispose()
    }
}

$srcIcon = [System.Drawing.Image]::FromFile($appIconPng)
$wizImg = [System.Drawing.Image]::FromFile($wizardImagePath)
try {
    Write-Host "Verified wizard image: $wizardImagePath ($($wizImg.Width)x$($wizImg.Height))"

    Write-Host "Generating multi-resolution icon: $outIconPath"
    Write-MultiResIcon -Source $srcIcon -DestinationPath $outIconPath

    $smallTargets = @(
        @{ Name = 'wizard-small-100.png'; Width = 55;  Height = 58 },
        @{ Name = 'wizard-small-150.png'; Width = 83;  Height = 87 },
        @{ Name = 'wizard-small-200.png'; Width = 110; Height = 116 }
    )
    foreach ($target in $smallTargets) {
        $dest = Join-Path $assetsDir $target.Name
        Write-WizardSmallBadge -Source $srcIcon -DestinationPath $dest -Width $target.Width -Height $target.Height
        Write-Host "Generated small wizard badge: $dest ($($target.Width)x$($target.Height) PNG)"
    }
}
finally {
    $srcIcon.Dispose()
    $wizImg.Dispose()
}
