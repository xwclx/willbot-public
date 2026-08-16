@echo off
REM ============================================================
REM  abrir.bat - Compila e abre o Willbot (1 duplo clique)
REM  Uso: duplo clique neste arquivo
REM  Sempre use este arquivo (NUNCA abra o .exe direto),
REM  para garantir que voce esta usando a versao nova do codigo.
REM ============================================================
cd /d "%~dp0"

echo.
echo === Compilando Willbot (build.ps1)... ===
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1
if errorlevel 1 goto :erro

echo.
echo === Build OK! Abrindo Willbot... ===
echo.
start "" "%~dp0build\UOPilotNew.exe"
exit /b 0

:erro
echo.
echo [ERRO] Falha na compilacao. Veja a mensagem acima.
echo.
pause
exit /b 1