<#
Lanza una sesión de Claude Code sin ventana (claude -p) y registra lo que consume.

Uso (desde la sesión principal):
  powershell -NoProfile -File "C:\GameDev\The Grass\tools\lanzar-sesion.ps1" -Nombre <sesion> -Prompt <archivo-del-prompt> -Salida <archivo-del-informe> [-Modelo sonnet|fable|opus|haiku] [-Admin] [-SoloFormato] [-MinutosMaximo 360]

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
  (coste, del JSON que devuelve claude -p; tokens y turnos, de la transcripción de la sesión). Si la sesión falla o se
  corta también hay fila: la columna «motivo» dice por qué y el coste queda vacío si no se conoce (AI-16).
- El JSON solo cuenta los tokens, turnos y segundos desde la última vez que un proceso en segundo plano despertó a la
  sesión, mientras que su coste es el de la sesión entera (AI-14). Por eso las filas anteriores al 2027-01-01 (sin
  id_sesion) pueden traer tokens, turnos y duración de menos; su coste es correcto.
- Pasados -MinutosMaximo (360 por defecto), se cierra la sesión con sus procesos. Sus commits y su worktree se conservan.
- El prompt y el informe se copian en .git\grass-informes\<fecha>-<Nombre>.{prompt,informe}.md (AI-25): dentro de .git
  nunca se suben, y el repositorio es público.
#>
param(
    [Parameter(Mandatory = $true)][string]$Nombre,
    [Parameter(Mandatory = $true)][string]$Prompt,
    [Parameter(Mandatory = $true)][string]$Salida,
    [string]$Modelo = 'sonnet',
    [switch]$Admin,
    [switch]$SoloFormato,
    [ValidateRange(1, 1440)][int]$MinutosMaximo = 360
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

# Suma de la transcripción entera; $null si no se encuentra.
function Get-UsoDeTranscripcion {
    param([string]$IdSesion)
    $proyecto = [System.IO.Path]::GetFullPath($dir) -replace '[^a-zA-Z0-9]', '-'
    $ruta = Join-Path $env:CLAUDE_CONFIG_DIR "projects\$proyecto\$IdSesion.jsonl"
    if (-not (Test-Path -LiteralPath $ruta)) { return $null }
    $mensajes = @{}
    $turnos = 1
    # Otro proceso puede tener abierto el archivo si la sesión se acaba de cortar.
    $flujo = New-Object System.IO.FileStream($ruta, 'Open', 'Read', 'ReadWrite')
    $lector = New-Object System.IO.StreamReader($flujo, $utf8)
    try {
        while ($null -ne ($linea = $lector.ReadLine())) {
            if ($linea.Contains('"tool_result"') -and $linea.Contains('"type":"user"')) { $turnos++; continue }
            if (-not $linea.Contains('"usage"') -or -not $linea.Contains('"type":"assistant"')) { continue }
            try { $m = ($linea | ConvertFrom-Json).message } catch { continue }
            # Un mensaje ocupa varias líneas con el mismo id: vale la última.
            if ($m.id -and $m.usage) { $mensajes[$m.id] = $m.usage }
        }
    } finally { $lector.Dispose() }
    if ($mensajes.Count -eq 0) { return $null }
    $suma = [ordered]@{ turnos = $turnos }
    foreach ($campo in 'input_tokens', 'cache_creation_input_tokens', 'cache_read_input_tokens', 'output_tokens') {
        $total = [long]0
        foreach ($uso in $mensajes.Values) { $total += [long]$uso.$campo }
        $suma[$campo] = $total
    }
    return $suma
}

# Varias sesiones pueden terminar a la vez: la cabecera y la fila se escriben de una en una.
function Add-Fila {
    param([object[]]$Celdas)
    $cabecera = 'fecha,sesion,modelo,turnos,entrada,cache_escritura,cache_lectura,salida,coste_usd,duracion_s,subagentes,motivo,id_sesion'
    $csv = Join-Path $raiz 'production\informes\metricas\uso-de-sesiones.csv'
    [System.IO.Directory]::CreateDirectory((Split-Path -Parent $csv)) | Out-Null
    $cerrojo = New-Object System.Threading.Mutex($false, 'grass-uso-de-sesiones')
    try { [void]$cerrojo.WaitOne(30000) } catch [System.Threading.AbandonedMutexException] { }
    try {
        if (-not (Test-Path -LiteralPath $csv)) { [System.IO.File]::WriteAllText($csv, "$cabecera`n", $utf8) }
        else {
            $texto = [System.IO.File]::ReadAllText($csv)
            $primera = ($texto -split "`r?`n", 2)[0]
            # Las filas antiguas se quedan con sus once columnas.
            if ($primera -ne $cabecera -and $cabecera.StartsWith($primera)) {
                [System.IO.File]::WriteAllText($csv, $cabecera + $texto.Substring($primera.Length), $utf8)
            }
        }
        [System.IO.File]::AppendAllText($csv, ($Celdas -join ',') + "`n", $utf8)
    } finally { $cerrojo.ReleaseMutex(); $cerrojo.Dispose() }
}

$inicio = Get-Date
$idSesion = [guid]::NewGuid().ToString()
$copias = Join-Path $raiz '.git\grass-informes'
[System.IO.Directory]::CreateDirectory($copias) | Out-Null
$copia = Join-Path $copias ('{0}-{1}' -f $inicio.ToString('yyyy-MM-dd-HHmmss'), $Nombre)
# ReadAllText quita el BOM: la copia es también la entrada de claude.
[System.IO.File]::WriteAllText("$copia.prompt.md", [System.IO.File]::ReadAllText((Resolve-Path -LiteralPath $Prompt).ProviderPath), $utf8)

$argumentos = "-p -n `"grass-$Nombre`" --session-id $idSesion --model $Modelo --setting-sources project,local --strict-mcp-config --mcp-config .mcp.json --permission-mode bypassPermissions --output-format json"
# Salida a archivos y no a tuberías: un servidor de compilación que quede vivo las mantendría abiertas.
$archivoSalida = "$copia.salida.tmp"
$archivoErrores = "$copia.errores.tmp"
$motivo = ''
try {
    $proceso = Start-Process -FilePath 'claude' -ArgumentList $argumentos -WorkingDirectory $dir -NoNewWindow -PassThru `
        -RedirectStandardInput "$copia.prompt.md" -RedirectStandardOutput $archivoSalida -RedirectStandardError $archivoErrores
    if (-not $proceso.WaitForExit($MinutosMaximo * 60000)) {
        $motivo = "tope de $MinutosMaximo min"
        $ErrorActionPreference = 'Continue'
        & taskkill.exe /PID $proceso.Id /T /F 2>&1 | Out-Null
        $ErrorActionPreference = 'Stop'
        [void]$proceso.WaitForExit(15000)
    }
} catch {
    $motivo = 'no se pudo lanzar claude'
    [System.IO.File]::AppendAllText($archivoErrores, "$_", $utf8)
} finally {
    $env:GRASS_ADMIN = ''
    $env:GRASS_HOOK_SOLO_FORMATO = ''
}
$segundos = [math]::Round(((Get-Date) - $inicio).TotalSeconds)

$bruto = ''
foreach ($archivo in $archivoSalida, $archivoErrores) {
    if (Test-Path -LiteralPath $archivo) {
        $flujo = New-Object System.IO.FileStream($archivo, 'Open', 'Read', 'ReadWrite, Delete')
        $lector = New-Object System.IO.StreamReader($flujo, $utf8)
        $texto = $lector.ReadToEnd()
        $lector.Dispose()
        if ($archivo -eq $archivoSalida) { $salidaEstandar = $texto }
        $bruto += $texto
        Remove-Item -LiteralPath $archivo -Force -ErrorAction SilentlyContinue
    }
}

$r = $null
if (-not $motivo) {
    try { $r = $salidaEstandar | ConvertFrom-Json } catch { $r = $null }
    if ($null -eq $r -or $null -eq $r.usage) { $r = $null; $motivo = 'salida no valida' }
    elseif ($r.is_error) { $motivo = if ($r.subtype -and $r.subtype -ne 'success') { [string]$r.subtype } else { 'error de claude' } }
}
$informe = if ($r) { [string]$r.result } else { "La sesion no termino bien ($motivo). Sus commits y su worktree se conservan. Salida de claude:`n`n$bruto" }
[System.IO.File]::WriteAllText($Salida, $informe, $utf8)
[System.IO.File]::WriteAllText("$copia.informe.md", $informe, $utf8)

# La medida no debe tumbar un lanzamiento que ha ido bien.
$uso = $null
try { $uso = Get-UsoDeTranscripcion $idSesion } catch { Write-Output "AVISO: no se pudo leer la transcripcion: $_" }
if ($null -eq $uso) {
    if ($r) {
        $uso = @{ turnos = $r.num_turns }
        foreach ($campo in 'input_tokens', 'cache_creation_input_tokens', 'cache_read_input_tokens', 'output_tokens') { $uso[$campo] = $r.usage.$campo }
    } else { $uso = @{} }
}
$subagentes = 0
if ($r -and $r.subagent_stats -and $r.subagent_stats.spawned) { $subagentes = $r.subagent_stats.spawned }
$inv = [System.Globalization.CultureInfo]::InvariantCulture
$coste = if ($r) { ([double]$r.total_cost_usd).ToString('0.0000', $inv) } else { '' }
Add-Fila @(
    $inicio.ToString('yyyy-MM-dd HH:mm'),
    $(if ($SoloFormato) { "$Nombre+solo-formato" } else { $Nombre }),
    $Modelo, $uso.turnos, $uso.input_tokens, $uso.cache_creation_input_tokens, $uso.cache_read_input_tokens, $uso.output_tokens,
    $coste, $segundos, $subagentes, ($motivo -replace '[,\r\n]', ' '), $idSesion
)

if ($null -eq $r) {
    Write-Output "ERROR: la sesion $Nombre no termino bien ($motivo) tras $segundos s. Lo que devolvio esta en $Salida"
    exit 1
}
Write-Output ("Sesion {0} terminada: {1} turnos, entrada {2}, cache escrita {3}, cache leida {4}, salida {5}, coste {6} USD, {7} s. Informe en {8}" -f `
    $Nombre, $uso.turnos, $uso.input_tokens, $uso.cache_creation_input_tokens, $uso.cache_read_input_tokens, $uso.output_tokens, ([double]$r.total_cost_usd).ToString('0.00', $inv), $segundos, $Salida)
if ($r.is_error) { Write-Output "AVISO: claude marco la sesion como error ($motivo)." }
