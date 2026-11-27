# SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1.1
# Copia la base (o las partes pedidas) a prototypes/<slug>/ y anota la versión en BASE-VERSION.txt.
# Se copia, nunca se referencia en vivo. Uso (ruta literal del script, desde cualquier sitio):
#   powershell -NoProfile -File "C:\GameDev\The Grass\prototypes\base\scripts\nuevo-spike.ps1" -Slug spike-xxx -Partes banco,valle,godot
# Estructura resultante: <slug>/sim (banco), <slug>/sim/valle (carga del valle), <slug>/godot (plantilla Godot).
param(
    [Parameter(Mandatory = $true)][ValidatePattern('^[a-z0-9][a-z0-9-]*$')][string]$Slug,
    [string[]]$Partes = @('banco', 'valle', 'godot')
)
$ErrorActionPreference = 'Stop'
# Con "powershell -File" una lista con comas llega como una sola cadena: se divide.
$Partes = @($Partes | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
foreach ($parte in $Partes) {
    if (@('banco', 'valle', 'godot') -notcontains $parte) { throw "Parte desconocida '$parte': usa banco, valle o godot." }
}
$base = Split-Path -Parent $PSScriptRoot
$destino = Join-Path (Split-Path -Parent $base) $Slug
$version = (Get-Content -Raw (Join-Path $base 'VERSION')).Trim()

if ((Test-Path $destino) -and (Get-ChildItem $destino -Force | Select-Object -First 1)) {
    throw "prototypes/$Slug ya existe y no está vacío: no se sobrescribe."
}
if ($Partes -contains 'valle' -and $Partes -notcontains 'banco') {
    throw "La carga 'valle' necesita 'banco' (Rng, Json, Hash): pide también -Partes banco,valle."
}

$excluir = @('bin', 'obj', '.godot', '.mono', 'resultados', 'addons')
function Copy-Pieza([string]$origen, [string]$hasta) {
    New-Item -ItemType Directory -Force $hasta | Out-Null
    Get-ChildItem $origen -Force | Where-Object { $excluir -notcontains $_.Name } | ForEach-Object {
        if ($_.PSIsContainer) { Copy-Pieza $_.FullName (Join-Path $hasta $_.Name) }
        else { Copy-Item $_.FullName (Join-Path $hasta $_.Name) }
    }
}

if ($Partes -contains 'banco') { Copy-Pieza (Join-Path $base 'banco') (Join-Path $destino 'sim') }
if ($Partes -contains 'valle') { Copy-Pieza (Join-Path $base 'cargas\valle') (Join-Path $destino 'sim\valle') }
if ($Partes -contains 'godot') { Copy-Pieza (Join-Path $base 'godot') (Join-Path $destino 'godot') }
New-Item -ItemType Directory -Force (Join-Path $destino 'resultados') | Out-Null

$lineas = @("base=prototypes/base", "version=$version", "partes=$($Partes -join ',')", "copiada=$(Get-Date -Format 'yyyy-MM-dd')")
Set-Content -Path (Join-Path $destino 'BASE-VERSION.txt') -Value $lineas
Write-Host "Base $version copiada a prototypes/$Slug (partes: $($Partes -join ', ')). Anota la versión en la ficha del spike."
