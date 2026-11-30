# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-4 ¿qué tipo real y qué funciones son deterministas y a qué coste? / Fecha: 2026-11-30
# Single batch for the whole spike (lista cerrada de la ficha). Writes every run to ..\resultados\.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sim = Join-Path $root 'sim'
$res = Join-Path $root 'resultados'
$dll = Join-Path $sim 'bin\Release\net8.0\Banco.dll'
New-Item -ItemType Directory -Force $res | Out-Null

dotnet build (Join-Path $sim 'Banco.csproj') -c Release -v q -nologo
if ($LASTEXITCODE -ne 0) { throw 'build failed' }

function Invoke-Run([string]$name, [string[]]$runArgs) {
    $out = Join-Path $res "2026-11-30-$name.txt"
    Push-Location $sim
    try { dotnet $dll @runArgs --out $out | Out-Null } finally { Pop-Location }
    if ($LASTEXITCODE -ne 0) { throw "$name failed" }
    Write-Host "done $name"
}

# M1: two processes with N threads, one with 1 thread.
Invoke-Run 'det-n24-a' @('det', '--threads', '24')
Invoke-Run 'det-n24-b' @('det', '--threads', '24')
Invoke-Run 'det-n1' @('det', '--threads', '1', '--no-ref')

# M2: simulated CPU without FMA/AVX (JIT) and CRT math without its FMA3 path.
$env:DOTNET_EnableFMA = '0'; $env:DOTNET_EnableAVX2 = '0'; $env:DOTNET_EnableAVX = '0'
try { Invoke-Run 'det-nofma' @('det', '--threads', '24', '--crt-fma', '0', '--no-ref') }
finally { Remove-Item Env:DOTNET_EnableFMA, Env:DOTNET_EnableAVX2, Env:DOTNET_EnableAVX }

# M6 and M7/M8.
Invoke-Run 'coste' @('coste')
Invoke-Run 'cant' @('cant', '--acts-millions', '1000')
