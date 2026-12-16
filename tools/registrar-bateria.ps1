# Runs the full test battery from the main checkout and writes its record in production/informes/baterias/
# (see its README and .claude/rules/sesiones.md). Nothing else should be compiling: run it alone.
#   powershell -NoProfile -File tools/registrar-bateria.ps1 [-Nota "free text"]
# Takes about 26 minutes: launch it in the background (run_in_background) and wait for its single notice.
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
$salida = & dotnet test (Join-Path $Raiz 'TheGrass.sln') 2>&1
$minutos = [math]::Round(((Get-Date) - $inicio).TotalMinutes, 1)
$lineas = @($salida | Where-Object { $_ -match '^(Correctas!|Con error!)' })
$fallos = @($salida | Where-Object { $_ -match '^\s*(Error|Failed|Con error)\b.*\S' -and $_ -notmatch '^Con error!' } | Select-Object -First 15)
$verde = ($lineas.Count -gt 0) -and (@($lineas | Where-Object { $_ -match '^Con error!' }).Count -eq 0)
$resultado = if ($verde) { 'PASS' } else { 'FAIL' }

$fecha = Get-Date -Format 'yyyy-MM-dd'
$carpeta = Join-Path $Raiz 'production\informes\baterias'
$ruta = Join-Path $carpeta "$fecha-bateria.md"
if (Test-Path -LiteralPath $ruta) { $ruta = Join-Path $carpeta "$fecha-bateria-b.md" }
$cuerpo = @("# Bateria completa del $fecha", "**Commit**: $commit (main al empezar) $([char]0x00B7) **Resultado**: $resultado")
foreach ($l in $lineas) {
    $dll = [regex]::Match($l, 'TheGrass\.([A-Za-z.]+)\.dll').Groups[1].Value
    $ok = [regex]::Match($l, 'Superado:\s*(\d+)').Groups[1].Value
    $ko = [regex]::Match($l, 'Con error:\s*(\d+)').Groups[1].Value
    $tot = [regex]::Match($l, 'Total:\s*(\d+)').Groups[1].Value
    $cuerpo += "- ${dll}: $ok/$tot superadas, $ko con error"
}
if ($lineas.Count -eq 0) { $cuerpo += '- No hay lineas de resultado: la bateria no llego a ejecutarse (error de compilacion?).' }
if ($fallos.Count -gt 0) { $cuerpo += '- Primeros fallos:'; $cuerpo += ($fallos | ForEach-Object { "  - $($_.ToString().Trim())" }) }
$cuerpo += "- Notas: dotnet test TheGrass.sln sin filtro, $minutos min.$(if ($Nota) { ' ' + $Nota })"
[System.IO.File]::WriteAllText($ruta, (($cuerpo -join "`n") + "`n"), (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Registro: $ruta ($resultado, $minutos min)"
$relativa = $ruta.Substring($Raiz.TrimEnd('\').Length + 1).Replace('\', '/')
& git -C $Raiz add -- $relativa
& git -C $Raiz commit -q -m "produccion: bateria completa del $fecha ($resultado)" -- $relativa
if ($verde) { exit 0 } else { exit 1 }
