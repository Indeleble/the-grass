# Counts the stories of production/stories by the state in their header.
#   powershell -NoProfile -File tools/contar-historias.ps1 [-PorEpica] [-Tope 20]
# Prints the totals and the line for production/estado.md. With -Tope, warns when the stories not yet
# closed (Implementada plus En curso) reach it (.claude/rules/sesiones.md, "Cierre de historias").
# Exit code: 0 below the limit or no limit, 3 at or above it. ASCII only (Windows PowerShell 5.1).

param(
    [switch]$PorEpica,
    [int]$Tope = 0,
    [string]$Raiz = ''
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if ([string]::IsNullOrEmpty($Raiz)) { $Raiz = Split-Path $PSScriptRoot -Parent }
$total = @{}
$epicas = @{}
foreach ($f in Get-ChildItem (Join-Path $Raiz 'production\stories') -Recurse -Filter 'historia-*.md') {
    $linea = Select-String -Path $f.FullName -Pattern '^>.*?\*\*Estado\*\*:\s*(.*)' -List | Select-Object -First 1
    $estado = 'Sin estado'
    if ($linea) {
        $m = [regex]::Match(($linea.Matches[0].Groups[1].Value -replace '[*:]', ''), '^\s*(\w+(?: \w+)?)')
        $palabra = $m.Groups[1].Value
        $estado = if ($palabra -match '^(Hecha|Implementada|Lista|Bloqueada|Partida)') { $Matches[1] }
                  elseif ($palabra -match '^En ') { 'En curso' } else { 'Otro' }
    }
    $total[$estado] = 1 + [int]$total[$estado]
    $epica = $f.Directory.Name
    if (-not $epicas.ContainsKey($epica)) { $epicas[$epica] = @{} }
    $epicas[$epica][$estado] = 1 + [int]$epicas[$epica][$estado]
}
$suma = ($total.Values | Measure-Object -Sum).Sum
$sinCerrar = [int]$total['Implementada'] + [int]$total['En curso']
$fecha = Get-Date -Format 'yyyy-MM-dd'
Write-Host ("{0} historias: {1} hechas, {2} sin cerrar ({3} implementadas y {4} en curso), {5} listas, {6} bloqueadas y {7} partidas (contadas el {8})" -f `
    $suma, [int]$total['Hecha'], $sinCerrar, [int]$total['Implementada'], [int]$total['En curso'], [int]$total['Lista'], [int]$total['Bloqueada'], [int]$total['Partida'], $fecha)
if ($total['Otro'] -or $total['Sin estado']) { Write-Host "AVISO: otro estado: $([int]$total['Otro']), sin estado: $([int]$total['Sin estado'])" }
if ($PorEpica) {
    foreach ($e in ($epicas.Keys | Sort-Object)) {
        $d = $epicas[$e]
        Write-Host ("  {0}: hechas {1}, implementadas {2}, listas {3}, bloqueadas {4}" -f $e, [int]$d['Hecha'], [int]$d['Implementada'], [int]$d['Lista'], [int]$d['Bloqueada'])
    }
}
if ($Tope -gt 0 -and $sinCerrar -ge $Tope) {
    Write-Host "TOPE: $sinCerrar sin cerrar (tope $Tope). Cierra un lote antes de repartir trabajo nuevo."
    exit 3
}
exit 0
