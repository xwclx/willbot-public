@echo off
setlocal enabledelayedexpansion
REM ============================================================
REM  pull.bat - Atualiza o codigo vindo do GitHub
REM  Uso: duplo clique no NOTEBOOK antes de trabalhar
REM  Baixa as mudancas mais recentes que foram enviadas do PC
REM ============================================================
cd /d "%~dp0"

echo.
echo === WILLBOT PULL - baixando do GitHub ===
echo.

where git >nul 2>nul
if errorlevel 1 goto :nogit

git rev-parse --is-inside-work-tree >nul 2>nul
if errorlevel 1 goto :notrepo

REM Detecta mudancas locais que impedem o pull
git status --porcelain > _wb_status.tmp 2>nul
set HASLOCAL=0
for /f %%L in (_wb_status.tmp) do set HASLOCAL=1
del _wb_status.tmp >nul 2>nul
if "!HASLOCAL!"=="1" goto :localchanges

:doPull
git pull origin main
if errorlevel 1 goto :erro
if "!OP!"=="2" (
  echo Tentando reaplicar suas mudancas guardadas...
  git stash pop
  if errorlevel 1 echo [AVISO] Conflito ao reaplicar - resolva manualmente com 'git status'.
)
echo.
echo === OK! Codigo atualizado do GitHub. ===
echo.
pause
exit /b 0

:localchanges
echo [ATENCAO] Ha mudancas locais que impedem o pull:
echo.
git status --short
echo.
echo Escolha:
echo   1 = Descarta so o .gitignore local (recomendado se voce nao editou)
echo   2 = Guarda tudo (stash) e tenta reaplicar depois do pull
echo   3 = Cancelar
set /p OP=Escolha (1/2/3):
if "!OP!"=="1" (
  git checkout -- .gitignore
  echo .gitignore restaurado. Continuando...
  goto doPull
)
if "!OP!"=="2" (
  git stash
  echo Mudancas guardadas. Continuando...
  goto doPull
)
echo Cancelado.
pause
exit /b 1

:nogit
echo [ERRO] Git nao instalado.
echo Instale com:  winget install Git.Git
pause
exit /b 1

:notrepo
echo [ERRO] Esta pasta NAO e o repositorio willbot.
echo.
echo Se ainda nao clonou, rode uma vez:
echo   git clone https://github.com/xwclx/willbot.git
echo Depois entre na pasta willbot e rode o pull.bat de novo.
pause
exit /b 1

:erro
echo.
echo [ERRO] Falha ao baixar. Confira:
echo   - Conectado a internet?
echo   - Login do GitHub correto? (git config --global credential.helper manager)
echo   - Veja a mensagem de erro acima.
echo.
pause
exit /b 1