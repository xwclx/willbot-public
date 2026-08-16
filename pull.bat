@echo off
REM ============================================================
REM  pull.bat - Atualiza o codigo vindo do GitHub
REM  Uso: duplo clique no NOTEBOOK antes de trabalhar
REM  Baixa as mudancas mais recentes que foram enviadas do PC
REM ============================================================
cd /d "%~dp0"

echo.
echo === WILLBOT PULL - baixando do GitHub ===
echo.

git pull origin main
if errorlevel 1 goto :erro

echo.
echo === OK! Codigo atualizado do GitHub. ===
echo.
pause
exit /b 0

:erro
echo.
echo [ERRO] Falha ao baixar. Confira:
echo   - Conectado a internet?
echo   - Login do GitHub correto?
echo   - Voce tem mudancas locais nao salvas? (rode sync.bat no PC antes)
echo.
pause
exit /b 1