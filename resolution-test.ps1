param([string]$AppPath)
# resolution-test.ps1 — Teste de matriz de resoluções do Willbot.
#
# Compila e executa tests\ResolutionMatrixSmoke.cs contra o executável de
# PRODUÇÃO (build\UOPilotNew.exe). O teste abre a interface em vários tamanhos
# de janela (simulando telas de 320x560 até 3840x2160) e verifica que nenhum
# controle interativo fica cortado e que não há rolagem horizontal.
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File .\resolution-test.ps1
#   powershell -ExecutionPolicy Bypass -File .\resolution-test.ps1 -AppPath .\build\UOPilotNew.exe

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

$prodApp = if ([string]::IsNullOrEmpty($AppPath)) { Join-Path $root 'build\UOPilotNew.exe' } else { $AppPath }
if (!(Test-Path -LiteralPath $prodApp)) {
    Write-Host 'Executável ausente. Compilando build.ps1...'
    & (Join-Path $root 'build.ps1')
    if (!(Test-Path -LiteralPath $prodApp)) { throw 'build.ps1 não gerou build\UOPilotNew.exe.' }
}

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'csc.exe (.NET Framework 4) não foi encontrado.' }

$test = Join-Path (Split-Path -Parent $prodApp) 'UOPilotNew.ResolutionMatrixSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $test) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll ("/r:" + $prodApp) (Join-Path $root 'tests\ResolutionMatrixSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke de matriz de resoluções falhou.' }

& $test $prodApp
if ($LASTEXITCODE -ne 0) { throw 'Smoke de matriz de resoluções falhou.' }
