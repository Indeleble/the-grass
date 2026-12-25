# Mechanical part of the batch closure of stories (skill /story-done, "Modo lote"). Run it from main.
#   powershell -NoProfile -File tools/cerrar-lote.ps1 -Epica <epic>                      report only
#   powershell -NoProfile -File tools/cerrar-lote.ps1 -Epica <epic> -Cerrar 001,002 -Notas "what the user accepted"
# Report: for each story marked Implementada in production/stories/<epic>/, runs comprobar-historia.ps1 (evidence and
# code review) and comprobar-premisas.ps1 on the src files of its "Archivos" section, and checks that the latest
# battery record (production/informes/baterias/) is PASS and that src, tests and data have not changed since its commit.
# Verdicts: COMPLETE, NOT ASSESSED (stale or missing battery), BLOCKED (a check fails). It never closes anything alone.
# -Cerrar: only for COMPLETE stories and after the user said yes. Sets "Hecha", adds the closing notes, updates the epic
# row and makes ONE commit. Exit code: 0 ok, 1 nothing to close or a story was refused. ASCII only (PowerShell 5.1).

param(
    [Parameter(Mandatory = $true)][string]$Epica,
    [string[]]$Cerrar = @(),
    [string]$Notas = '',
    [switch]$Todas,
    [string]$PieArchivo = '',
    [string]$Raiz = ''
)

$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if ([string]::IsNullOrEmpty($Raiz)) { $Raiz = Split-Path $PSScriptRoot -Parent }
$cerrar = @($Cerrar | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Get-Bateria {
    $carpeta = Join-Path $Raiz 'production\informes\baterias'
    $ultimo = Get-ChildItem $carpeta -Filter '20*-bateria*.md' -ErrorAction SilentlyContinue | Sort-Object Name | Select-Object -Last 1
    if (-not $ultimo) { return @{ Ok = $false; Motivo = 'no hay registro de bateria'; Nombre = '' } }
    $texto = [System.IO.File]::ReadAllText($ultimo.FullName, [System.Text.Encoding]::UTF8)
    $commit = [regex]::Match($texto, '\*\*Commit\*\*:\s*([0-9a-f]{7,})').Groups[1].Value
    if ($texto -notmatch 'Resultado\*\*:\s*PASS') { return @{ Ok = $false; Motivo = "la bateria $($ultimo.Name) no es PASS"; Nombre = $ultimo.Name } }
    & git -C $Raiz diff --quiet $commit HEAD -- src tests data
    if ($LASTEXITCODE -ne 0) { return @{ Ok = $false; Motivo = "src, tests o data cambiaron desde $commit ($($ultimo.Name))"; Nombre = $ultimo.Name } }
    return @{ Ok = $true; Motivo = ''; Nombre = $ultimo.Name; Commit = $commit }
}

function Get-IdDeHistoria {
    param([string]$Nombre)
    return [regex]::Match($Nombre, '^historia-(\d+[a-z]?\d*(?:-\d+[a-z]?)?(?:-\d+)?)-').Groups[1].Value
}

function Get-ArchivosSrc {
    param([string]$Texto)
    $seccion = [regex]::Match($Texto, '(?s)## Archivos(.*?)(?=\r?\n## |\z)').Groups[1].Value
    return @([regex]::Matches($seccion, '(?m)^\s*-\s+`?(src/[^\s`]+\.cs)') | ForEach-Object { $_.Groups[1].Value })
}

function Get-Problemas {
    param([string]$Archivo, [string]$Texto)
    $p = @()
    $salida = @(& powershell -NoProfile -File (Join-Path $PSScriptRoot 'comprobar-historia.ps1') -Ruta $Archivo -Raiz $Raiz 2>&1)
    if ($LASTEXITCODE -ne 0) { $p += @($salida | Where-Object { $_ -match '^\s+- ' } | ForEach-Object { $_.Trim().TrimStart('-').Trim() }) }
    $src = @(Get-ArchivosSrc $Texto | Where-Object { Test-Path -LiteralPath (Join-Path $Raiz $_) })
    if ($src.Count -gt 0) {
        $premisas = @(& powershell -NoProfile -File (Join-Path $PSScriptRoot 'comprobar-premisas.ps1') -Ruta ($src -join ',') -Raiz $Raiz 2>&1)
        if ($LASTEXITCODE -ne 0) { $p += @($premisas | Where-Object { $_ -match '^src/' } | ForEach-Object { "premisa: $_" }) }
    }
    return $p
}

function Set-FilaDeEpica {
    param([string[]]$Lineas, [string]$Id)
    $columna = -1
    for ($i = 0; $i -lt $Lineas.Count; $i++) {
        if (-not $Lineas[$i].StartsWith('|')) { $columna = -1; continue }
        $celdas = @($Lineas[$i].Split('|') | ForEach-Object { $_.Trim() })
        $estado = [array]::IndexOf($celdas, 'Estado')
        if ($estado -ge 0) { $columna = $estado; continue }
        if ($columna -lt 0 -or $columna -ge $celdas.Count) { continue }
        $nombre = ($celdas[1] -replace '^\[([^\]]*)\]\([^)]*\)', '$1') -replace '[^\w-]+$', ''
        if ($nombre -eq $Id) {
            $partes = $Lineas[$i].Split('|')
            $partes[$columna] = ' Hecha '
            $Lineas[$i] = $partes -join '|'
            return $true
        }
    }
    return $false
}

$carpeta = Join-Path $Raiz "production\stories\$Epica"
if (-not (Test-Path -LiteralPath $carpeta)) { Write-Host "No existe la carpeta de historias '$Epica'."; exit 1 }
$bateria = Get-Bateria
$veredictos = @()
foreach ($f in Get-ChildItem $carpeta -Filter 'historia-*.md' | Sort-Object Name) {
    $texto = [System.IO.File]::ReadAllText($f.FullName, [System.Text.Encoding]::UTF8)
    # Some cards keep the whole header on one line, so the state may not open it.
    if ($texto -notmatch '(?m)^>[^\r\n]*?\*\*Estado\*\*:\s*\**\s*Implementada') { continue }
    $id = Get-IdDeHistoria $f.Name
    $problemas = @(Get-Problemas $f.FullName $texto)
    $veredicto = if ($problemas.Count -gt 0) { 'BLOCKED' } elseif (-not $bateria.Ok) { 'NOT ASSESSED' } else { 'COMPLETE' }
    $motivo = if ($problemas.Count -gt 0) { $problemas -join '; ' } elseif (-not $bateria.Ok) { $bateria.Motivo } else { '' }
    $veredictos += [pscustomobject]@{ Id = $id; Veredicto = $veredicto; Motivo = $motivo; Archivo = $f.FullName; Nombre = $f.Name }
}
if ($cerrar.Count -eq 0) {
    foreach ($v in ($veredictos | Where-Object { $Todas -or $_.Veredicto -ne 'COMPLETE' })) { Write-Host ("{0,-13} {1,-8} {2}" -f $v.Veredicto, $v.Id, $v.Motivo) }
    $listas = @($veredictos | Where-Object { $_.Veredicto -eq 'COMPLETE' } | ForEach-Object { $_.Id })
    Write-Host "Implementadas: $($veredictos.Count). Completas: $($listas.Count) ($($listas -join ',')). Bateria: $(if ($bateria.Ok) { $bateria.Nombre + ' al dia' } else { $bateria.Motivo })."
    exit 0
}

if ($cerrar -contains 'todas') { $cerrar = @($veredictos | Where-Object { $_.Veredicto -eq 'COMPLETE' } | ForEach-Object { $_.Id }) }
$fecha = Get-Date -Format 'yyyy-MM-dd'
$rutaEpica = Join-Path $Raiz "production\epics\$Epica.md"
$lineasEpica = [System.IO.File]::ReadAllText($rutaEpica, [System.Text.Encoding]::UTF8) -split "`n"
$cerradas = @(); $archivos = @()
foreach ($id in $cerrar) {
    $v = $veredictos | Where-Object { $_.Id -eq $id } | Select-Object -First 1
    if (-not $v -or $v.Veredicto -ne 'COMPLETE') { Write-Host "RECHAZADA $id : no esta COMPLETE ($(if ($v) { $v.Veredicto + ' ' + $v.Motivo } else { 'no es Implementada' }))."; continue }
    $texto = [System.IO.File]::ReadAllText($v.Archivo, [System.Text.Encoding]::UTF8)
    # A state line of its own is replaced whole; inside a shared line, only up to the next field.
    $patron = if ($texto -match '(?m)^> \*\*Estado\*\*:') { '(?m)^(> )\*\*Estado\*\*:[^\r\n]*' } else { "(?m)^(>[^\r\n]*?)\*\*Estado\*\*:[^$([char]0x00B7)\r\n]*?(?=\s*$([char]0x00B7)|\r?$)" }
    $texto = ([regex]$patron).Replace($texto, ('${1}' + "**Estado**: Hecha ($fecha)"), 1)
    $aceptado = if ($Notas) { $Notas } else { 'cierre en lote, sin notas' }
    $texto = $texto.TrimEnd() + "`n`n## Notas de cierre`n**Cerrada**: $fecha (cierre en lote) $([char]0x00B7) **Evidencias**: $($bateria.Nombre) (commit $($bateria.Commit)), comprobar-historia y comprobar-premisas sin problemas $([char]0x00B7) **Revisi$([char]0x00F3)n**: secci$([char]0x00F3)n Revisi$([char]0x00F3)n de c$([char]0x00F3)digo de esta ficha $([char]0x00B7) **Aceptado por el usuario**: $aceptado`n"
    [System.IO.File]::WriteAllText($v.Archivo, $texto, $utf8)
    if (-not (Set-FilaDeEpica $lineasEpica $id)) { Write-Host "AVISO: la fila $id no esta una vez en la epica; actualizala a mano." }
    $cerradas += $id; $archivos += "production/stories/$Epica/$($v.Nombre)"
}
if ($cerradas.Count -eq 0) { Write-Host 'No se cierra nada.'; exit 1 }
[System.IO.File]::WriteAllText($rutaEpica, ($lineasEpica -join "`n"), $utf8)
$archivos += "production/epics/$Epica.md"
$pie = @()
if ($PieArchivo -and (Test-Path -LiteralPath $PieArchivo)) { $pie = @('-m', [System.IO.File]::ReadAllText($PieArchivo).Trim()) }
& git -C $Raiz add -- $archivos
& git -C $Raiz commit -q -m "docs($Epica): cierra $($cerradas.Count) historias ($($cerradas -join ', '))" @pie -- $archivos
Write-Host "Cerradas en $Epica : $($cerradas.Count) historias. Un commit."
exit 0
