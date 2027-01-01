# Integrates the branch of a parallel session into main (see .claude/rules/sesiones.md and the
# /integrar skill). Run it from the main checkout, after reading the session's report:
#   powershell -NoProfile -File tools/integrar.ps1 -Sesion r151-muros -Resumen "terraformacion 029 y 028" `
#       -PieArchivo <file with the attribution lines> [-Epica terraformacion -Historias 029,028]
#       [-Comprobar]            only checks, changes nothing
#       [-PermitirFuera]        merges files outside the session's claims (after asking the user)
#       [-SinEvidencias]        merges although a story marked Implementada lacks its evidence or its
#                               code review (tools/comprobar-historia.ps1); only after asking the user
#       [-SinRevision]          merges without the approved independent review previa-<session>.md
#                               (rule of 2026-12-19), or with changes after the commit it reviewed;
#                               only after asking the user
#       [-SinTope]              merges a new story although 20 or more are not closed or the module
#                               review is overdue (rule of 2027-01-01); only after asking the user.
#                               A fix story ("> **Arreglo de**:" in its header) is exempt on its own.
#       [-SinProbar]            does not build or test main after merging code; only to integrate several
#                               branches in a row and test on the last one
# It stops if the surface of ModApi changes without the version it needs (ADR-0021 D6); there is no way
# around it: raise the version.
# After merging code (src, tests, data, tools/*.cs) it builds main and runs the fast tests, so nothing
# else may be compiling.
# Exit code: 0 integrated, 1 stopped before changing anything, 2 merged but a later step failed
# (the build and the tests included).
# ASCII only: Windows PowerShell 5.1 reads a script without BOM as ANSI.

param(
    [Parameter(Mandatory = $true)][string]$Sesion,
    [string]$Resumen = '',
    [string]$PieArchivo = '',
    [string]$Epica = '',
    [string[]]$Historias = @(),
    [switch]$Comprobar,
    [switch]$PermitirFuera,
    [switch]$SinEvidencias,
    [switch]$SinRevision,
    [switch]$SinTope,
    [switch]$SinProbar,
    [string]$Raiz = ''
)

$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
. (Join-Path $PSScriptRoot 'reclamos-comun.ps1')

if ([string]::IsNullOrEmpty($Raiz)) { $Raiz = Split-Path $PSScriptRoot -Parent }
$rama = "sesion/$Sesion"
$worktree = Join-Path $Raiz ".claude\worktrees\$Sesion"
# The session launcher rewrites this file on its own, so it is never committed by hand.
$siempreModificado = 'production/informes/metricas/uso-de-sesiones.csv'
# With -File, PowerShell passes "a,b" as one string.
$ids = @($Historias | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })

function Stop-SinCambios {
    param([string]$Motivo)
    Write-Host "PARADO, sin cambios: $Motivo"
    exit 1
}

function Test-Previo {
    if ((& git -C $Raiz branch --show-current) -ne 'main') { Stop-SinCambios 'no estas en main.' }
    & git -C $Raiz rev-parse --verify --quiet $rama | Out-Null
    if ($LASTEXITCODE -ne 0) { Stop-SinCambios "no existe la rama $rama." }
    $sucio = @(& git -C $Raiz status --porcelain --untracked-files=no |
        Where-Object { $_.Substring(3) -ne $siempreModificado })
    if ($sucio.Count -gt 0) { Stop-SinCambios "main tiene cambios sin commit:`n$($sucio -join "`n")" }
    if (Test-Path -LiteralPath $worktree) {
        $pendiente = @(& git -C $worktree status --porcelain)
        if ($pendiente.Count -gt 0) { Stop-SinCambios "la sesion no ha terminado:`n$($pendiente -join "`n")" }
    }
    if (-not $Comprobar -and [string]::IsNullOrWhiteSpace($Resumen)) { Stop-SinCambios 'falta -Resumen.' }
    if ($ids.Count -gt 0 -and -not (Test-Path -LiteralPath (Get-RutaDeEpica))) {
        Stop-SinCambios "no existe la epica '$Epica'."
    }
}

function Get-RutaDeEpica { return Join-Path $Raiz "production\epics\$Epica.md" }

function Get-ArchivosDeLaRama {
    return @(& git -C $Raiz -c core.quotepath=off diff --name-only "main...$rama")
}

function Test-Reclamos {
    param([string[]]$Archivos)
    $comun = Get-DirectorioComunDeGit $Raiz
    $patrones = @(Read-Reclamos $comun | Where-Object { $_.sesion -eq $Sesion } | ForEach-Object { $_.rutas })
    $fuera = @($Archivos | Where-Object {
        (Test-RutaDeLaPrincipal $_) -or -not (Test-RutaCoincide $_ $patrones)
    })
    if ($fuera.Count -eq 0) { return }
    $lista = "archivos fuera de los reclamos de '$Sesion':`n  $($fuera -join "`n  ")"
    if (-not $PermitirFuera) { Stop-SinCambios $lista }
    Write-Host "AVISO, permitido: $lista"
}

# A story the branch marks Implementada or Hecha must carry its evidence and its code review.
function Test-Evidencias {
    $comprobador = Join-Path $Raiz 'tools\comprobar-historia.ps1'
    if (-not (Test-Path -LiteralPath $comprobador)) { return }
    $salida = @(& powershell -NoProfile -File $comprobador -Rama $rama -Raiz $Raiz 2>&1)
    if ($LASTEXITCODE -eq 0) { return }
    $texto = $salida -join "`n"
    if (-not $SinEvidencias) { Stop-SinCambios "historias sin evidencias o sin revision de codigo:`n$texto" }
    Write-Host "AVISO, permitido: $texto"
}

# Rule of 2026-12-19: no branch is merged without an independent review of its diff whose verdict is
# approved and with no open findings. The review report lives in production/informes/revisiones/ as
# previa-<session>.md (on main already, or on the branch). A branch made only of review reports is exempt.
function Test-RevisionPrevia {
    param([string[]]$Archivos)
    $soloRevisiones = @($Archivos | Where-Object { $_ -notlike 'production/informes/revisiones/*' }).Count -eq 0
    if ($soloRevisiones) { return }
    $ruta = "production/informes/revisiones/previa-$Sesion.md"
    # main wins: the reviewer's branch is merged first, and the session's own branch may carry an older copy.
    $texto = ''
    if (Test-Path -LiteralPath (Join-Path $Raiz $ruta)) {
        $texto = [System.IO.File]::ReadAllText((Join-Path $Raiz $ruta))
    }
    if ([string]::IsNullOrWhiteSpace($texto)) {
        $texto = (& git -C $Raiz show "${rama}:$ruta" 2>$null) -join "`n"
    }
    $motivo = $null
    if ([string]::IsNullOrWhiteSpace($texto)) { $motivo = "falta la revision independiente previa ($ruta)." }
    elseif ($texto -notmatch '(?m)^\**Veredicto\**:\s*\**APROBADA') { $motivo = "$ruta no dice 'Veredicto: APROBADA'." }
    elseif ($texto -notmatch '(?m)^\**Hallazgos abiertos\**:\s*\**0\b') { $motivo = "$ruta no dice 'Hallazgos abiertos: 0'." }
    # Rule of 2026-12-24: whatever can be solved is solved on the branch, debt included.
    elseif ($texto -notmatch '(?m)^\**Deuda solucionable pendiente\**:\s*\**0\b') { $motivo = "$ruta no dice 'Deuda solucionable pendiente: 0'." }
    else { $motivo = Get-MotivoDeCommitRevisado $texto $ruta }
    # Rule of 2027-01-01: the main session only reviews small changes outside the simulation.
    if ($null -eq $motivo -and $texto -match '(?i)Revisi.n de la principal') { $motivo = Get-MotivoDeRevisionPropia $Archivos }
    if ($null -eq $motivo) { return }
    if (-not $SinRevision) { Stop-SinCambios $motivo }
    Write-Host "AVISO, permitido: $motivo"
}

# The approval only covers the commit it names (AI-02). Documents may change afterwards; nothing else.
function Get-MotivoDeCommitRevisado {
    param([string]$Texto, [string]$Ruta)
    $lineas = [regex]::Matches($Texto, '(?m)^\**Commit revisado\**:\s*[\*`]*([0-9a-f]{7,40})\b')
    if ($lineas.Count -eq 0) { return "$Ruta no dice 'Commit revisado: <hash>'." }
    # A later short review may add its own line: the last one counts.
    $revisado = $lineas[$lineas.Count - 1].Groups[1].Value
    & git -C $Raiz merge-base --is-ancestor $revisado $rama 2>$null
    if ($LASTEXITCODE -ne 0) { return "el 'Commit revisado' de $Ruta ($revisado) no es un commit de $rama." }
    # Files only main changed (main merged into the branch) are in neither diff against main.
    # --no-renames: code moved into docs/ must still show its old path.
    $propios = @(& git -C $Raiz -c core.quotepath=off diff --name-only --no-renames "main...$revisado") +
        @(& git -C $Raiz -c core.quotepath=off diff --name-only --no-renames "main...$rama")
    $despues = @(& git -C $Raiz -c core.quotepath=off diff --name-only --no-renames $revisado $rama |
        Where-Object { $_ -notmatch '^(production|docs)/' -and $propios -contains $_ })
    if ($despues.Count -eq 0) { return $null }
    return "cambios posteriores al commit revisado ($revisado):`n  $($despues -join "`n  ")"
}

function Get-MotivoDeRevisionPropia {
    param([string[]]$Archivos)
    # Data that does not enter the content hash (.claude/rules/sesiones.md) counts as drawing.
    $presentacion = '^data/(locale|game/(camera|controls|terrain_view|water_view|text|tools/drawing))'
    $simulacion = @($Archivos | Where-Object {
        $_ -match '^(src/(Simulation|ModApi|Content)/|tools/SimCli/)' -or ($_ -match '^data/' -and $_ -notmatch $presentacion)
    })
    if ($simulacion.Count -gt 0) {
        return "toca la simulacion y solo la ha revisado la principal:`n  $($simulacion -join "`n  ")"
    }
    $lineas = 0
    foreach ($fila in @(& git -C $Raiz diff --numstat "main...$rama" -- src tools)) {
        $nuevas = ($fila -split "`t")[0]
        if ($nuevas -match '^\d+$') { $lineas += [int]$nuevas }
    }
    if ($lineas -gt 100) { return "anade $lineas lineas de produccion y solo la ha revisado la principal (maximo 100)." }
    return $null
}

# Stories the branch turns into Implementada that are not fixes: "new work".
function Get-HistoriasNuevas {
    param([string[]]$Archivos)
    foreach ($archivo in @($Archivos | Where-Object { $_ -match '^production/stories/.*historia-.*\.md$' })) {
        $despues = (& git -C $Raiz show "${rama}:$archivo" 2>$null) -join "`n"
        if ($despues -notmatch '(?m)^>[^\n]*\*\*Estado\*\*:\s*\**\s*Implementada') { continue }
        if ($despues -match '(?m)^>\s*\*\*Arreglo de\*\*:') { continue }
        $antes = (& git -C $Raiz show "main:$archivo" 2>$null) -join "`n"
        if ($antes -match '(?m)^>[^\n]*\*\*Estado\*\*:\s*\**\s*(Implementada|Hecha)') { continue }
        $archivo
    }
}

# A module review (modulo-<epic>-<date>.md) lists what it covered in "Historias revisadas: 001, 002".
function Get-HistoriasSinRevisionDeModulo {
    param([string]$Carpeta)
    $revisadas = @()
    $informes = Join-Path $Raiz 'production\informes\revisiones'
    foreach ($informe in @(Get-ChildItem $informes -Filter "modulo-$Carpeta-*.md" -ErrorAction SilentlyContinue)) {
        $linea = [regex]::Match([System.IO.File]::ReadAllText($informe.FullName), '(?m)^Historias revisadas:(.*)$').Groups[1].Value
        $revisadas += @($linea -split '[,\s.]+' | Where-Object { $_ })
    }
    foreach ($f in Get-ChildItem (Join-Path $Raiz "production\stories\$Carpeta") -Filter 'historia-*.md') {
        $id = [regex]::Match($f.Name, '^historia-([^-]+)-').Groups[1].Value
        if ($revisadas -contains $id) { continue }
        if (Select-String -LiteralPath $f.FullName -Pattern '^>.*\*\*Estado\*\*:\s*\**\s*Implementada' -Quiet) { $id }
    }
}

# Rule of 2027-01-01: no new work over the cap of unclosed stories or over an overdue module review.
function Test-Topes {
    param([string[]]$Archivos)
    $nuevas = @(Get-HistoriasNuevas $Archivos)
    if ($nuevas.Count -eq 0) { return }
    $motivos = @()
    $contador = Join-Path $Raiz 'tools\contar-historias.ps1'
    if (Test-Path -LiteralPath $contador) {
        $cuenta = (& powershell -NoProfile -File $contador -Tope 20 -Raiz $Raiz 2>&1) -join "`n"
        if ($LASTEXITCODE -eq 3) { $motivos += [regex]::Match($cuenta, 'TOPE:.*').Value }
    }
    foreach ($carpeta in @($nuevas | ForEach-Object { ($_ -split '/')[2] } | Sort-Object -Unique)) {
        $pendientes = @(Get-HistoriasSinRevisionDeModulo $carpeta)
        if ($pendientes.Count -ge 10) {
            $motivos += "revision de modulo atrasada en ${carpeta}: $($pendientes.Count) historias Implementada sin revisar."
        }
    }
    if ($motivos.Count -eq 0) { return }
    $texto = "trabajo nuevo ($($nuevas.Count) historias) bloqueado:`n  $($motivos -join "`n  ")"
    if (-not $SinTope) { Stop-SinCambios $texto }
    Write-Host "AVISO, permitido: $texto"
}

# A change of the public surface of ModApi needs a new version (ADR-0021 D6, AI-22). The golden list in
# git is what counts: the architecture tests keep it equal to the code.
function Test-SuperficieModApi {
    param([string[]]$Archivos)
    if (@($Archivos | Where-Object { $_ -match '^src/ModApi/|modapi-surface' }).Count -eq 0) { return }
    $lista = 'tests/Simulation.Tests/Architecture/modapi-surface.txt'
    $base = & git -C $Raiz merge-base main $rama
    if ($Archivos -contains $lista) {
        # Both sides could have taken the same new version for different surfaces.
        & git -C $Raiz diff --quiet $base main -- $lista
        if ($LASTEXITCODE -ne 0) { Stop-SinCambios "main tambien ha cambiado la superficie de ModApi: trae main a $rama y ajusta la version en $lista." }
    }
    $comprobador = Join-Path $Raiz 'tools\comprobar-superficie-modapi.ps1'
    $salida = @(& powershell -NoProfile -File $comprobador -Desde $base -Hasta $rama 2>&1)
    if ($LASTEXITCODE -ne 0) { Stop-SinCambios "superficie de ModApi:`n  $($salida -join "`n  ")" }
    Write-Host "ModApi: $($salida -join ' ')"
}

function Get-Pie {
    if ([string]::IsNullOrEmpty($PieArchivo)) { return @() }
    $texto = [System.IO.File]::ReadAllText($PieArchivo).Trim()
    if (-not $texto) { return @() }
    return @('-m', $texto)
}

function Invoke-Fusion {
    $titulo = "Integra la sesi$([char]0x00F3)n ${Sesion}: $Resumen"
    $pie = Get-Pie
    & git -C $Raiz merge --no-ff -q --no-stat $rama -m $titulo @pie 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        $conflictos = @(& git -C $Raiz diff --name-only --diff-filter=U)
        & git -C $Raiz merge --abort 2>&1 | Out-Null
        Stop-SinCambios "la fusion falla. En conflicto:`n  $($conflictos -join "`n  ")"
    }
    Write-Host "Fusionada $rama."
}

function Close-Sesion {
    $comun = Get-DirectorioComunDeGit $Raiz
    Invoke-ConCerrojo $comun {
        Save-Reclamos $comun @(Read-Reclamos $comun | Where-Object { $_.sesion -ne $Sesion })
    } | Out-Null
    Write-Host 'Reclamos liberados.'
    if (Test-Path -LiteralPath $worktree) {
        & git -C $Raiz worktree remove $worktree 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) {
            Write-Host "FALLA: no se pudo retirar $worktree (sesion abierta?). La rama se conserva."
            $script:fallos++
            return
        }
    }
    & git -C $Raiz branch -q -d $rama 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host "FALLA: no se pudo borrar $rama."; $script:fallos++; return }
    Write-Host 'Worktree y rama retirados.'
}

# Table rows of one story. The state column is the one headed "Estado" in each table, and the
# id cell may be a link or carry a mark: "| [027](...) |", "| 008 <star> |".
function Find-Filas {
    param([string[]]$Lineas, [string]$Id)
    $columna = -1
    for ($i = 0; $i -lt $Lineas.Count; $i++) {
        if (-not $Lineas[$i].StartsWith('|')) { $columna = -1; continue }
        $celdas = @($Lineas[$i].Split('|') | ForEach-Object { $_.Trim() })
        $estado = [array]::IndexOf($celdas, 'Estado')
        if ($estado -ge 0) { $columna = $estado; continue }
        if ($columna -lt 0 -or $columna -ge $celdas.Count) { continue }
        $nombre = ($celdas[1] -replace '^\[([^\]]*)\]\([^)]*\)', '$1') -replace '[^\w-]+$', ''
        if ($nombre -eq $Id) { [pscustomobject]@{ Linea = $i; Columna = $columna } }
    }
}

function Set-HistoriasImplementadas {
    if ($ids.Count -eq 0) { return }
    $ruta = Get-RutaDeEpica
    $texto = [System.IO.File]::ReadAllText($ruta)
    $marcadas = @()
    # Splitting on "\n" keeps any "\r" at the end of each line, so line endings survive.
    $lineas = $texto -split "`n"
    foreach ($id in $ids) {
        $filas = @(Find-Filas $lineas $id)
        if ($filas.Count -ne 1) {
            Write-Host "FALLA: la fila de la historia $id no esta una sola vez en la epica $Epica."
            $script:fallos++
            continue
        }
        $celdas = $lineas[$filas[0].Linea].Split('|')
        $celdas[$filas[0].Columna] = ' Implementada '
        $lineas[$filas[0].Linea] = $celdas -join '|'
        $marcadas += $id
    }
    if ($marcadas.Count -eq 0) { return }
    [System.IO.File]::WriteAllText($ruta, ($lineas -join "`n"), (New-Object System.Text.UTF8Encoding($false)))
    $relativa = "production/epics/$Epica.md"
    & git -C $Raiz diff --quiet -- $relativa
    if ($LASTEXITCODE -eq 0) { Write-Host "Epica ${Epica}: ya estaba al dia."; return }
    $pie = Get-Pie
    & git -C $Raiz commit -q -m "produccion: $Epica $($marcadas -join ', ') implementadas" @pie -- $relativa
    if ($LASTEXITCODE -ne 0) { Write-Host 'FALLA: no se pudo confirmar la epica.'; $script:fallos++; return }
    Write-Host "Epica ${Epica}: implementadas $($marcadas -join ', ')."
}

# Two branches that are right on their own can break main together (AI-03).
function Test-MainFusionado {
    param([string[]]$Archivos)
    if (@($Archivos | Where-Object { $_ -match '^((src|tests|data)/|tools/.*\.cs$)' }).Count -eq 0) { return }
    if ($SinProbar) {
        Write-Host 'AVISO: main queda sin probar (-SinProbar). Prueba en la ultima integracion de la tanda.'
        return
    }
    $solucion = Join-Path $Raiz 'TheGrass.sln'
    Write-Host 'Compilando main y pasando las rapidas...'
    $paso = 'main NO COMPILA'
    $salida = @(& dotnet build $solucion -m:1 2>&1)
    $bien = $LASTEXITCODE -eq 0
    if ($bien) {
        $paso = 'las pruebas rapidas FALLAN en main'
        $salida = @(& dotnet test $solucion --no-build --filter 'Category!=Slow' -m:1 2>&1)
        # Without result lines nothing was tested, whatever the exit code says.
        $bien = $LASTEXITCODE -eq 0 -and @($salida | Where-Object { $_ -match '^\s*(Correctas!|Passed!)' }).Count -gt 0
    }
    & dotnet build-server shutdown 2>&1 | Out-Null
    if ($bien) { Write-Host 'main compila y las rapidas pasan.'; return }
    $detalle = @($salida | Where-Object { $_ -match '(?i)\berror\b|failed|con error' } | Select-Object -Unique -First 20)
    if ($detalle.Count -eq 0) { $detalle = @($salida | Select-Object -Last 20) }
    Write-Host "FALLA: $paso. La rama ya esta fusionada: arreglalo antes de repartir o integrar nada mas.`n  $($detalle -join "`n  ")"
    $script:fallos++
}

$script:fallos = 0
Test-Previo
$archivos = Get-ArchivosDeLaRama
Test-Reclamos $archivos
Test-Evidencias
Test-RevisionPrevia $archivos
Test-Topes $archivos
Test-SuperficieModApi $archivos
$commits = @(& git -C $Raiz log --oneline "main..$rama").Count
Write-Host "${rama}: $commits commits, $($archivos.Count) archivos."
if ($Comprobar) { Write-Host 'Comprobacion superada; no se ha cambiado nada.'; exit 0 }

Invoke-Fusion
Close-Sesion
Set-HistoriasImplementadas

$validador = Join-Path $Raiz 'tools\validar-docs.ps1'
if ((Test-Path -LiteralPath $validador) -and @($archivos | Where-Object { $_ -match '^(docs|production)/' }).Count -gt 0) {
    $salida = & powershell -NoProfile -File $validador 2>&1
    if ($LASTEXITCODE -ne 0) { Write-Host "FALLA: validar-docs:`n$($salida -join "`n")"; $script:fallos++ }
    else { Write-Host 'validar-docs: sin errores.' }
}
$comprobadorEpicas = Join-Path $Raiz 'tools\comprobar-epicas.ps1'
if ((Test-Path -LiteralPath $comprobadorEpicas) -and @($archivos | Where-Object { $_ -match '^production/' }).Count -gt 0) {
    $salidaEpicas = (& powershell -NoProfile -File $comprobadorEpicas 2>&1) -join "`n"
    # Not a failure: the principal still has to update the epic table after integrating, so only warn.
    if ($salidaEpicas -match 'sin desfases') { Write-Host 'comprobar-epicas: sin desfases.' }
    else { Write-Host "AVISO: comprobar-epicas (actualiza la tabla de la epica y vuelve a pasarlo):`n$salidaEpicas" }
}
$comprobadorSpikes = Join-Path $Raiz 'tools\comprobar-spikes.ps1'
if ((Test-Path -LiteralPath $comprobadorSpikes) -and @($archivos | Where-Object { $_ -match '^(prototypes/|docs/30-investigacion/|production/epics/)' }).Count -gt 0) {
    $salidaSpikes = (& powershell -NoProfile -File $comprobadorSpikes 2>&1) -join "`n"
    if ($salidaSpikes -match ': 0 hallazgo') { Write-Host 'comprobar-spikes: sin hallazgos.' }
    else { Write-Host "AVISO: comprobar-spikes (un spike no esta cerrado hasta que su Destino llega a una historia):`n$salidaSpikes" }
}
$comprobadorDeuda = Join-Path $Raiz 'tools\comprobar-deuda.ps1'
if ((Test-Path -LiteralPath $comprobadorDeuda) -and @($archivos | Where-Object { $_ -match '^(src|tools|tests|data)/' }).Count -gt 0) {
    # The files are already merged, so name them instead of asking for the branch. Warn only: the principal decides which debts are due.
    $salidaDeuda = (& powershell -NoProfile -File $comprobadorDeuda -Archivos ($archivos -join ',') 2>&1) -join "`n"
    if ($salidaDeuda -notmatch 'no toca archivos|sin archivos') { Write-Host "AVISO: $salidaDeuda" }
}
Test-MainFusionado $archivos
if ($script:fallos -gt 0) { exit 2 }
exit 0
