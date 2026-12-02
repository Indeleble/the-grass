# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-9 ¿cuánto ocupa y tarda guardar una partida de 4 y 8 km y qué parte del terreno se guarda como diferencias? / Fecha: 2026-12-01
# Single batch of the closed list G1–G6 (ficha docs/30-investigacion/spike-guardado.md). One launch; every result goes to resultados/.
$ErrorActionPreference = 'Stop'
$spike = Split-Path -Parent $PSScriptRoot
$sim = Join-Path $spike 'sim'
$res = Join-Path $spike 'resultados'
$dll = Join-Path $sim 'bin\Release\net8.0\Banco.dll'
$fecha = Get-Date -Format 'yyyy-MM-dd'
New-Item -ItemType Directory -Force $res | Out-Null
Set-Location $spike   # tmp/ (save files, ignored by git) lives here

dotnet build (Join-Path $sim 'Banco.csproj') -c Release | Out-Null
function Run([string]$tag, [string[]]$argv) {
    $out = Join-Path $res "$fecha-$tag.txt"
    Write-Host "== $tag $(Get-Date -Format 'HH:mm:ss')"
    & dotnet $dll @argv --out $out | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host "   FAILED ($LASTEXITCODE)" }
}

# G5 first: it can discard a design
Run 'g5-det-4km' @('det', '--size', '4000', '--plantas', '1000000', '--editados', '0.05', '--pasos', '20', '--modos', 'A,B,C', '--codecs', 'C0,C1', '--hilos1', '--control')
Run 'g5-det-8km' @('det', '--size', '8000', '--plantas', '10000000', '--editados', '0.25', '--pasos', '10', '--modos', 'C', '--codecs', 'C1')

# G1: sizes and compression per section
Run 'g1-secciones-4km' @('secciones', '--size', '4000', '--reps', '3')
Run 'g1-secciones-8km' @('secciones', '--size', '8000', '--reps', '1')

# G2/G3/G6: end-to-end save and load
foreach ($size in @('4000', '8000')) {
    $reps = '3'; $warm = if ($size -eq '4000') { '1' } else { '0' }
    foreach ($pl in @('1000000', '10000000')) {
        Run "g2-$size-$pl-0" @('guardar', '--size', $size, '--plantas', $pl, '--editados', '0', '--modos', 'B,C', '--reps', $reps, '--warm', $warm)
        Run "g2-$size-$pl-5" @('guardar', '--size', $size, '--plantas', $pl, '--editados', '0.05', '--modos', 'A,B,C', '--reps', $reps, '--warm', $warm)
        Run "g2-$size-$pl-25" @('guardar', '--size', $size, '--plantas', $pl, '--editados', '0.25', '--modos', 'B,C', '--reps', $reps, '--warm', $warm)
    }
}

# G4: background save
Run 'g4-fondo-4km' @('fondo', '--size', '4000', '--plantas', '1000000', '--editados', '0.05', '--reps', '3')
Run 'g4-fondo-8km' @('fondo', '--size', '8000', '--plantas', '10000000', '--editados', '0.25', '--reps', '3')
Write-Host "== fin $(Get-Date -Format 'HH:mm:ss')"
