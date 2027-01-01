<#
Lanza una sesión de Claude Code sin ventana (claude -p) y registra lo que consume.

Uso (desde la sesión principal):
  powershell -NoProfile -File "C:\GameDev\The Grass\tools\lanzar-sesion.ps1" -Nombre <sesion> -Prompt <archivo-del-prompt> -Salida <archivo-del-informe> [-Modelo sonnet|fable|opus|haiku] [-Admin] [-SoloFormato]

- Con -SoloFormato (experimento): el hook compilar-y-formatear.ps1 solo formatea el .cs editado, sin compilar la solución
  (variable GRASS_HOOK_SOLO_FORMATO=1). La fila del CSV lleva la sesión como «<Nombre>+solo-formato». Sin el parámetro,
  todo igual. El worktree tiene que tener la versión del hook que conoce el modo (sacado de main después de este cambio).

  Cómo comparar con production\informes\metricas\uso-de-sesiones.csv:
  1. Emparejar tareas parecidas (mismo tipo de historia y tamaño), con el mismo modelo y el mismo prompt salvo la tarea;
     una de cada par con -SoloFormato. Al menos 3 pares, alternando cuál se lanza primero y con carga parecida de la
     máquina (la duración incluye compilar y tests, y se alarga con sesiones a la vez).
  2. Filtrar las filas: las del modo llevan «+solo-formato» en la columna sesion. Si una historia usa varias filas
     (dev y revisión), sumarlas.
  3. Comparar por par coste_usd, turnos y duracion_s (y cache_lectura, que explica el coste). Mirar la mediana de las
     diferencias, no un par suelto.
  4. Revisar además que no empeore el resultado: historia terminada, tests en verde y warnings que aparezcan tarde.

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
    [switch]$Admin,
    [switch]$SoloFormato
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
# En una carpeta sobrante git sube hasta main: la sesión escribiría allí (AI-05).
if (-not $Admin) {
    . (Join-Path $PSScriptRoot 'reclamos-comun.ps1')
    if ((Get-RaizDelWorktree $dir) -ne (ConvertTo-RutaNormalizada $dir)) { throw "No es un worktree válido: $dir" }
}
$env:CLAUDE_CONFIG_DIR = 'C:\GameDev\.claude-grass'
# Siempre se asigna, para que no se herede de la sesión que lanza.
$env:GRASS_HOOK_SOLO_FORMATO = if ($SoloFormato) { '1' } else { '' }

$inicio = Get-Date
Push-Location $dir
try {
    $bruto = Get-Content -Raw -Encoding UTF8 -LiteralPath $Prompt |
        & claude -p -n "grass-$Nombre" --model $Modelo --setting-sources project,local --strict-mcp-config --mcp-config .mcp.json --permission-mode bypassPermissions --output-format json 2>&1 |
        Out-String
} finally {
    Pop-Location
    $env:GRASS_ADMIN = ''
    $env:GRASS_HOOK_SOLO_FORMATO = ''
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
    $(if ($SoloFormato) { "$Nombre+solo-formato" } else { $Nombre }),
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
