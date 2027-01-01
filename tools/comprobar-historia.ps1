# Checks the mechanical part of the Definition of Done for stories that are marked Implementada or Hecha
# (see .claude/skills/story-done, "Modo lote", and .claude/rules/sesiones.md, "Cierre de historias").
#   powershell -NoProfile -File tools/comprobar-historia.ps1 -Ruta <story.md>[,<story.md>]
#   powershell -NoProfile -File tools/comprobar-historia.ps1 -Rama sesion/<name>     (stories changed by that branch)
#   powershell -NoProfile -File tools/comprobar-historia.ps1 -Epica <epic>            (every Implementada story of an epic)
# Checks per story: Evidencias has "Fallo inicial" (except Datos and Visual) and a filled "Verde final";
# the section "Revision de codigo" exists; with -Rama, a test commit comes before the first feat/fix commit.
# Exit code: 0 no problems, 1 problems found (printed). ASCII only: Windows PowerShell 5.1 reads ANSI.

param(
    [string[]]$Ruta = @(),
    [string]$Rama = '',
    [string]$Epica = '',
    [string]$Raiz = ''
)

$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if ([string]::IsNullOrEmpty($Raiz)) { $Raiz = Split-Path $PSScriptRoot -Parent }

function Get-Problemas {
    param([string]$Texto)
    $problemas = @()
    $estado = [regex]::Match($Texto, '(?m)^>[^\r\n]*?\*\*Estado\*\*:\s*\**\s*(\w+)')
    if (-not $estado.Success -or $estado.Groups[1].Value -notin @('Implementada', 'Hecha')) { return $problemas }
    $tipo = [regex]::Match($Texto, '(?m)^>[^\r\n]*?\*\*Tipo\*\*:\s*(\w+)').Groups[1].Value
    $seccion = [regex]::Match($Texto, '(?s)## Evidencias(.*?)(?=\r?\n## |\z)').Groups[1].Value
    if ($tipo -notin @('Datos', 'Visual') -and $seccion -notmatch 'Fallo inicial') {
        $problemas += 'Evidencias sin "Fallo inicial"'
    }
    # Rule 7 of "Practicas de epica": a compile error alone is not the expected failure. Only for stories still Implementada.
    $fallo = [regex]::Match($seccion, '(?s)Fallo inicial\*\*(.*?)(?=\*\*Verde final|\z)').Groups[1].Value
    if ($estado.Groups[1].Value -eq 'Implementada' -and $tipo -notin @('Datos', 'Visual') -and
        $fallo -match '(?i)no compila|does not compile|error CS\d+' -and
        $fallo -notmatch '(?i)assert|aserci|expected|esperaba|but was|pero fue|actual') {
        $problemas += 'Fallo inicial solo dice que no compila: anota la asercion que falla'
    }
    # Only for what a branch brings now (2027-01-01): many older stories would fail it and could not be closed.
    if ($Rama -and $tipo -notin @('Datos', 'Visual') -and $fallo -match 'NotImplementedException' -and
        $fallo -notmatch '(?i)assert|aserci|expected|esperaba|but was|pero fue') {
        $problemas += 'Fallo inicial solo muestra NotImplementedException: anota la asercion que falla'
    }
    $verde = [regex]::Match($seccion, '(?s)Verde final\*\*(.*)').Groups[1].Value
    $verde = ($verde -replace '\(lo rellena[^)]*\):?', '') -replace '\s+', ' '
    if ($verde.Trim().Length -lt 15) { $problemas += 'Evidencias sin "Verde final" rellenado' }
    if ($Texto -notmatch '(?m)^## Revisi.n de c.digo') { $problemas += 'falta la seccion "Revision de codigo"' }
    return $problemas
}

function Get-OrdenDeCommits {
    param([string]$RamaComprobar)
    $asuntos = @(& git -C $Raiz log --reverse --format=%s "main..$RamaComprobar")
    $primerTest = -1; $primeraImpl = -1
    for ($i = 0; $i -lt $asuntos.Count; $i++) {
        if ($primerTest -lt 0 -and $asuntos[$i] -match '^test(\(|:)') { $primerTest = $i }
        if ($primeraImpl -lt 0 -and $asuntos[$i] -match '^(feat|fix)(\(|:)') { $primeraImpl = $i }
    }
    if ($primeraImpl -ge 0 -and ($primerTest -lt 0 -or $primerTest -gt $primeraImpl)) {
        return @('el historial no muestra un commit test(...) antes del primer feat/fix')
    }
    return @()
}

$historias = @()   # pairs: name, text
if ($Rama) {
    $cambiados = @(& git -C $Raiz -c core.quotepath=off diff --name-only "main...$Rama" |
        Where-Object { $_ -match '^production/stories/.*historia-.*\.md$' })
    foreach ($archivo in $cambiados) {
        $texto = (& git -C $Raiz show "${Rama}:$archivo" 2>$null) -join "`n"
        if ($texto) { $historias += , @($archivo, $texto) }
    }
}
# With -File, PowerShell passes "a,b" as one string.
foreach ($r in @($Ruta | ForEach-Object { $_ -split ',' } | Where-Object { $_ })) {
    $texto = [System.IO.File]::ReadAllText($r, [System.Text.Encoding]::UTF8)
    $historias += , @($r, $texto)
}
if ($Epica) {
    $carpeta = Join-Path $Raiz 'production\stories'
    $enlaces = [System.IO.File]::ReadAllText((Join-Path $Raiz "production\epics\$Epica.md"), [System.Text.Encoding]::UTF8)
    foreach ($f in Get-ChildItem $carpeta -Recurse -Filter 'historia-*.md') {
        $texto = [System.IO.File]::ReadAllText($f.FullName, [System.Text.Encoding]::UTF8)
        if ($texto -match "\(``?production/epics/$Epica\.md") { $historias += , @($f.FullName, $texto) }
    }
}

if (-not $Ruta -and -not $Rama -and -not $Epica) {
    Write-Host 'ERROR: indica -Ruta <historia.md>, -Rama sesion/<nombre> o -Epica <epica>; sin ellos no se comprueba nada.'
    exit 1
}
# With -Rama, 0 stories is normal (the branch changes none); integrar.ps1 relies on that.
if ($historias.Count -eq 0 -and -not $Rama) {
    Write-Host 'ERROR: 0 historias encontradas con esos parametros (revisa la ruta o la epica).'
    exit 1
}

$total = 0
foreach ($h in $historias) {
    $problemas = @(Get-Problemas $h[1])
    if ($problemas.Count -gt 0) {
        $total += $problemas.Count
        Write-Host "PROBLEMAS en $($h[0]):"
        $problemas | ForEach-Object { Write-Host "  - $_" }
    }
}
if ($Rama -and $historias.Count -gt 0) {
    $orden = @(Get-OrdenDeCommits $Rama)
    if ($orden.Count -gt 0) { $total += $orden.Count; Write-Host "PROBLEMAS en ${Rama}:"; $orden | ForEach-Object { Write-Host "  - $_" } }
}
if ($total -eq 0) { Write-Host "Historias comprobadas: $($historias.Count), sin problemas."; exit 0 }
exit 1
