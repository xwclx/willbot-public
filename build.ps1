param(
    [switch]$Smoke
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root 'build'
if (!(Test-Path -LiteralPath $out)) { New-Item -ItemType Directory -Path $out | Out-Null }
$staleRuntime = Join-Path $out 'runtime'
$outFull = [System.IO.Path]::GetFullPath($out).TrimEnd('\')
$staleFull = [System.IO.Path]::GetFullPath($staleRuntime)
if (!$staleFull.StartsWith($outFull + '\',[System.StringComparison]::OrdinalIgnoreCase)) { throw 'Caminho runtime de build inseguro.' }
if (Test-Path -LiteralPath $staleRuntime) { Remove-Item -LiteralPath $staleRuntime -Recurse -Force }
$cmd = Get-Command csc.exe -ErrorAction SilentlyContinue
if ($cmd) { $csc = $cmd.Source } else { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (!(Test-Path -LiteralPath $csc)) { throw 'csc.exe (.NET Framework 4) não foi encontrado.' }
$refs = @('System.Windows.Forms.dll','System.Drawing.dll','System.Xml.dll','System.Core.dll','System.Runtime.Serialization.dll','System.Security.dll')
$refArgs = $refs | ForEach-Object { '/r:' + $_ }
$manifest = Join-Path $root 'app.manifest'
if (!(Test-Path -LiteralPath $manifest)) { throw 'app.manifest não foi encontrado.' }
# Gera src\LicenseConfig.g.cs a partir de assets\keyauth.config.txt (ignorado pelo git).
# Formato: OWNERID=... / APPNAME=... / APPVERSION=... / MESSAGEVARID=... / FREEEKEY=...
# (uma por linha) e/ou uma chave de licença por linha sem prefixo (ex.: WILLBOT-FREE-...).
# Todas as chaves gratuitas encontradas são juntadas em LicenseConfig.FreeKeys
# separadas por ';' (PACOTE de chaves FREE usado pelo cadastro de conta). Linhas
# comentadas (começam com '#') nunca entram no pacote.
# Se o arquivo não existir, nenhum .g.cs é gerado e o app fica 100% Free.
$licenseConfigPath = Join-Path $root 'assets\keyauth.config.txt'
$licenseGenPath = Join-Path $root 'src\LicenseConfig.g.cs'
$ownerId = ''; $appName = ''; $appVersion = ''; $freeKey = ''; $freeKeys = @(); $messageVarId = ''
if (Test-Path -LiteralPath $licenseConfigPath) {
    foreach ($line in Get-Content -LiteralPath $licenseConfigPath) {
        $trimmed = $line.Trim()
        if ($trimmed.Length -eq 0 -or $trimmed.StartsWith('#')) { continue }
        $eq = $trimmed.IndexOf('=')
        if ($eq -gt 0) {
            $k = $trimmed.Substring(0, $eq).Trim().ToUpperInvariant()
            $v = $trimmed.Substring($eq + 1).Trim().Trim('"')
            if ($k -eq 'OWNERID' -and $v.Length -gt 0) { $ownerId = $v }
            elseif ($k -eq 'APPNAME' -and $v.Length -gt 0) { $appName = $v }
            elseif ($k -eq 'APPVERSION' -and $v.Length -gt 0) { $appVersion = $v }
            elseif ($k -eq 'MESSAGEVARID' -and $v.Length -gt 0) { $messageVarId = $v }
            elseif ($k -eq 'FREEEKEY' -or $k -eq 'FREEKEY') {
                if ($v.Length -gt 0) { $freeKey = $v; $freeKeys += $v }
            }
        } elseif ($trimmed -like 'WILLBOT-FREE-*' -or
                  ([regex]::Matches($trimmed, '-').Count -ge 4 -and $trimmed.IndexOf('=') -lt 0)) {
            # Linha nua (sem '=') que parece chave de licença: junta no pacote.
            $freeKeys += $trimmed
        }
    }
}
# Remove duplicatas e junta o pacote separado por ';' (ex.: "K1;K2;K3").
$freeKeys = @($freeKeys | Select-Object -Unique)
$freeKeysJoined = ($freeKeys -join ';')
if ($freeKeysJoined.Length -eq 0) {
    Write-Host 'Aviso: nenhuma chave gratuita (FreeKeys) configurada em assets\keyauth.config.txt — o cadastro de conta gratuita ficará bloqueado.'
} else {
    Write-Host ("Chaves FREE embutidas: " + $freeKeys.Count)
}
if ($messageVarId.Length -gt 0) {
    Write-Host 'MessageVarId configurado — canal de mensagens do desenvolvedor ativo.'
} else {
    Write-Host 'Aviso: MESSAGEVARID vazio — item "Mensagens" fica desativado.'
}
if ($ownerId.Length -gt 0 -or $appName.Length -gt 0 -or $freeKey.Length -gt 0 -or $freeKeysJoined.Length -gt 0 -or $messageVarId.Length -gt 0) {
    $gen = "// GERADO AUTOMATICAMENTE por build.ps1 a partir de assets\keyauth.config.txt. Nao editar.`r`n"
    $gen += "using System;`r`n`r`nnamespace UOPilotNew {`r`n    public static partial class LicenseConfig {`r`n"
    $gen += "        static LicenseConfig() {`r`n"
    $gen += "            OwnerId = " + ('"' + $ownerId.Replace('"','\"') + '"') + ";`r`n"
    $gen += "            AppName = " + ('"' + $appName.Replace('"','\"') + '"') + ";`r`n"
    $gen += "            AppVersion = " + ('"' + $appVersion.Replace('"','\"') + '"') + ";`r`n"
    $gen += "            FreeKey = " + ('"' + $freeKey.Replace('"','\"') + '"') + ";`r`n"
    $gen += "            FreeKeys = " + ('"' + $freeKeysJoined.Replace('"','\"') + '"') + ";`r`n"
    $gen += "            MessageVarId = " + ('"' + $messageVarId.Replace('"','\"') + '"') + ";`r`n"
    $gen += "        }`r`n    }`r`n}`r`n"
    Set-Content -LiteralPath $licenseGenPath -Value $gen -Encoding UTF8
} elseif (Test-Path -LiteralPath $licenseGenPath) {
    Remove-Item -LiteralPath $licenseGenPath -Force
}
$src = @('Program.cs','Native.cs','Model.cs','PlanProvider.cs','LicenseConfig.cs','LicenseHwid.cs','LicenseClient.cs','LicenseCache.cs','LicenseGate.cs','KeyAuthPlanProvider.cs','ActivationForm.cs','UpgradeForm.cs','AnnouncementForm.cs','LoginForm.cs','RememberMe.cs','GlobalHotkeyManager.cs','HotkeyCaptureCoordinator.cs','AutomationSupervisor.cs','HealRuleEvaluator.cs','AutomationCoordinator.cs','InputCoordinator.cs','SpellInputController.cs','AutoFishingController.cs','TrainerInputController.cs','PushLootController.cs','SlimeTrainerController.cs','BattleListDetector.cs','BattleListVision.cs','MonkTrainerController.cs','GeneralController.cs','BarNumberReader.cs','BarReader.cs','BarDetector.cs','ClientSelectionOverlay.cs','PointSelectionOverlay.cs','ToolsVision.cs','EatFoodController.cs','AlarmController.cs','MoveController.cs','Move2Controller.cs','WalkController.cs','BattleAlarmController.cs','MainForm.cs') | ForEach-Object { Join-Path $root ('src\' + $_) }
if (Test-Path -LiteralPath $licenseGenPath) { $src += $licenseGenPath }
# Ícones de navegação e marca embutidos como recursos manifest
# (gerados por assets\build-icons.ps1 e assets\build-appicon.ps1).
$embeddedDir = Join-Path $root 'assets\embedded'
$resourceDefs = @(
    @{ File='general.png';      Res='Willbot.Icons.General' },
    @{ File='heal.png';         Res='Willbot.Icons.Heal' },
    @{ File='auto-fishing.png'; Res='Willbot.Icons.AutoFishing' },
    @{ File='trainer.png';      Res='Willbot.Icons.Trainer' },
    @{ File='tools.png';        Res='Willbot.Icons.Tools' },
    @{ File='debug.png';        Res='Willbot.Icons.Debug' },
    @{ File='hotkeys.png';      Res='Willbot.Icons.Hotkeys' },
    @{ File='logo-willbot.png'; Res='Willbot.Icons.Logo' },
    @{ File='app.ico';          Res='Willbot.Icons.AppIcon' }
)
$resArgs = @()
foreach ($rd in $resourceDefs) {
    $resPath = Join-Path $embeddedDir $rd.File
    if (!(Test-Path -LiteralPath $resPath)) { throw "Ícone embutido ausente: $resPath (rode assets\build-icons.ps1 e assets\build-appicon.ps1)." }
    $resArgs += ('/resource:' + $resPath + ',' + $rd.Res)
}
$appIconPath = Join-Path $embeddedDir 'app.ico'
if (!(Test-Path -LiteralPath $appIconPath)) { throw 'Ícone do executável ausente: assets\embedded\app.ico (rode assets\build-appicon.ps1).' }
# Alvo de build (Blocker B3):
#   - Produção (padrão, sem -Smoke): NÃO define SMOKE. O executável vendido
#     não contém o construtor de bypass de login nem honra --smoke-ui.
#   - Smoke (build.ps1 -Smoke ou build-smoke.ps1): compila o MESMO código com
#     /define:SMOKE e gera build\Willbot.smoke.exe (apenas para testes/UI smoke).
$defines = @()
$outName = 'Willbot.exe'
if ($Smoke) {
    $defines += '/define:SMOKE'
    $outName = 'Willbot.smoke.exe'
}
& $csc /nologo /unsafe /target:winexe ("/win32manifest:" + $manifest) ("/win32icon:" + $appIconPath) ("/out:" + (Join-Path $out $outName)) $refArgs $resArgs $defines $src
if ($LASTEXITCODE -ne 0) { throw 'Compilação falhou.' }
Write-Host "Gerado: $out\$outName"
