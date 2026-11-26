@echo off
rem Lanzador aislado de Claude Code para el proyecto "The Grass".
rem Sesion principal (integradora):  tools\claude-grass.cmd
rem Modo admin (solo la principal):  tools\claude-grass.cmd admin
rem Sesion en paralelo:              tools\claude-grass.cmd <nombre>
rem   Crea o reutiliza el worktree .claude\worktrees\<nombre>, en la rama sesion/<nombre>
rem   sacada de main. Reglas: .claude\rules\sesiones.md.

setlocal
rem %~dp0 se guarda aquí: después del bucle de argumentos deja de ser la carpeta de este script.
set "ROOT=%~dp0"

set "CLAUDE_CONFIG_DIR=C:\GameDev\.claude-grass"
set "GRASS_ADMIN="
set "SESION="

:args
if "%~1"=="" goto run
if /i "%~1"=="admin" (
    set "GRASS_ADMIN=1"
) else (
    set "SESION=%~1"
)
shift
goto args

:run
if defined SESION if defined GRASS_ADMIN (
    echo El modo admin solo se usa en la sesion principal.
    exit /b 1
)

cd /d "%ROOT%.."

if not defined SESION goto main

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%preparar-sesion.ps1" -Nombre "%SESION%"
if errorlevel 1 exit /b 1
cd /d "%ROOT%..\.claude\worktrees\%SESION%"
claude -n "grass-%SESION%" --model sonnet --setting-sources project,local --strict-mcp-config --mcp-config .mcp.json --permission-mode bypassPermissions
goto end

:main
claude -n "grass-main" --model sonnet --setting-sources project,local --strict-mcp-config --mcp-config .mcp.json --permission-mode bypassPermissions

:end
endlocal
