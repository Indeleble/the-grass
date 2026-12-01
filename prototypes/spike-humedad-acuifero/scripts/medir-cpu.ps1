# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: SP-7 humedad y acuífero. Fecha: 2026-12-01
# Whole CPU batch in one run (M2, M6, M7, M8). Writes every result to ..\resultados\. Launch once and wait.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-humedad\prototypes\spike-humedad-acuifero\scripts\medir-cpu.ps1"
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$res = Join-Path $raiz 'resultados'
$sim = Join-Path $raiz 'sim'
$agua = Join-Path $raiz 'sim-agua'
dotnet build (Join-Path $sim 'Banco.csproj') -c Release -nologo -v q | Out-Null
dotnet build (Join-Path $agua 'Banco.csproj') -c Release -nologo -v q | Out-Null
$banco = Join-Path $sim 'bin\Release\net8.0\Banco.dll'
$bancoAgua = Join-Path $agua 'bin\Release\net8.0\Banco.dll'

function Invoke-Afin([string]$dll, [string]$wd, [string[]]$argv) {
    # Same affinity as the water spikes: 16 logical processors (P-cores with HT), mask 0xFFFF
    $linea = (@($dll) + $argv | ForEach-Object { if ($_ -match ' ') { '"' + $_ + '"' } else { $_ } }) -join ' '
    $p = Start-Process -FilePath 'dotnet' -ArgumentList $linea -WorkingDirectory $wd -NoNewWindow -PassThru
    $p.ProcessorAffinity = [IntPtr]0xFFFF
    $p.WaitForExit()
}

# M2 + M8 + hash vs threads: 4 km, N = 7 (n=1 at 15 days), 25 (n=4 at 15 days), 37 (n=4 at 10 days)
Invoke-Afin $banco $sim @('cpu', '--size', '2000', '--subpasos', '7,25,37', '--hilos', '1,8,16', '--reps', '3', '--out', (Join-Path $res '2026-12-01-cpu-4km.txt'))

# M6: hash of the moisture kernel and of the water twin with different CPU extensions and tiering
$variantes = [ordered]@{
    'base'     = @{}
    'noavx512' = @{ DOTNET_EnableAVX512F = '0' }
    'noavx2'   = @{ DOTNET_EnableAVX2 = '0' }
    'noavx'    = @{ DOTNET_EnableAVX = '0' }
    'notiered' = @{ DOTNET_TieredCompilation = '0' }
    'r2r-off'  = @{ DOTNET_ReadyToRun = '0'; DOTNET_TieredPGO = '0' }
}
foreach ($v in $variantes.Keys) {
    foreach ($k in $variantes[$v].Keys) { Set-Item -Path "Env:$k" -Value $variantes[$v][$k] }
    Invoke-Afin $banco $sim @('cpu', '--size', '1000', '--solo-hash', '--subpasos', '25', '--hilos', '1,16', '--out', (Join-Path $res "2026-12-01-hash-humedad-$v.txt"))
    Invoke-Afin $bancoAgua $agua @('det', '--methods', 'intlag', '--out', (Join-Path $res "2026-12-01-hash-agua-$v.txt"))
    foreach ($k in $variantes[$v].Keys) { Remove-Item -Path "Env:$k" }
}

# M7: active chunks over a year (1 km), n = 4 at 15 days
Invoke-Afin $banco $sim @('anio', '--size', '500', '--n', '4', '--out', (Join-Path $res '2026-12-01-anio.txt'))
'medir-cpu: fin'
