# Finds technical-debt entries that a change has made due, without a model.
#   -Rama <rama>      files changed in main...<rama>
#   -Archivos a,b     explicit files (relative to the repository root)
#   -Vencidas         sweep: open debts whose files were touched by code commits after the debt was noted
# A debt "hits" when one of its files is among the changed ones (strong) or shares a directory with one (weak).
# Open means State starts with "Abierta" and Priority is not "—". Warns only; exit code 0.
param(
    [string]$Rama = '',
    [string[]]$Archivos = @(),
    [switch]$Vencidas,
    [switch]$TodasLasPrioridades,
    [string]$Raiz = ''
)
$ErrorActionPreference = 'Stop'
if (-not $Raiz) { $Raiz = Split-Path -Parent $PSScriptRoot }
$registro = Join-Path $Raiz 'production\informes\deuda-tecnica.md'
if (-not (Test-Path -LiteralPath $registro)) { Write-Host 'comprobar-deuda: no hay registro de deuda.'; exit 0 }

function Get-OpenDebts {
    foreach ($linea in [System.IO.File]::ReadAllLines($registro)) {
        if ($linea -notmatch '^\| TD-\d+ ') { continue }
        $c = @($linea.Trim('|').Split('|') | ForEach-Object { $_.Trim() })
        if ($c.Count -lt 10) { continue }
        if ($c[7] -notmatch '^Abierta' -or $c[6] -eq '—') { continue }
        [pscustomobject]@{
            Id = $c[0]; Descripcion = $c[2]; Esfuerzo = $c[4]; Prioridad = $c[6]; Anadida = $c[8]
            Archivos = @($c[3].Split(',') | ForEach-Object { ($_ -replace '`', '').Trim() } | Where-Object { $_ -match '[\\/]' })
            Historia = $c[9]
        }
    }
}

function Get-Dir([string]$ruta) { ($ruta -replace '\\', '/').TrimEnd('/') -replace '/[^/]*$', '' }

$deudas = @(Get-OpenDebts)
$hallazgos = New-Object System.Collections.Generic.List[string]

if ($Vencidas) {
    # "Espera" debts wait for a trigger that a file-touch cannot tell apart from the story that noted them: too noisy, so only Alta and Media by default.
    $barrido = if ($TodasLasPrioridades) { $deudas } else { @($deudas | Where-Object { $_.Prioridad -in @('Alta', 'Media') }) }
    foreach ($d in $barrido) {
        foreach ($f in $d.Archivos) {
            $ruta = ($f -replace '\\', '/')
            if ($ruta -match '[*]') { continue }
            $log = @(& git -C $Raiz log --since="$($d.Anadida) 23:59" --format='%h %s' -- $ruta 2>$null | Where-Object { $_ -and $_ -notmatch '^\S+ (docs|Integra|Merge)' })
            if ($log.Count -gt 0) {
                $hallazgos.Add("$($d.Id) [$($d.Prioridad), $($d.Esfuerzo)] $ruta tocado $($log.Count) veces desde $($d.Anadida): $($log[0])")
                break
            }
        }
    }
    if ($hallazgos.Count -eq 0) { Write-Host 'comprobar-deuda: ninguna deuda abierta tiene sus archivos tocados despues de anotarse.'; exit 0 }
    Write-Host "comprobar-deuda: $($hallazgos.Count) deuda(s) abierta(s) con archivos tocados despues de anotarse (revisa si su disparador se cumplio, y si es S arreglala):"
    $hallazgos | ForEach-Object { Write-Host "  $_" }
    exit 0
}

if ($Rama) {
    $Archivos = @(& git -C $Raiz diff --name-only "main...$Rama" 2>$null)
}
$Archivos = @($Archivos | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() -replace '\\', '/' } | Where-Object { $_ -match '^(src|tools|tests|data)/' })
if ($Archivos.Count -eq 0) { Write-Host 'comprobar-deuda: sin archivos de codigo que comprobar.'; exit 0 }
$dirs = @($Archivos | ForEach-Object { Get-Dir $_ } | Sort-Object -Unique)

foreach ($d in $deudas) {
    $fuertes = @($d.Archivos | Where-Object { $Archivos -contains ($_ -replace '\\', '/') })
    if ($fuertes.Count -gt 0) {
        $hallazgos.Add("EXACTA $($d.Id) [$($d.Prioridad), esfuerzo $($d.Esfuerzo)] toca $($fuertes -join ', '): $($d.Descripcion.Substring(0, [Math]::Min(150, $d.Descripcion.Length)))")
        continue
    }
    $debiles = @($d.Archivos | Where-Object { $dirs -contains (Get-Dir $_) })
    if ($debiles.Count -gt 0) {
        $hallazgos.Add("CARPETA $($d.Id) [$($d.Prioridad), esfuerzo $($d.Esfuerzo)] misma carpeta que $($debiles[0]): $($d.Descripcion.Substring(0, [Math]::Min(120, $d.Descripcion.Length)))")
    }
}
if ($hallazgos.Count -eq 0) { Write-Host 'comprobar-deuda: la rama no toca archivos ni carpetas con deuda abierta.'; exit 0 }
Write-Host "comprobar-deuda: $($hallazgos.Count) deuda(s) abierta(s) afectadas (EXACTA = mismo archivo; CARPETA = misma carpeta, mira si su disparador se cumple):"
$hallazgos | ForEach-Object { Write-Host "  $_" }
exit 0
