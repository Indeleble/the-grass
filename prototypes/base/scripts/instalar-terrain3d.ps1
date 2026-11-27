# SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
# Descarga la versión fijada de Terrain3D (MIT) a <slug>/godot/addons/terrain_3d. No se versiona (59 MB; ver .gitignore).
# Uso: powershell -NoProfile -File "C:\GameDev\The Grass\prototypes\base\scripts\instalar-terrain3d.ps1" -Slug spike-xxx
param(
    [Parameter(Mandatory = $true)][ValidatePattern('^[a-z0-9][a-z0-9-]*$')][string]$Slug,
    [string]$Version = '1.1.0-stable'
)
$ErrorActionPreference = 'Stop'
$prototipos = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$godot = Join-Path (Join-Path $prototipos $Slug) 'godot'
if (-not (Test-Path (Join-Path $godot 'project.godot'))) { throw "No existe prototypes/$Slug/godot/project.godot (copia antes la parte godot con nuevo-spike.ps1)." }

# Descarga y extracción en una carpeta propia y vacía dentro del spike; se borra al terminar.
$trabajo = Join-Path (Join-Path $prototipos $Slug) '.descarga-terrain3d'
if (Test-Path $trabajo) { Remove-Item -Recurse -Force $trabajo }
New-Item -ItemType Directory $trabajo | Out-Null
try {
    $zip = Join-Path $trabajo "Terrain3D_v$Version.zip"
    $url = "https://github.com/TokisanGames/Terrain3D/releases/download/v$Version/Terrain3D_v$Version.zip"
    Invoke-WebRequest -Uri $url -OutFile $zip
    $extraido = Join-Path $trabajo 'x'
    Expand-Archive -Path $zip -DestinationPath $extraido
    $origen = Join-Path $extraido 'addons\terrain_3d'
    if (-not (Test-Path $origen)) { throw "El zip no contiene addons/terrain_3d (cambió el formato de la release?)." }
    $destinoAddons = Join-Path $godot 'addons'
    New-Item -ItemType Directory -Force $destinoAddons | Out-Null
    Copy-Item -Recurse -Force $origen (Join-Path $destinoAddons 'terrain_3d')
    Write-Host "Terrain3D $Version instalado en prototypes/$Slug/godot/addons/terrain_3d (no se versiona)."
}
finally { Remove-Item -Recurse -Force $trabajo -ErrorAction SilentlyContinue }
