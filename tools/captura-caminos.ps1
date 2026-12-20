# Validacion visual automatica de los caminos (historia 064).
# Lanza el juego con --road-scenarios, toma una captura por escenario, compara con tests/visual/referencias
# y resume. No usa el asistente: solo hay que mirar una imagen cuando algo difiere.
#
# Uso:
#   tools\captura-caminos.ps1                      juega los escenarios y compara
#   tools\captura-caminos.ps1 -Escenario bend_060  solo uno
#   tools\captura-caminos.ps1 -Aprobar bend_060,cross_90   promueve esas capturas (de la ultima ejecucion) a referencia
#   tools\captura-caminos.ps1 -AprobarTodo         promueve todas (solo tras revisarlas)
# Salida: 0 todo bien, 1 algun escenario difiere o no tiene referencia, 2 no se pudo ejecutar.
param(
    [string]$Escenario = "",
    [string[]]$Aprobar = @(),
    [switch]$AprobarTodo,
    [switch]$SinCompilar,
    [string]$Resolucion = "1280x720",
    [string]$Semilla = "development",
    [int]$TopeMinutos = 15
)

$ErrorActionPreference = "Stop"
$raiz = Split-Path -Parent $PSScriptRoot
$proyecto = Join-Path $raiz "src\Game"
$godot = "C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
$referencias = Join-Path $raiz "tests\visual\referencias"
$autoDir = Join-Path $raiz "production\informes\capturas\auto"
$ultima = Join-Path $autoDir "ultima.txt"

if (-not (Test-Path $godot)) { Write-Host "No existe Godot en $godot"; exit 2 }

# --- Aprobar: copia capturas de la ultima ejecucion a referencias (no ejecuta el juego) ---
if ($Aprobar.Count -gt 0 -or $AprobarTodo) {
    if (-not (Test-Path $ultima)) { Write-Host "No hay ninguna ejecucion previa (falta $ultima)."; exit 2 }
    $carpeta = (Get-Content $ultima -Raw).Trim()
    if (-not (Test-Path $carpeta)) { Write-Host "No existe la carpeta de la ultima ejecucion: $carpeta"; exit 2 }
    New-Item -ItemType Directory -Force $referencias | Out-Null
    $ids = if ($AprobarTodo) {
        Get-ChildItem $carpeta -Filter "*.png" | Where-Object { $_.Name -notmatch "\.(reference|game)\.png$" } | ForEach-Object { $_.BaseName }
    } else { $Aprobar }
    foreach ($id in $ids) {
        $origen = Join-Path $carpeta "$id.png"
        if (-not (Test-Path $origen)) { Write-Host "No existe la captura $id en $carpeta"; exit 2 }
        Copy-Item $origen (Join-Path $referencias "$id.png") -Force
        $segunda = Join-Path $carpeta "$id.game.png"
        if (Test-Path $segunda) { Copy-Item $segunda (Join-Path $referencias "$id.game.png") -Force }
        Write-Host "Aprobada: $id"
    }
    exit 0
}

# --- Compilacion al dia: la DLL de Godot debe ser posterior al ultimo commit que toca src/ ---
$dll = Join-Path $proyecto ".godot\mono\temp\bin\Debug\TheGrass.Game.dll"
$ultimoCommit = [DateTimeOffset]::Parse((git -C $raiz log -1 --format=%cI -- src)).UtcDateTime
$compilar = -not (Test-Path $dll) -or ((Get-Item $dll).LastWriteTimeUtc -lt $ultimoCommit)
if ($compilar -and -not $SinCompilar) {
    Write-Host "La compilacion de Godot es anterior al ultimo cambio de src/: compilando."
    dotnet build (Join-Path $proyecto "TheGrass.Game.csproj") -m:1 --nologo -v q
    if ($LASTEXITCODE -ne 0) { Write-Host "La compilacion falla."; exit 2 }
    dotnet build-server shutdown | Out-Null
}
elseif ($compilar) { Write-Host "AVISO: la compilacion de Godot es anterior al ultimo cambio de src/ (-SinCompilar)." }

# --- Ejecucion ---
$salida = Join-Path $autoDir (Get-Date -Format "yyyy-MM-dd-HHmmss")
New-Item -ItemType Directory -Force $salida | Out-Null
$args = @("--path", "`"$proyecto`"", "--resolution", $Resolucion, "--", "--road-scenarios", "--seed", $Semilla, "--road-scenarios-out", "`"$salida`"")
if ($Escenario -ne "") { $args += "--road-scenario=$Escenario" }
$p = Start-Process -FilePath $godot -ArgumentList $args -PassThru `
    -RedirectStandardOutput (Join-Path $salida "godot-salida.txt") -RedirectStandardError (Join-Path $salida "godot-error.txt")
Set-Content -Path $ultima -Value $salida -NoNewline
if (-not $p.WaitForExit($TopeMinutos * 60 * 1000)) {
    Stop-Process -Id $p.Id -Force
    Write-Host "El juego no termino en $TopeMinutos minutos: cortado (salida 2). Carpeta: $salida"
    exit 2
}

$resumen = Join-Path $salida "resumen.md"
if (Test-Path $resumen) { Get-Content $resumen | Select-Object -First 15 } else { Write-Host "El juego no escribio resumen.md (mira $salida\godot-error.txt)." }
Write-Host "Carpeta: $salida"
if ($p.ExitCode -eq 0) { exit 0 }
if ($p.ExitCode -eq 1) { exit 1 }
exit 2
