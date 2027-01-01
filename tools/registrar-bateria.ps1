# Runs the full test battery from the main checkout and writes its record in production/informes/baterias/
# (see its README and .claude/rules/sesiones.md). Nothing else should be compiling: run it alone.
#   powershell -NoProfile -File tools/registrar-bateria.ps1 [-Nota "free text"]
# Takes about 12 minutes (estimate, not yet measured in this form): launch it in the background (run_in_background) and wait for its single notice.
# Exit code: 0 all green, 1 failures (the record says so), 2 not run. ASCII only (Windows PowerShell 5.1).

param(
    [string]$Nota = '',
    [string]$Raiz = ''
)

$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if ([string]::IsNullOrEmpty($Raiz)) { $Raiz = Split-Path $PSScriptRoot -Parent }
$siempreModificado = 'production/informes/metricas/uso-de-sesiones.csv'
$sucio = @(& git -C $Raiz status --porcelain --untracked-files=no | Where-Object { $_.Substring(3) -ne $siempreModificado })
if ($sucio.Count -gt 0) { Write-Host "NO SE PASA: main tiene cambios sin commit:`n$($sucio -join "`n")"; exit 2 }
if ((& git -C $Raiz branch --show-current) -ne 'main') { Write-Host 'NO SE PASA: no estas en main.'; exit 2 }

$commit = (& git -C $Raiz rev-parse --short HEAD).Trim()
$inicio = Get-Date
$solucion = Join-Path $Raiz 'TheGrass.sln'
# Fast tests stay in Debug (StepPublication only guards reused buffers there); slow ones run in Release, much quicker.
$tandas = @(
    @{ Nombre = 'rapidas, Debug'; Argumentos = @('--filter', 'Category!=Slow') },
    @{ Nombre = 'lentas, Release'; Argumentos = @('-c', 'Release', '--filter', 'Category=Slow') }
)
$resumen = @()
$fallos = @()
$verde = $true
foreach ($tanda in $tandas) {
    $argumentos = $tanda.Argumentos
    $salida = & dotnet test $solucion @argumentos 2>&1
    $codigo = $LASTEXITCODE
    $lineas = @($salida | Where-Object { $_ -match '^(Correctas!|Con error!)' })
    if ($codigo -ne 0 -or $lineas.Count -eq 0) { $verde = $false }
    foreach ($l in $lineas) {
        $dll = [regex]::Match($l, 'TheGrass\.([A-Za-z.]+)\.dll').Groups[1].Value
        $ok = [regex]::Match($l, 'Superado:\s*(\d+)').Groups[1].Value
        $ko = [regex]::Match($l, 'Con error:\s*(\d+)').Groups[1].Value
        $tot = [regex]::Match($l, 'Total:\s*(\d+)').Groups[1].Value
        $resumen += "- ${dll} ($($tanda.Nombre)): $ok/$tot superadas, $ko con error"
    }
    if ($lineas.Count -eq 0) { $resumen += "- $($tanda.Nombre): no hay lineas de resultado, la tanda no llego a ejecutarse (error de compilacion?)." }
    $fallos += @($salida | Where-Object { $_ -match '^\s*(Error|Failed|Con error)\b.*\S' -and $_ -notmatch '^Con error!' } | Select-Object -First 15)
}
$minutos = [math]::Round(((Get-Date) - $inicio).TotalMinutes, 1)
$resultado = if ($verde) { 'PASS' } else { 'FAIL' }

$fecha = Get-Date -Format 'yyyy-MM-dd'
$carpeta = Join-Path $Raiz 'production\informes\baterias'
$ruta = Join-Path $carpeta "$fecha-bateria.md"
foreach ($letra in 'b', 'c', 'd', 'e', 'f', 'g', 'h') {
    if (-not (Test-Path -LiteralPath $ruta)) { break }
    $ruta = Join-Path $carpeta "$fecha-bateria-$letra.md"
}
$cuerpo = @("# Bateria completa del $fecha", "**Commit**: $commit (main al empezar) $([char]0x00B7) **Resultado**: $resultado") + $resumen
if ($fallos.Count -gt 0) { $cuerpo += '- Primeros fallos:'; $cuerpo += ($fallos | ForEach-Object { "  - $($_.ToString().Trim())" }) }
$cuerpo += "- Notas: TheGrass.sln entera, rapidas en Debug y lentas en Release, $minutos min.$(if ($Nota) { ' ' + $Nota })"
[System.IO.File]::WriteAllText($ruta, (($cuerpo -join "`n") + "`n"), (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Registro: $ruta ($resultado, $minutos min)"
$relativa = $ruta.Substring($Raiz.TrimEnd('\').Length + 1).Replace('\', '/')
& git -C $Raiz add -- $relativa
& git -C $Raiz commit -q -m "produccion: bateria completa del $fecha ($resultado)" -- $relativa
# Backup (user, 2027-01-01): main goes to GitHub after every green battery, never after a red one.
if ($verde) {
    & git -C $Raiz push -q origin main
    if ($LASTEXITCODE -ne 0) { Write-Host 'AVISO: no se pudo subir main a GitHub.' }
    else { Write-Host 'main subido a GitHub.' }
}
if ($verde) { exit 0 } else { exit 1 }
