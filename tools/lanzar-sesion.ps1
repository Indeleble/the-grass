<#
Lanza una sesión de Claude Code sin ventana (claude -p) y registra lo que consume.

Uso (desde la sesión principal):
  powershell -NoProfile -File "C:\GameDev\The Grass\tools\lanzar-sesion.ps1" -Nombre <sesion> -Prompt <archivo-del-prompt> -Salida <archivo-del-informe> [-Modelo sonnet|fable|opus|haiku] [-Admin]

- Sin -Admin: la sesión corre en su worktree .claude\worktrees\<Nombre> (hay que prepararlo antes con preparar-sesion.ps1 y reclamar sus rutas).
- Con -Admin: corre en la raíz, en main y con GRASS_ADMIN=1 (modo admin: edita documentos aprobados). Solo la sesión principal.
- El texto final de la sesión (su «Informe de sesión») se guarda en -Salida.
- Cada lanzamiento añade una fila a production/informes/metricas/uso-de-sesiones.csv con tokens, coste y turnos
  (los lee del JSON que devuelve claude -p --output-format json).
#>
param(
    [Parameter(Mandatory = $true)][string]$Nombre,
    [Parameter(Mandatory = $true)][string]$Prompt,
    [Parameter(Mandatory = $true)][string]$Salida,
    [string]$Modelo = 'sonnet',
    [switch]$Admin
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$utf8 = New-Object System.Text.UTF8Encoding($false)
$OutputEncoding = $utf8
[Console]::OutputEncoding = $utf8

if (-not (Test-Path -LiteralPath $Prompt)) { throw "No existe el prompt: $Prompt" }

if ($Admin) {
    $dir = $raiz
    $env:GRASS_ADMIN = '1'
} else {
    $dir = Join-Path $raiz (Join-Path '.claude\worktrees' $Nombre)
    $env:GRASS_ADMIN = ''
}
if (-not (Test-Path -LiteralPath $dir)) { throw "No existe el directorio de la sesión: $dir" }
$env:CLAUDE_CONFIG_DIR = 'C:\GameDev\.claude-grass'

$inicio = Get-Date
Push-Location $dir
try {
    $bruto = Get-Content -Raw -Encoding UTF8 -LiteralPath $Prompt |
        & claude -p -n "grass-$Nombre" --model $Modelo --setting-sources project,local --strict-mcp-config --mcp-config .mcp.json --permission-mode bypassPermissions --output-format json 2>&1 |
        Out-String
} finally {
    Pop-Location
    $env:GRASS_ADMIN = ''
}

try {
    $r = $bruto | ConvertFrom-Json
} catch {
    [System.IO.File]::WriteAllText($Salida, "No se pudo leer la salida de claude como JSON:`n`n$bruto", $utf8)
    Write-Output "ERROR: salida no valida; guardada tal cual en $Salida"
    exit 1
}

[System.IO.File]::WriteAllText($Salida, [string]$r.result, $utf8)

$u = $r.usage
$subagentes = 0
if ($r.subagent_stats -and $r.subagent_stats.spawned) { $subagentes = $r.subagent_stats.spawned }
$inv = [System.Globalization.CultureInfo]::InvariantCulture
$fila = @(
    $inicio.ToString('yyyy-MM-dd HH:mm'),
    $Nombre,
    $Modelo,
    $r.num_turns,
    $u.input_tokens,
    $u.cache_creation_input_tokens,
    $u.cache_read_input_tokens,
    $u.output_tokens,
    ([double]$r.total_cost_usd).ToString('0.0000', $inv),
    [math]::Round($r.duration_ms / 1000),
    $subagentes
) -join ','

$csv = Join-Path $raiz 'production\informes\metricas\uso-de-sesiones.csv'
$carpeta = Split-Path -Parent $csv
if (-not (Test-Path -LiteralPath $carpeta)) { New-Item -ItemType Directory -Path $carpeta | Out-Null }
if (-not (Test-Path -LiteralPath $csv)) {
    [System.IO.File]::WriteAllText($csv, "fecha,sesion,modelo,turnos,entrada,cache_escritura,cache_lectura,salida,coste_usd,duracion_s,subagentes`n", $utf8)
}
[System.IO.File]::AppendAllText($csv, $fila + "`n", $utf8)

Write-Output ("Sesion {0} terminada: {1} turnos, entrada {2}, cache escrita {3}, cache leida {4}, salida {5}, coste {6} USD. Informe en {7}" -f `
    $Nombre, $r.num_turns, $u.input_tokens, $u.cache_creation_input_tokens, $u.cache_read_input_tokens, $u.output_tokens, ([double]$r.total_cost_usd).ToString('0.00', $inv), $Salida)
if ($r.is_error) { Write-Output "AVISO: claude marco la sesion como error ($($r.subtype))." }
