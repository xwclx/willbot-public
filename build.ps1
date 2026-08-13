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
$refs = @('System.Windows.Forms.dll','System.Drawing.dll','System.Xml.dll','System.Core.dll','System.Runtime.Serialization.dll')
$refArgs = $refs | ForEach-Object { '/r:' + $_ }
$manifest = Join-Path $root 'app.manifest'
if (!(Test-Path -LiteralPath $manifest)) { throw 'app.manifest não foi encontrado.' }
    $src = @('Program.cs','Native.cs','Model.cs','PlanProvider.cs','LicenseConfig.cs','LicenseHwid.cs','LicenseClient.cs','LicenseCache.cs','LicenseGate.cs','KeyAuthPlanProvider.cs','ActivationForm.cs','GlobalHotkeyManager.cs','HotkeyCaptureCoordinator.cs','AutomationSupervisor.cs','HealRuleEvaluator.cs','AutomationCoordinator.cs','InputCoordinator.cs','SpellInputController.cs','AutoFishingController.cs','TrainerInputController.cs','PushLootController.cs','SlimeTrainerController.cs','BattleListDetector.cs','BattleListVision.cs','MonkTrainerController.cs','GeneralController.cs','BarNumberReader.cs','BarReader.cs','BarDetector.cs','ClientSelectionOverlay.cs','PointSelectionOverlay.cs','MainForm.cs') | ForEach-Object { Join-Path $root ('src\' + $_) }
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
& $csc /nologo /unsafe /target:winexe ("/win32manifest:" + $manifest) ("/win32icon:" + $appIconPath) ("/out:" + (Join-Path $out 'UOPilotNew.exe')) $refArgs $resArgs $src
if ($LASTEXITCODE -ne 0) { throw 'Compilação falhou.' }
Write-Host "Gerado: $out\UOPilotNew.exe"
