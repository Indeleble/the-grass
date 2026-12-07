# Comprueba que un cambio en la superficie pública de ModApi sube la versión como exige ADR-0021 D6.
# Compara la lista dorada en dos referencias de git (por defecto, main contra el estado de trabajo de HEAD).
# Uso: powershell -NoProfile -File tools\comprobar-superficie-modapi.ps1 [-Desde main] [-Hasta sesion/<nombre>]
# Salida: 0 = correcto, 1 = versión que no corresponde, 2 = no se pudo leer la lista.
param(
    [string]$Desde = 'main',
    [string]$Hasta = 'HEAD'
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ruta = 'tests/Simulation.Tests/Architecture/modapi-surface.txt'
$raiz = Split-Path -Parent $PSScriptRoot

function Read-Golden([string]$ref) {
    $texto = git -C $raiz show "${ref}:${ruta}" 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $texto) { return $null }
    $lineas = @($texto)
    if ($lineas[0] -notmatch '^# version (\d+)\.(\d+)\.(\d+)$') { return $null }
    [pscustomobject]@{
        Version = [version]"$($Matches[1]).$($Matches[2]).$($Matches[3])"
        Lines   = $lineas | Select-Object -Skip 1
    }
}

$antes = Read-Golden $Desde
$despues = Read-Golden $Hasta
if (-not $antes -or -not $despues) {
    Write-Output "No se pudo leer la lista dorada en '$Desde' o en '$Hasta' ($ruta)."
    exit 2
}

$quitadas = @($antes.Lines | Where-Object { $despues.Lines -notcontains $_ })
$anadidas = @($despues.Lines | Where-Object { $antes.Lines -notcontains $_ })
$v0 = $antes.Version
$v1 = $despues.Version

if ($v1 -lt $v0) {
    Write-Output "ERROR: la versión baja de $v0 a $v1."
    exit 1
}
if ($quitadas.Count -eq 0 -and $anadidas.Count -eq 0) {
    Write-Output "Superficie sin cambios (versión $v0 -> $v1): correcto."
    exit 0
}
if ($v1 -eq $v0) {
    Write-Output "ERROR: la superficie cambió ($($quitadas.Count) líneas quitadas o cambiadas, $($anadidas.Count) añadidas) y la versión sigue en $v0."
    exit 1
}

# Quitar o cambiar una firma es MAYOR; solo añadir es MENOR (ADR-0021 D6).
# Mientras el MAYOR es 0 (hasta el cargador de mods), MAYOR se admite como subida de MENOR.
$rompe = $quitadas.Count -gt 0
if ($rompe) {
    $subeMayor = $v1.Major -gt $v0.Major
    $subeMenorEnCero = ($v0.Major -eq 0) -and ($v1.Major -eq 0) -and ($v1.Minor -gt $v0.Minor)
    if (-not ($subeMayor -or $subeMenorEnCero)) {
        Write-Output "ERROR: se quitaron o cambiaron $($quitadas.Count) líneas de la superficie, lo que exige subir MAYOR (en 0.x, MENOR), y la versión pasó de $v0 a $v1."
        exit 1
    }
} elseif (($v1.Major -eq $v0.Major) -and ($v1.Minor -eq $v0.Minor)) {
    Write-Output "ERROR: solo se añadió superficie ($($anadidas.Count) líneas), lo que exige subir al menos MENOR, y la versión pasó de $v0 a $v1."
    exit 1
}
$tipo = if ($rompe) { 'rompe compatibilidad' } else { 'solo añade' }
Write-Output "Superficie cambiada ($tipo) y versión $v0 -> ${v1}: correcto."
exit 0
