@echo off
rem Lanzador aislado de Claude Code para el proyecto "The Grass".
rem Modo diario:  tools\claude-grass.cmd
rem Modo admin:   tools\claude-grass.cmd admin   (instalacion y cambios de configuracion)

setlocal

set "CLAUDE_CONFIG_DIR=C:\GameDev\.claude-grass"

if /i "%~1"=="admin" (
    set "GRASS_ADMIN=1"
)

cd /d "%~dp0.."

claude --setting-sources project,local --strict-mcp-config --mcp-config .mcp.json --permission-mode bypassPermissions

endlocal
