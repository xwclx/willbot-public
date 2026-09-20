param(
    [string]$Versao = "1.0"
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $root 'build\Willbot.exe'
if (!(Test-Path -LiteralPath $exe)) { throw "Executavel de producao nao encontrado: $exe (rode build.ps1 primeiro)." }

# Valida que o exe e de PRODUCAO (Blocker B3): nao pode conter o caminho de
# smoke. Se alguem copiar Willbot.smoke.exe por engano, o pacote falha aqui.
$bytes = [System.IO.File]::ReadAllBytes($exe)
$text = [System.Text.Encoding]::ASCII.GetString($bytes)
if ($text -match 'smoke-ui' -or $text -match 'Willbot\.smoke') { throw 'ATENCAO: o exe parece ser o build de SMOKE. Use build.ps1 (sem -Smoke) e tente de novo.' }

# Estrutura do pacote: o app cria a pasta runtime na PASTA PAI da pasta do exe
# (Path.Combine(BaseDirectory,"..","runtime")). Entao o exe fica em app\ e o
# runtime e criado automaticamente ao lado, em runtime\. Isso evita o runtime
# cair na raiz do disco do cliente.
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$distRoot = Join-Path $root "dist"
if (!(Test-Path -LiteralPath $distRoot)) { New-Item -ItemType Directory -Path $distRoot | Out-Null }
$pkgName = "Willbot-${Versao}-${stamp}"
$pkgDir = Join-Path $distRoot $pkgName
if (Test-Path -LiteralPath $pkgDir) { Remove-Item -LiteralPath $pkgDir -Recurse -Force }
New-Item -ItemType Directory -Path (Join-Path $pkgDir 'app') | Out-Null

Copy-Item -LiteralPath $exe -Destination (Join-Path $pkgDir 'app\Willbot.exe')
# runtime vazio: o app cria o XML e o license.json aqui automaticamente.
New-Item -ItemType Directory -Path (Join-Path $pkgDir 'runtime') | Out-Null

# Instrucoes curtas para o cliente dentro do pacote.
$readme = @"
WILLBOT v$Versao

COMO USAR:
1. Extraia esta pasta para qualquer lugar (ex.: C:\Willbot).
2. Abra a pasta app e execute Willbot.exe.
3. Sem cadastro, sem licenca: o programa e livre e abre direto.
4. Para usar, selecione a janela do jogo (DeusOld / OT de Tibia) como alvo
   e configure as funcoes desejadas (Heal, Auto Fishing, Tools, etc.).

OBSERVACOES:
- Nao mova o executavel para fora da pasta app: o app guarda sua
  configuracao na pasta runtime (ao lado de app). Se mover, a
  configuracao volta ao padrao.
- Nao renomeie Willbot.exe.
- Se o Windows pedir permissao, clique em "Executar assim mesmo".
- Requisitos: Windows 10/11 (tem .NET Framework 4 embutido).
"@
Set-Content -LiteralPath (Join-Path $pkgDir 'COMO USAR.txt') -Value $readme -Encoding UTF8

# Gera o ZIP do pacote.
$zip = Join-Path $distRoot "$pkgName.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path $pkgDir -DestinationPath $zip -CompressionLevel Optimal

Write-Host "Pacote criado:"
Write-Host "  Pasta: $pkgDir"
Write-Host "  ZIP:   $zip"
Write-Host ("  Tamanho: {0:N1} KB" -f ((Get-Item -LiteralPath $zip).Length / 1KB))
Write-Host ""
Write-Host "ENTREGUE O ZIP AO CLIENTE. Ele NAO precisa de nenhum outro arquivo."