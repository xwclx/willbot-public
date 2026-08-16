@echo off
REM ============================================================
REM  sync.bat - Envia o codigo para o GitHub (commit + push)
REM  Uso: duplo clique neste arquivo no PC principal
REM  O GitHub pedira usuario/senha na primeira vez (janela do Git)
REM ============================================================
cd /d "%~dp0"

echo.
echo === WILLBOT SYNC - enviando para o GitHub ===
echo.

git add -A
if errorlevel 1 goto :erro

REM Pede uma descricao curta (ex.: "arrumei o alarme 2")
set /p MSG="Descricao do que mudou (Enter para padrao): "
if "%MSG%"=="" set MSG=atualizacao willbot

git commit -m "%MSG%"
if errorlevel 1 goto :erro_commit

git push origin main
if errorlevel 1 goto :erro

echo.
echo === OK! Codigo enviado para o GitHub. ===
echo.
pause
exit /b 0

:erro_commit
echo.
echo [AVISO] Nada para enviar (nenhuma mudanca para commitar) ou commit falhou.
echo Se nao houver mudancas, o projeto ja esta sincronizado.
echo.
pause
exit /b 0

:erro
echo.
echo [ERRO] Falha no push. Confira:
echo   - Conectado a internet?
echo   - Login do GitHub correto (janela que abriu)?
echo   - Veja a mensagem de erro acima.
echo.
pause
exit /b 1