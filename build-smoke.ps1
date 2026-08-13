# Compila o executável de SMOKE (build\UOPilotNew.smoke.exe) com /define:SMOKE.
# Este build contém o caminho de teste --smoke-ui e o construtor de bypass de
# login do MainForm, usados apenas pelos testes de UI. NUNCA é o exe vendido:
# para produção rode build.ps1 (sem -Smoke), que não define SMOKE.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $root 'build.ps1') -Smoke
