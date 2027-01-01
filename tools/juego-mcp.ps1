# Lanza el juego unos segundos despues, para que el MCP de Godot pueda engancharse (attach) sin pedir permiso.
# Uso: lanzar este script en segundo plano y, en la misma tanda, run_project con attach: true.
# Los flujos a comprobar estan en tests/visual/flujos-mcp.md.
param(
    [string]$Proyecto = (Join-Path (Split-Path -Parent $PSScriptRoot) "src\Game"),
    [int]$Espera = 6,
    [string]$Resolucion = "1600x900"
)

$godot = "C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
if (-not (Test-Path $godot)) { Write-Host "No existe Godot en $godot"; exit 2 }

Start-Sleep -Seconds $Espera
Start-Process -FilePath $godot -ArgumentList '--path', "`"$Proyecto`"", '--resolution', $Resolucion
