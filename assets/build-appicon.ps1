# assets/build-appicon.ps1
# Gera os ativos de marca embutidos do Willbot (v15):
#  1) logo-willbot.png -> assets\embedded\logo-willbot.png
#     Remove o fundo PRETO opaco de assets\newlogos\logo willbot.png usando
#     matte por brilho (alpha=max(R,G,B); preto vira 100% transparente),
#     preserva o conteúdo dourado e o anti-alias sem halo, redimensiona para
#     altura lógica ~30-34 px (3:2) e centraliza em grade transparente 96x64.
#  2) app.ico -> assets\embedded\app.ico
#     Processa assets\newlogos\logo barra de ferramenta.png (já com alpha) e
#     gera um .ico multi-resolução válido: 16,24,32,48,64,128 e 256 px, todas
#     as entradas em PNG. Valida com System.Drawing.Icon (path e stream).
# Idempotente: reexecutar regrava os mesmos arquivos.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -AssemblyName System.Drawing

$srcLogo = Join-Path $root 'newlogos\logo willbot.png'
$srcToolbar = Join-Path $root 'newlogos\logo barra de ferramenta.png'
$outDir = Join-Path $root 'embedded'
if (!(Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
$outLogo = Join-Path $outDir 'logo-willbot.png'
$outIco = Join-Path $outDir 'app.ico'

# ---------------------------------------------------------------------------
# matte para conteúdo claro sobre fundo PRETO: alpha = max(R,G,B).
# Pixels quase pretos (max < 16) viram totalmente transparentes, garantindo
# cantos/bordas sem fundo opaco; o dourado claro mantém alpha alto.
# Retorna @{ Bitmap = <Format32bppArgb>; Bounds = <Rectangle do conteúdo> }.
# ---------------------------------------------------------------------------
function Remove-BlackMatte([System.Drawing.Bitmap]$src) {
    $w = $src.Width; $h = $src.Height
    $dst = New-Object System.Drawing.Bitmap -ArgumentList $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $srcData = $src.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $dstData = $dst.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::WriteOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $minX = $w; $minY = $h; $maxX = -1; $maxY = -1
    try {
        $slen = $srcData.Stride * $h
        $srcBytes = New-Object byte[] $slen
        $dstBytes = New-Object byte[] ($dstData.Stride * $h)
        [System.Runtime.InteropServices.Marshal]::Copy($srcData.Scan0, $srcBytes, 0, $slen)
        for ($y = 0; $y -lt $h; $y++) {
            $row = $y * $srcData.Stride
            for ($x = 0; $x -lt $w; $x++) {
                $i = $row + $x * 4
                $r = [int]$srcBytes[$i + 2]; $g = [int]$srcBytes[$i + 1]; $b = [int]$srcBytes[$i]
                $m = $r; if ($g -gt $m) { $m = $g }; if ($b -gt $m) { $m = $b }
                $a = $m
                if ($a -lt 16) { $a = 0 }
                $dstBytes[$i] = [byte]$b; $dstBytes[$i + 1] = [byte]$g; $dstBytes[$i + 2] = [byte]$r; $dstBytes[$i + 3] = [byte]$a
                if ($a -gt 24) {
                    if ($x -lt $minX) { $minX = $x }
                    if ($x -gt $maxX) { $maxX = $x }
                    if ($y -lt $minY) { $minY = $y }
                    if ($y -gt $maxY) { $maxY = $y }
                }
            }
        }
        [System.Runtime.InteropServices.Marshal]::Copy($dstBytes, 0, $dstData.Scan0, $dstBytes.Length)
    } finally {
        $src.UnlockBits($srcData)
        $dst.UnlockBits($dstData)
    }
    if ($maxX -lt $minX -or $maxY -lt $minY) { return @{ Bitmap = $dst; Bounds = New-Object System.Drawing.Rectangle(0, 0, 0, 0) } }
    return @{ Bitmap = $dst; Bounds = New-Object System.Drawing.Rectangle($minX, $minY, ($maxX - $minX + 1), ($maxY - $minY + 1)) }
}

function Crop-ToContent([System.Drawing.Bitmap]$src, [System.Drawing.Rectangle]$bounds) {
    if ($bounds.Width -le 0 -or $bounds.Height -le 0) { return $src }
    $crop = New-Object System.Drawing.Bitmap -ArgumentList $bounds.Width, $bounds.Height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($crop)
    try {
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.DrawImageUnscaled($src, [int](-$bounds.X), [int](-$bounds.Y))
    } finally { $g.Dispose() }
    return $crop
}

function Fit-ToCanvas([System.Drawing.Bitmap]$src, [int]$canvasW, [int]$canvasH, [int]$contentW, [int]$contentH) {
    $canvas = New-Object System.Drawing.Bitmap -ArgumentList $canvasW, $canvasH, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($canvas)
    try {
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $scale = [math]::Min(($contentW * 1.0) / $src.Width, ($contentH * 1.0) / $src.Height)
        $w = [int][math]::Round($src.Width * $scale)
        $h = [int][math]::Round($src.Height * $scale)
        if ($w -lt 1) { $w = 1 }
        if ($h -lt 1) { $h = 1 }
        $x = [int](($canvasW - $w) / 2)
        $y = [int](($canvasH - $h) / 2)
        $g.DrawImage($src, $x, $y, $w, $h)
    } finally { $g.Dispose() }
    return $canvas
}

# ---------------------------------------------------------------------------
# 1) Logo do header: remove fundo preto, recorta, ajusta para grade 96x64.
# ---------------------------------------------------------------------------
Write-Host "Gerando $outLogo"
if (!(Test-Path -LiteralPath $srcLogo)) { throw "PNG de origem ausente: $srcLogo" }
$logoBmp = New-Object System.Drawing.Bitmap($srcLogo)
try {
    $matteResult = Remove-BlackMatte $logoBmp
    $matte = $matteResult.Bitmap
    $bounds = $matteResult.Bounds
    try {
        if ($bounds.Width -le 0 -or $bounds.Height -le 0) { throw 'Nenhum conteúdo detectado em logo willbot.png.' }
        $crop = Crop-ToContent $matte $bounds
        try {
            $canvas = Fit-ToCanvas $crop 96 64 88 58
            try {
                $canvas.Save($outLogo, [System.Drawing.Imaging.ImageFormat]::Png)
            } finally { $canvas.Dispose() }
        } finally { $crop.Dispose() }
    } finally { $matte.Dispose() }
} finally { $logoBmp.Dispose() }

# ---------------------------------------------------------------------------
# 2) Ícone do aplicativo: gera .ico multi-resolução (todas as entradas PNG).
# ---------------------------------------------------------------------------
Write-Host "Gerando $outIco"
if (!(Test-Path -LiteralPath $srcToolbar)) { throw "PNG de origem ausente: $srcToolbar" }
$toolbar = New-Object System.Drawing.Bitmap($srcToolbar)
try {
    $sizes = @(16, 24, 32, 48, 64, 128, 256)
    $entries = New-Object System.Collections.ArrayList
    $blobs = New-Object System.Collections.ArrayList
    $offset = 6 + 16 * $sizes.Count
    foreach ($size in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap -ArgumentList $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try {
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $scale = [math]::Max(($size * 1.0) / $toolbar.Width, ($size * 1.0) / $toolbar.Height)
            $w = [int][math]::Ceiling($toolbar.Width * $scale)
            $h = [int][math]::Ceiling($toolbar.Height * $scale)
            $x = [int](($size - $w) / 2)
            $y = [int](($size - $h) / 2)
            $g.DrawImage($toolbar, $x, $y, $w, $h)
        } finally { $g.Dispose() }
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $png = $ms.ToArray()
        $ms.Dispose()
        $bmp.Dispose()
        $widthByte = $size
        if ($size -ge 256) { $widthByte = 0 }
        $entry = New-Object System.Collections.Hashtable
        $entry.WidthByte = [byte]$widthByte
        $entry.HeightByte = [byte]$widthByte
        $entry.Length = [uint32]$png.Length
        $entry.Offset = [uint32]$offset
        [void]$entries.Add($entry)
        [void]$blobs.Add($png)
        $offset += $png.Length
    }
    $fs = [System.IO.File]::Create($outIco)
    $bw = New-Object System.IO.BinaryWriter($fs)
    try {
        $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$entries.Count)
        foreach ($e in $entries) {
            $bw.Write($e.WidthByte); $bw.Write($e.HeightByte)
            $bw.Write([byte]0); $bw.Write([byte]0)
            $bw.Write([uint16]1); $bw.Write([uint16]32)
            $bw.Write($e.Length); $bw.Write($e.Offset)
        }
        foreach ($png in $blobs) { $bw.Write([byte[]]$png) }
        $bw.Flush()
    } finally { $bw.Dispose() }
} finally { $toolbar.Dispose() }

# ---------------------------------------------------------------------------
# Validação dos artefatos gerados.
# ---------------------------------------------------------------------------
$logoCheck = New-Object System.Drawing.Bitmap($outLogo)
try {
    if ($logoCheck.PixelFormat -ne [System.Drawing.Imaging.PixelFormat]::Format32bppArgb) { throw 'logo-willbot.png não é Format32bppArgb.' }
    $pts = @(
        @{ x = 0; y = 0 },
        @{ x = $logoCheck.Width - 1; y = 0 },
        @{ x = 0; y = $logoCheck.Height - 1 },
        @{ x = $logoCheck.Width - 1; y = $logoCheck.Height - 1 },
        @{ x = [int]($logoCheck.Width / 2); y = 0 },
        @{ x = [int]($logoCheck.Width / 2); y = $logoCheck.Height - 1 },
        @{ x = 0; y = [int]($logoCheck.Height / 2) },
        @{ x = $logoCheck.Width - 1; y = [int]($logoCheck.Height / 2) }
    )
    foreach ($p in $pts) {
        $c = $logoCheck.GetPixel([int]$p.x, [int]$p.y)
        if ($c.A -ge 80) { throw 'logo-willbot.png ainda possui fundo opaco (preto) na borda.' }
    }
    Write-Host ("  OK logo-willbot.png {0}x{1} {2}; cantos/bordas transparentes." -f $logoCheck.Width, $logoCheck.Height, $logoCheck.PixelFormat)
} finally { $logoCheck.Dispose() }

$iconPathCheck = New-Object System.Drawing.Icon($outIco)
try {
    if ($iconPathCheck.Width -le 0 -or $iconPathCheck.Height -le 0) { throw 'app.ico inválido ao carregar via new Icon(path).' }
    Write-Host ("  OK app.ico via new Icon(path): {0}x{1}" -f $iconPathCheck.Width, $iconPathCheck.Height)
} finally { $iconPathCheck.Dispose() }

$iconStream = New-Object System.IO.FileStream($outIco, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read)
try {
    $iconStreamCheck = New-Object System.Drawing.Icon($iconStream)
    try {
        if ($iconStreamCheck.Width -le 0 -or $iconStreamCheck.Height -le 0) { throw 'app.ico inválido ao carregar via stream.' }
    } finally { $iconStreamCheck.Dispose() }
} finally { $iconStream.Dispose() }

$fsCheck = [System.IO.File]::OpenRead($outIco)
$brCheck = New-Object System.IO.BinaryReader($fsCheck)
try {
    $reserved = $brCheck.ReadUInt16(); $type = $brCheck.ReadUInt16(); $count = $brCheck.ReadUInt16()
    if ($reserved -ne 0 -or $type -ne 1 -or $count -lt 4) { throw 'app.ico com header ICO inválido ou poucas resoluções.' }
    Write-Host "  OK app.ico: header ICO válido com $count resoluções (16..256)."
} finally { $brCheck.Dispose() }

Write-Host "Concluído: $outLogo e $outIco gerados e validados."
