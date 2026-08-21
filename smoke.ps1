param([string]$AppPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$manifestPath = Join-Path $root 'app.manifest'
$buildSource = [System.IO.File]::ReadAllText((Join-Path $root 'build.ps1'),[System.Text.Encoding]::UTF8)
if (!(Test-Path -LiteralPath $manifestPath)) { throw 'app.manifest ausente.' }
$manifestSource = [System.IO.File]::ReadAllText($manifestPath,[System.Text.Encoding]::UTF8)
if ($manifestSource -notmatch '<requestedExecutionLevel\s+level="asInvoker"' -or $manifestSource -notmatch '<dpiAware[^>]*>true</dpiAware>' -or $buildSource -notmatch '/win32manifest:') { throw 'Manifest DPI-aware/asInvoker ou integração /win32manifest ausente.' }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$captureTest = Join-Path $env:TEMP 'Willbot.HotkeyCaptureCoordinatorSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $captureTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\GlobalHotkeyManager.cs') (Join-Path $root 'src\GeneralController.cs') (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\HotkeyCaptureCoordinator.cs') (Join-Path $root 'tests\HotkeyCaptureCoordinatorSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação coordinator de captura falhou.' }; & $captureTest; if ($LASTEXITCODE -ne 0) { throw 'Coordinator de captura falhou.' }
$hotkeyTest = Join-Path $env:TEMP 'Willbot.GlobalHotkeyManagerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $hotkeyTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\GeneralController.cs') (Join-Path $root 'src\GlobalHotkeyManager.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'tests\GlobalHotkeyManagerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação hotkey manager falhou.' }; & $hotkeyTest; if ($LASTEXITCODE -ne 0) { throw 'Hotkey manager falhou.' }
$editionTest = Join-Path $env:TEMP 'Willbot.EditionGateSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $editionTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\PlanProvider.cs') (Join-Path $root 'tests\EditionGateSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke EditionGate falhou.' }
& $editionTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke EditionGate falhou.' }
$rememberTest = Join-Path $env:TEMP 'Willbot.RememberMeSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $rememberTest) /r:System.Security.dll (Join-Path $root 'src\RememberMe.cs') (Join-Path $root 'tests\RememberMeSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke RememberMe falhou.' }
& $rememberTest (Join-Path $env:TEMP 'willbot-remember-smoke.dat')
if ($LASTEXITCODE -ne 0) { throw 'Smoke RememberMe falhou.' }
$licenseTest = Join-Path $env:TEMP 'Willbot.LicenseSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $licenseTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll /r:System.Runtime.Serialization.dll (Join-Path $root 'src\PlanProvider.cs') (Join-Path $root 'src\LicenseConfig.cs') (Join-Path $root 'src\LicenseHwid.cs') (Join-Path $root 'src\LicenseClient.cs') (Join-Path $root 'src\LicenseCache.cs') (Join-Path $root 'src\LicenseGate.cs') (Join-Path $root 'src\KeyAuthPlanProvider.cs') (Join-Path $root 'tests\LicenseSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke License falhou.' }
& $licenseTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke License falhou.' }
$supervisorTest = Join-Path $env:TEMP 'Willbot.AutomationSupervisorSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $supervisorTest) (Join-Path $root 'src\AutomationSupervisor.cs') (Join-Path $root 'tests\AutomationSupervisorSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação supervisor falhou.' }; & $supervisorTest; if ($LASTEXITCODE -ne 0) { throw 'Supervisor falhou.' }
$healTest = Join-Path $env:TEMP 'Willbot.HealRuleEvaluatorSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $healTest) /r:System.Windows.Forms.dll /r:System.Xml.dll (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\HealRuleEvaluator.cs') (Join-Path $root 'tests\HealRuleEvaluatorSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do Heal evaluator falhou.' }
& $healTest
if ($LASTEXITCODE -ne 0) { throw 'Heal evaluator falhou.' }
$barTest = Join-Path $env:TEMP 'Willbot.BarReadingSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $barTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\BarNumberReader.cs') (Join-Path $root 'src\BarReader.cs') (Join-Path $root 'tests\BarReadingSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke de barras falhou.' }
& $barTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke sintético de barras falhou.' }
$test = Join-Path $env:TEMP 'Willbot.PersistenceSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $test) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\ToolsVision.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\AutoFishingController.cs') (Join-Path $root 'tests\PersistenceSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke falhou.' }
& $test (Join-Path $env:TEMP 'willbot-smoke.xml')
if ($LASTEXITCODE -ne 0) { throw 'Smoke falhou.' }
$trainerTest = Join-Path $env:TEMP 'Willbot.TrainerPhase1Smoke.exe'
& $csc /nologo /unsafe /target:exe ("/out:" + $trainerTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\BattleListDetector.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'tests\TrainerPhase1Smoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke Trainer fase 1 falhou.' }
& $trainerTest (Join-Path $env:TEMP 'willbot-trainer-smoke.xml')
if ($LASTEXITCODE -ne 0) { throw 'Smoke Trainer fase 1 falhou.' }
$pushLootTest = Join-Path $env:TEMP 'Willbot.PushLootControllerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $pushLootTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\PushLootController.cs') (Join-Path $root 'tests\PushLootControllerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke Push Loot controller falhou.' }
& $pushLootTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke Push Loot controller falhou.' }
$monkTest = Join-Path $env:TEMP 'Willbot.MonkTrainerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $monkTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\BattleListVision.cs') (Join-Path $root 'tests\MonkTrainerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke Monk falhou.' }
& $monkTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke sintético Monk falhou.' }
$monkControllerTest = Join-Path $env:TEMP 'Willbot.MonkControllerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $monkControllerTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\BattleListVision.cs') (Join-Path $root 'src\MonkTrainerController.cs') (Join-Path $root 'tests\MonkControllerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke controller Monk falhou.' }
& $monkControllerTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke controller Monk falhou.' }
$slimeTest = Join-Path $env:TEMP 'Willbot.SlimeAmmoSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $slimeTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\SlimeTrainerController.cs') (Join-Path $root 'tests\SlimeAmmoSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke Slime/Munição falhou.' }
& $slimeTest (Join-Path $env:TEMP 'willbot-slime-smoke.xml')
if ($LASTEXITCODE -ne 0) { throw 'Smoke Slime/Munição falhou.' }
$reviewTest = Join-Path $env:TEMP 'Willbot.ReviewBlockersSmoke2.exe'
& $csc /nologo /target:exe ("/out:" + $reviewTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\SlimeTrainerController.cs') (Join-Path $root 'tests\ReviewBlockersSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke de blockers do review falhou.' }
& $reviewTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke de blockers do review falhou.' }
$generalTest = Join-Path $env:TEMP 'Willbot.GeneralControllerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $generalTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\GeneralController.cs') (Join-Path $root 'tests\GeneralControllerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke GeneralController falhou.' }
& $generalTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke GeneralController falhou.' }
$toolsVisionTest = Join-Path $env:TEMP 'Willbot.ToolsVisionSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $toolsVisionTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\ToolsVision.cs') (Join-Path $root 'tests\ToolsVisionSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke ToolsVision (RegionChangeDetector) falhou.' }
& $toolsVisionTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke ToolsVision (RegionChangeDetector) falhou.' }
$eatFoodTest = Join-Path $env:TEMP 'Willbot.EatFoodControllerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $eatFoodTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\ToolsVision.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\EatFoodController.cs') (Join-Path $root 'tests\EatFoodControllerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke Eat Food controller falhou.' }
& $eatFoodTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke Eat Food controller falhou.' }
$alarmTest = Join-Path $env:TEMP 'Willbot.AlarmControllerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $alarmTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\ToolsVision.cs') (Join-Path $root 'src\AlarmController.cs') (Join-Path $root 'tests\AlarmControllerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke Alarme falhou.' }
& $alarmTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke Alarme falhou.' }
$moveTest = Join-Path $env:TEMP 'Willbot.MoveControllerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $moveTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\ToolsVision.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\GeneralController.cs') (Join-Path $root 'src\AlarmController.cs') (Join-Path $root 'src\MoveController.cs') (Join-Path $root 'tests\MoveControllerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke Move falhou.' }
& $moveTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke Move falhou.' }
$walkTest = Join-Path $env:TEMP 'Willbot.WalkControllerSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $walkTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'src\GeneralController.cs') (Join-Path $root 'src\WalkController.cs') (Join-Path $root 'tests\WalkControllerSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke Walk falhou.' }
& $walkTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke Walk falhou.' }
# Blocker B3: dois executáveis. Produção (Willbot.exe, compilado SEM SMOKE)
# para os smokes de reflexão/segurança; smoke (Willbot.smoke.exe,
# /define:SMOKE via build.ps1 -Smoke) para o --smoke-ui da UI e para o fallback
# local de hotkeys que usa o bypass de login.
$prodApp = if ([string]::IsNullOrEmpty($AppPath)) { Join-Path $root 'build\Willbot.exe' } else { $AppPath }
$smokeApp = Join-Path $root 'build\Willbot.smoke.exe'
if (!(Test-Path -LiteralPath $smokeApp)) {
    Write-Host 'Executável smoke ausente (build\Willbot.smoke.exe). Compilando build.ps1 -Smoke...'
    & (Join-Path $root 'build.ps1') -Smoke
    if (!(Test-Path -LiteralPath $smokeApp)) { throw 'build.ps1 -Smoke não gerou build\Willbot.smoke.exe.' }
}

function Invoke-AppWithTimeout {
    param([string]$FilePath, [string[]]$ArgumentList, [int]$TimeoutSeconds)
    $p = Start-Process -FilePath $FilePath -ArgumentList $ArgumentList -PassThru
    if (-not $p.WaitForExit($TimeoutSeconds * 1000)) {
        try { $p.Kill() } catch { }
        throw "Processo não encerrou em ${TimeoutSeconds}s: $FilePath"
    }
    return $p.ExitCode
}
$hookTest = Join-Path $env:TEMP 'Willbot.F12HookSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $hookTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'tests\F12HookSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke F12 hook falhou.' }
& $hookTest $prodApp
if ($LASTEXITCODE -ne 0) { throw 'Smoke F12 hook falhou.' }
if (!(Test-Path -LiteralPath $prodApp)) { throw 'Execute build.ps1 antes dos smokes de MainForm/UI.' }
$securityTest = Join-Path $env:TEMP 'Willbot.SecurityBlockersSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $securityTest) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll (Join-Path $root 'src\Native.cs') (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\AutomationCoordinator.cs') (Join-Path $root 'src\InputCoordinator.cs') (Join-Path $root 'src\SpellInputController.cs') (Join-Path $root 'src\TrainerInputController.cs') (Join-Path $root 'tests\SecurityBlockersSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke de blockers falhou.' }
& $securityTest
if ($LASTEXITCODE -ne 0) { throw 'Smoke de blockers de segurança falhou.' }
# MainForm/security roda contra o executável de PRODUÇÃO (sem SMOKE): o smoke
# verifica que o construtor de bypass de login NÃO existe no exe vendido.
$mainSecurityTest = Join-Path (Split-Path -Parent $prodApp) 'Willbot.MainFormSecuritySmoke.exe'
& $csc /nologo /target:exe ("/out:" + $mainSecurityTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Security.dll ("/r:" + $prodApp) (Join-Path $root 'tests\MainFormSecuritySmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke MainForm/security falhou.' }
& $mainSecurityTest $prodApp
if ($LASTEXITCODE -ne 0) { throw 'Smoke MainForm/security falhou.' }
# KeyAuth desativado (sem venda): o exe de produção abre Premium sem login,
# libera Tools/Heal/Trainer etc. (Trainer é módulo Premium normal) e esconde a
# faixa de ativação/expiração.
$keyAuthDisabledTest = Join-Path (Split-Path -Parent $prodApp) 'Willbot.KeyAuthDisabledSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $keyAuthDisabledTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Security.dll ("/r:" + $prodApp) (Join-Path $root 'tests\KeyAuthDisabledSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke KeyAuth desativado falhou.' }
& $keyAuthDisabledTest $prodApp
if ($LASTEXITCODE -ne 0) { throw 'Smoke KeyAuth desativado falhou.' }
# Segurança de hotkeys globais no MainForm: tecla de digitação sem modificador
# (ex.: "1"/VK 0x31) é bloqueada na carga, no apply e no validate; Ctrl+1 ok.
$dangerHotkeyTest = Join-Path (Split-Path -Parent $prodApp) 'Willbot.MainFormDangerousHotkeySmoke.exe'
& $csc /nologo /target:exe ("/out:" + $dangerHotkeyTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll ("/r:" + $prodApp) (Join-Path $root 'tests\MainFormDangerousHotkeySmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke de hotkey perigosa falhou.' }
& $dangerHotkeyTest $prodApp
if ($LASTEXITCODE -ne 0) { throw 'Smoke de hotkey perigosa falhou.' }
# Fallback local de hotkeys usa o bypass de login do build SMOKE (não existe em
# produção; por isso o smoke exige o executável smoke).
$localCaptureTest = Join-Path (Split-Path -Parent $smokeApp) 'Willbot.MainFormLocalHotkeyFallbackSmoke.exe'
& $csc /nologo /target:exe ("/out:" + $localCaptureTest) /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll ("/r:" + $smokeApp) (Join-Path $root 'tests\MainFormLocalHotkeyFallbackSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do smoke fallback local MainForm falhou.' }
& $localCaptureTest $smokeApp
if ($LASTEXITCODE -ne 0) { throw 'Smoke fallback local MainForm falhou.' }
$metrics = Join-Path $env:TEMP 'willbot-ui-metrics.txt'
$screenshot = Join-Path $env:TEMP 'willbot-ui-smoke.png'
if (Test-Path -LiteralPath $metrics) { Remove-Item -LiteralPath $metrics -Force }
if (Test-Path -LiteralPath $screenshot) { Remove-Item -LiteralPath $screenshot -Force }
if (Test-Path -LiteralPath ($metrics + '.error')) { Remove-Item -LiteralPath ($metrics + '.error') -Force }
# UI smoke usa o executável SMOKE (contém o caminho de teste --smoke-ui).
$smokeExit = Invoke-AppWithTimeout -FilePath $smokeApp -ArgumentList @('--smoke-ui', $metrics, $screenshot) -TimeoutSeconds 90
if ($smokeExit -ne 0 -or !(Test-Path -LiteralPath $metrics) -or !(Test-Path -LiteralPath $screenshot)) { throw 'Smoke de abertura/fechamento/captura da UI falhou.' }
# Blocker B3: produção NÃO pode honrar --smoke-ui (pular login). Deve fechar/
# ignorar sem abrir o app nem gerar métricas/screenshots.
$prodMetrics = Join-Path $env:TEMP 'willbot-prod-ui-metrics.txt'
$prodScreenshot = Join-Path $env:TEMP 'willbot-prod-ui-smoke.png'
if (Test-Path -LiteralPath $prodMetrics) { Remove-Item -LiteralPath $prodMetrics -Force }
if (Test-Path -LiteralPath $prodScreenshot) { Remove-Item -LiteralPath $prodScreenshot -Force }
if (Test-Path -LiteralPath ($prodMetrics + '.error')) { Remove-Item -LiteralPath ($prodMetrics + '.error') -Force }
$prodExit = Invoke-AppWithTimeout -FilePath $prodApp -ArgumentList @('--smoke-ui', $prodMetrics, $prodScreenshot) -TimeoutSeconds 20
if ($prodExit -ne 0) { throw "Willbot.exe --smoke-ui em produção deveria fechar com exit 0 (ignorar), mas retornou $prodExit." }
if ((Test-Path -LiteralPath $prodMetrics) -or (Test-Path -LiteralPath ($prodMetrics + '.error'))) { throw 'Produção gerou métricas --smoke-ui: caminho de smoke não isolado do exe vendido.' }
if (Test-Path -LiteralPath $prodScreenshot) { throw 'Produção gerou screenshot --smoke-ui: caminho de smoke não isolado do exe vendido.' }
Write-Host 'SMOKE B3 OK: Willbot.exe --smoke-ui em produção fecha/ignora sem abrir o app.'
$layout = Get-Content -LiteralPath $metrics -Raw
$mainSource = [System.IO.File]::ReadAllText((Join-Path $root 'src\MainForm.cs'),[System.Text.Encoding]::UTF8)
Remove-Item -LiteralPath $metrics -Force
if ($layout -notmatch 'DefaultWidth=330' -or $layout -notmatch 'DefaultSize=330x720' -or $layout -notmatch 'MinWidth=320' -or $layout -notmatch 'MaxWidth=None' -or $layout -notmatch 'ActualWidth=320' -or $layout -notmatch 'NavCount=7' -or $layout -notmatch 'NavOrder=General,Heal,Auto Fishing,Trainer,Tools,Hotkeys,Debug' -or $layout -notmatch 'SelectedNav=Auto Fishing' -or $layout -notmatch 'NavigableDestinations=7' -or $layout -notmatch 'VisiblePanelCount=1' -or $layout -notmatch 'VisiblePanel=Auto Fishing' -or $layout -notmatch 'Pages=7' -or $layout -notmatch 'InteractiveClipped=0' -or $layout -notmatch 'PagesWithoutClipping=7' -or $layout -notmatch 'EndReachablePages=7' -or $layout -notmatch 'HorizontalScroll=False' -or $layout -notmatch 'Footer=False' -or $layout -notmatch 'TrainerRunning=False' -or $layout -notmatch 'DpiAwareManifest=True') { throw "Smoke de navegação/Trainer falhou: $layout" }
if ($layout -notmatch 'ContentWidth=(\d+)' -or [int]$Matches[1] -lt 285) { throw "Smoke encontrou largura de conteúdo abaixo de 285: $layout" }
if ($mainSource -match 'Teste de Pixel' -or $mainSource -match 'IsPixelOnly') { throw 'Smoke encontrou resíduo de Teste de Pixel.' }
if ($mainSource -match '(?i)capacity|\bCAP\b') { throw 'Smoke encontrou resíduo de CAP no MainForm.' }
if ($mainSource -match 'Push Gold|GoldDestination|GoldSearchRegion|goldEnable|goldRegionState|goldDestinationState|SetGoldEnableOff|BuildTrainerGold') { throw 'Smoke encontrou resíduo morto de Push Gold no MainForm.' }
if ($mainSource -notmatch 'pushStopped=StopPushLoot\("troca de alvo/perfil"\)' -or $mainSource -notmatch 'if\(!pushStopped\|\|!fishingStopped' -or $mainSource -notmatch 'target=oldTarget;targetPid=oldPid;currentProfile=oldProfile' -or $mainSource -notmatch 'SetMasterIntent\(healIntent\);ReconcileHealState') { throw 'Attach two-phase/rollback Heal e gate Push Loot ausentes ou incompletos.' }
if ($mainSource -match 'Native\.SendInput' -or $mainSource -notmatch 'spellInputController\.Start' -or $mainSource -notmatch 'spellInputController\.Send' -or $mainSource -notmatch 'AutomationMode\.Spells|SpellInputController' -or $mainSource -notmatch 'CR\u00CDTICA:.+libera\u00E7\u00E3o do mouse n\u00E3o confirmada') { throw 'Smoke de integracao MainForm/Magias/F12 falhou: caminho direto, coordinator ou status critico ausente.' }
$shotBase=Join-Path (Split-Path -Parent $screenshot) ([System.IO.Path]::GetFileNameWithoutExtension($screenshot))
$requiredScreenshots=@();foreach($page in @('general','heal','fishing','trainer','tools','debug','hotkeys')){$requiredScreenshots+=($shotBase+'-330-'+$page+'.png');$requiredScreenshots+=($shotBase+'-320-'+$page+'-top.png');$requiredScreenshots+=($shotBase+'-320-'+$page+'-end.png')};$requiredScreenshots+=$screenshot
foreach($requiredScreenshot in $requiredScreenshots){if(!(Test-Path -LiteralPath $requiredScreenshot)){throw "Screenshot obrigatória ausente: $requiredScreenshot"}}
Write-Host "SMOKE UI OK: $layout; Screenshot=$screenshot"
