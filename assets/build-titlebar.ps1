# assets/build-titlebar.ps1
# Gera a barra de título recortada do Willbot (assets\embedded\titlebar.png):
#  1) Carrega assets\willbot barra superior.png (1536x1024, fundo PRETO opaco
#     0,0,0, conteúdo dourado 251,225,90) e remove o fundo preto com matte por
#     brilho (alpha=max(R,G,B); max<24 -> alpha=0), preservando o dourado claro
#     e o anti-aliasing; cantos/bordas do source (0,0,0) viram alpha=0.
#  2) Recorta para o conteúdo (crop ao bounding box dourado), ESCALA o recorte
#     ainda opaco (dourado sobre preto) para a altura alvo e SÓ ENTÃO deriva o
#     alpha do brilho final — assim os traços dourados finos não são apagados
#     pela interpolação contra fundo transparente.
#  3) Ajusta a uma FAITA de título proporcional à janela: altura alvo 64px
#     (barra 48-64px) e largura ~3:1 (192x64), centralizada, proporcional, sem
#     distorção, deixando margens transparentes para a borda ficar alpha=0.
#  4) Salva assets\embedded\titlebar.png (Format32bppArgb).
#  Idempotente: reexecutar regrava os mesmos bytes (PNG determinístico).
#  Valida: cantos/bordas alpha<80 (transparentes) e conteúdo central dourado
#  opaco (alpha>=140, matiz dourado).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -AssemblyName System.Drawing

$srcFile = Join-Path $root 'willbot barra superior.png'
$outDir = Join-Path $root 'embedded'
if (!(Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
$outFile = Join-Path $outDir 'titlebar.png'

# Alvo da barra: altura 64 px e largura ~3:1 (192x64) — horizontal.
$CanvasW = 192
$CanvasH = 64
# Conteúdo fica dentro de (CanvasW-8)x(CanvasH-4) para a borda sair alpha=0.
$ContentMaxW = $CanvasW - 8
$ContentMaxH = $CanvasH - 4

# ---------------------------------------------------------------------------
# Bounds do conteúdo claro sobre fundo PRETO: onde max(R,G,B) > $minAlpha.
# Retorna System.Drawing.Rectangle do conteúdo.
# ---------------------------------------------------------------------------
function Get-ContentBounds([System.Drawing.Bitmap]$src, [int]$minAlpha) {
    $w = $src.Width; $h = $src.Height
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $data = $src.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $minX = $w; $minY = $h; $maxX = -1; $maxY = -1
    try {
        $len = $data.Stride * $h
        $bytes = New-Object byte[] $len
        [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $bytes, 0, $len)
        for ($y = 0; $y -lt $h; $y++) {
            $row = $y * $data.Stride
            for ($x = 0; $x -lt $w; $x++) {
                $i = $row + $x * 4
                $r = [int]$bytes[$i + 2]; $g = [int]$bytes[$i + 1]; $b = [int]$bytes[$i]
                $m = $r; if ($g -gt $m) { $m = $g }; if ($b -gt $m) { $m = $b }
                if ($m -gt $minAlpha) {
                    if ($x -lt $minX) { $minX = $x }
                    if ($x -gt $maxX) { $maxX = $x }
                    if ($y -lt $minY) { $minY = $y }
                    if ($y -gt $maxY) { $maxY = $y }
                }
            }
        }
    } finally { $src.UnlockBits($data) }
    if ($maxX -lt $minX -or $maxY -lt $minY) { return New-Object System.Drawing.Rectangle(0, 0, 0, 0) }
    return New-Object System.Drawing.Rectangle($minX, $minY, ($maxX - $minX + 1), ($maxY - $minY + 1))
}

function Crop-ToContent([System.Drawing.Bitmap]$src, [System.Drawing.Rectangle]$bounds) {
    if ($bounds.Width -le 0 -or $bounds.Height -le 0) { return $src }
    $crop = New-Object System.Drawing.Bitmap -ArgumentList $bounds.Width, $bounds.Height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($crop)
    try {
        $g.Clear([System.Drawing.Color]::Black)
        $g.DrawImageUnscaled($src, [int](-$bounds.X), [int](-$bounds.Y))
    } finally { $g.Dispose() }
    return $crop
}

# Escala um bitmap OPAQUE (dourado sobre preto) para caber em w x h, mantendo a
# proporção, sobre fundo PRETO — preserva o brilho dos traços na redução.
function Downscale-Opaque([System.Drawing.Bitmap]$src, [int]$w, [int]$h) {
    $scale = [math]::Min(($w * 1.0) / $src.Width, ($h * 1.0) / $src.Height)
    $dw = [int][math]::Round($src.Width * $scale)
    $dh = [int][math]::Round($src.Height * $scale)
    if ($dw -lt 1) { $dw = 1 }
    if ($dh -lt 1) { $dh = 1 }
    $dst = New-Object System.Drawing.Bitmap -ArgumentList $dw, $dh, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($dst)
    try {
        $g.Clear([System.Drawing.Color]::Black)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.DrawImage($src, 0, 0, $dw, $dh)
    } finally { $g.Dispose() }
    return $dst
}

# matte por brilho: alpha = max(R,G,B); max < 24 -> alpha 0. Deriva o alpha do
# brilho FINAL (aplicado após o downscale) para não apagar traços finos.
function Remove-BlackMatte([System.Drawing.Bitmap]$src) {
    $w = $src.Width; $h = $src.Height
    $dst = New-Object System.Drawing.Bitmap -ArgumentList $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $srcData = $src.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $dstData = $dst.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::WriteOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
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
                if ($a -lt 24) { $a = 0 }
                $dstBytes[$i] = [byte]$b; $dstBytes[$i + 1] = [byte]$g; $dstBytes[$i + 2] = [byte]$r; $dstBytes[$i + 3] = [byte]$a
            }
        }
        [System.Runtime.InteropServices.Marshal]::Copy($dstBytes, 0, $dstData.Scan0, $dstBytes.Length)
    } finally {
        $src.UnlockBits($srcData)
        $dst.UnlockBits($dstData)
    }
    return $dst
}

function Paste-Centered([System.Drawing.Bitmap]$canvas, [System.Drawing.Bitmap]$content) {
    $x = [int]((($canvas.Width - $content.Width) / 2))
    $y = [int]((($canvas.Height - $content.Height) / 2))
    $g = [System.Drawing.Graphics]::FromImage($canvas)
    try {
        $g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
        $g.DrawImageUnscaled($content, $x, $y)
    } finally { $g.Dispose() }
    return $canvas
}

function Get-Sha256([string]$path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $fs = [System.IO.File]::OpenRead($path)
        try { return ([System.BitConverter]::ToString($sha.ComputeHash($fs))).Replace('-', '').ToLowerInvariant() }
        finally { $fs.Dispose() }
    } finally { $sha.Dispose() }
}

# ---------------------------------------------------------------------------
# Pipeline principal.
# ---------------------------------------------------------------------------
Write-Host "Gerando $outFile"
if (!(Test-Path -LiteralPath $srcFile)) { throw "PNG de origem ausente: $srcFile" }
$srcBmp = New-Object System.Drawing.Bitmap($srcFile)
try {
    Write-Host ("  Fonte: {0}x{1} {2}" -f $srcBmp.Width, $srcBmp.Height, $srcBmp.PixelFormat)
    $bounds = Get-ContentBounds $srcBmp 24
    if ($bounds.Width -le 0 -or $bounds.Height -le 0) { throw 'Nenhum conteúdo dourado detectado em willbot barra superior.png.' }
    Write-Host ("  Bounds: conteúdo dourado em x[{0}..{1}] y[{2}..{3}]" -f $bounds.X, ($bounds.X + $bounds.Width - 1), $bounds.Y, ($bounds.Y + $bounds.Height - 1))
    $crop = Crop-ToContent $srcBmp $bounds
    try {
        Write-Host ("  Crop: {0}x{1} (dourado sobre preto)" -f $crop.Width, $crop.Height)
        $scaled = Downscale-Opaque $crop $ContentMaxW $ContentMaxH
        try {
            Write-Host ("  Escala: {0}x{1} (altura alvo da barra)" -f $scaled.Width, $scaled.Height)
            $matted = Remove-BlackMatte $scaled
            try {
                $canvas = New-Object System.Drawing.Bitmap -ArgumentList $CanvasW, $CanvasH, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
                try {
                    Paste-Centered $canvas $matted
                    $canvas.Save($outFile, [System.Drawing.Imaging.ImageFormat]::Png)
                    Write-Host ("  Salvo: {0}x{1} {2}" -f $canvas.Width, $canvas.Height, $canvas.PixelFormat)
                } finally { $canvas.Dispose() }
            } finally { $matted.Dispose() }
        } finally { $scaled.Dispose() }
    } finally { $crop.Dispose() }
} finally { $srcBmp.Dispose() }

# ---------------------------------------------------------------------------
# Validação: cantos/bordas transparentes e conteúdo central dourado opaco.
# ---------------------------------------------------------------------------
$check = New-Object System.Drawing.Bitmap($outFile)
$opaque = 0; $golden = $null
try {
    if ($check.PixelFormat -ne [System.Drawing.Imaging.PixelFormat]::Format32bppArgb) { throw 'titlebar.png não é Format32bppArgb.' }
    $w = $check.Width; $h = $check.Height
    $pts = @(
        @{ x = 0; y = 0 },
        @{ x = $w - 1; y = 0 },
        @{ x = 0; y = $h - 1 },
        @{ x = $w - 1; y = $h - 1 },
        @{ x = [int]($w / 2); y = 0 },
        @{ x = [int]($w / 2); y = $h - 1 },
        @{ x = 0; y = [int]($h / 2) },
        @{ x = $w - 1; y = [int]($h / 2) }
    )
    foreach ($p in $pts) {
        $c = $check.GetPixel([int]$p.x, [int]$p.y)
        if ($c.A -ge 80) { throw ('titlebar.png ainda possui borda opaca em ({0},{1}) alpha={2}.' -f $p.x, $p.y, $c.A) }
    }
    # Conteúdo central dourado: procura na caixa central (30%..70%) um pixel
    # dourado e opaco (alpha>=140, matiz dourado) e conta os pixels opacos.
    $cx0 = [int]($w * 0.30); $cx1 = [int]($w * 0.70)
    $cy0 = [int]($h * 0.30); $cy1 = [int]($h * 0.70)
    for ($y = 0; $y -lt $h; $y++) {
        for ($x = 0; $x -lt $w; $x++) {
            $c = $check.GetPixel($x, $y)
            if ($c.A -ge 140) {
                $opaque++
                if ($x -ge $cx0 -and $x -le $cx1 -and $y -ge $cy0 -and $y -le $cy1) {
                    if ($c.R -ge 170 -and $c.G -ge 120 -and $c.B -ge 30 -and $c.G -ge $c.B) { $golden = $c }
                }
            }
        }
    }
    if ($opaque -lt 300) { throw 'titlebar.png sem conteúdo opaco suficiente (recorte vazio?).' }
    if ($golden -eq $null) { throw 'titlebar.png sem conteúdo dourado opaco na região central.' }
    Write-Host ("  OK cantos/bordas transparentes (alpha<80); central dourado R={0} G={1} B={2} A={3}; {4} px opacos." -f $golden.R, $golden.G, $golden.B, $golden.A, $opaque)
} finally { $check.Dispose() }

$size = (Get-Item -LiteralPath $outFile).Length
$hash = Get-Sha256 $outFile
Write-Host ("  Arquivo: {0} bytes, sha256={1}" -f $size, $hash)
Write-Host "Concluído: $outFile"
