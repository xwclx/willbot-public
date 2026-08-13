# assets/build-icons.ps1
# Processa os 7 PNGs de assets\newlogos e padroniza em assets\embedded.
#  - remove fundo branco/neutro (matte) dos ícones opacos sobre branco
#    (auto fishing, hotkeys, tools, trainer); preserva os que já têm alpha.
#  - padroniza em grade 92x92 transparente, proporcional, centralizado,
#    com InterpolationMode.HighQualityBicubic e SmoothingMode.HighQuality.
#  - idempotente e barato; o resultado commitável fica em assets\embedded.
# Os nomes de recurso embutido seguem a convenção Willbot.Icons.<Nome>.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -AssemblyName System.Drawing

$srcDir = Join-Path $root 'newlogos'
$outDir = Join-Path $root 'embedded'
if (!(Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }

$Grid = 92

$jobs = @(
    @{ Src='general.png';      Out='general.png';      Res='Willbot.Icons.General' },
    @{ Src='heal.png';         Out='heal.png';         Res='Willbot.Icons.Heal' },
    @{ Src='auto fishing.png'; Out='auto-fishing.png'; Res='Willbot.Icons.AutoFishing' },
    @{ Src='trainer.png';      Out='trainer.png';      Res='Willbot.Icons.Trainer' },
    @{ Src='tools.png';        Out='tools.png';        Res='Willbot.Icons.Tools' },
    @{ Src='debug.png';        Out='debug.png';        Res='Willbot.Icons.Debug' },
    @{ Src='hotkeys.png';      Out='hotkeys.png';      Res='Willbot.Icons.Hotkeys' }
)

function Test-OpaqueWhiteBackground([System.Drawing.Bitmap]$bmp) {
    # Um ícone que precisa de matte tem bordas/cantos opacos e quase brancos.
    $w = $bmp.Width; $h = $bmp.Height
    $c1 = $bmp.GetPixel(0, 0)
    $c2 = $bmp.GetPixel($w - 1, 0)
    $c3 = $bmp.GetPixel(0, $h - 1)
    $c4 = $bmp.GetPixel($w - 1, $h - 1)
    $c5 = $bmp.GetPixel([int]($w / 2), 0)
    $c6 = $bmp.GetPixel([int]($w / 2), $h - 1)
    $c7 = $bmp.GetPixel(0, [int]($h / 2))
    $c8 = $bmp.GetPixel($w - 1, [int]($h / 2))
    $samples = @($c1, $c2, $c3, $c4, $c5, $c6, $c7, $c8)
    $near = 0
    foreach ($c in $samples) {
        if ($c.A -eq 255 -and $c.R -ge 245 -and $c.G -ge 245 -and $c.B -ge 245) { $near++ }
    }
    return ($samples.Count -gt 0 -and $near -ge [math]::Ceiling($samples.Count * 0.5))
}

function Remove-WhiteMatte([System.Drawing.Bitmap]$src) {
    # matte: alpha = 255 - max(R,G,B) para pixels claros/neutros (fundo branco
    # e bordas anti-alias), preservando cores saturadas do ícone e sem halo.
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
                $a0 = [int]$srcBytes[$i + 3]
                $r = [int]$srcBytes[$i + 2]; $g = [int]$srcBytes[$i + 1]; $b = [int]$srcBytes[$i]
                $a = $a0
                if ($a0 -eq 255) {
                    $m = $r; if ($g -gt $m) { $m = $g }; if ($b -gt $m) { $m = $b }
                    $mn = $r; if ($g -lt $mn) { $mn = $g }; if ($b -lt $mn) { $mn = $b }
                    $delta = $m - $mn
                    if ($m -ge 200 -and $delta -le 40) {
                        $a = 255 - $m
                        if ($a -lt 0) { $a = 0 }
                    }
                }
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

function Fit-IntoGrid([System.Drawing.Bitmap]$src) {
    $canvas = New-Object System.Drawing.Bitmap -ArgumentList $Grid, $Grid, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($canvas)
    try {
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $scale = [math]::Min(($Grid * 1.0) / $src.Width, ($Grid * 1.0) / $src.Height)
        $w = [int][math]::Round($src.Width * $scale)
        $h = [int][math]::Round($src.Height * $scale)
        if ($w -lt 1) { $w = 1 }
        if ($h -lt 1) { $h = 1 }
        $x = [int](($Grid - $w) / 2)
        $y = [int](($Grid - $h) / 2)
        $g.DrawImage($src, $x, $y, $w, $h)
    } finally {
        $g.Dispose()
    }
    return $canvas
}

Write-Host "Gerando icones embutidos em: $outDir"
foreach ($job in $jobs) {
    $srcPath = Join-Path $srcDir $job.Src
    if (!(Test-Path -LiteralPath $srcPath)) { throw "PNG de origem ausente: $srcPath" }
    $bmp = New-Object System.Drawing.Bitmap($srcPath)
    try {
        $proc = $null
        if (Test-OpaqueWhiteBackground $bmp) {
            $proc = Remove-WhiteMatte $bmp
        } else {
            # já possui alpha; apenas ajusta para 32bpp ARGB para padronização
            $proc = New-Object System.Drawing.Bitmap -ArgumentList $bmp.Width, $bmp.Height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $g2 = [System.Drawing.Graphics]::FromImage($proc)
            try {
                $g2.Clear([System.Drawing.Color]::Transparent)
                $g2.DrawImage($bmp, 0, 0, $bmp.Width, $bmp.Height)
            } finally { $g2.Dispose() }
        }
        try {
            $fitted = Fit-IntoGrid $proc
            try {
                $outPath = Join-Path $outDir $job.Out
                $fitted.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
                Write-Host ("  OK {0} -> {1} (recurso {2})" -f $job.Src, $outPath, $job.Res)
            } finally { $fitted.Dispose() }
        } finally { $proc.Dispose() }
    } finally { $bmp.Dispose() }
}
Write-Host "Concluído: assets\embedded contém 7 PNGs 92x92 com fundo transparente."
