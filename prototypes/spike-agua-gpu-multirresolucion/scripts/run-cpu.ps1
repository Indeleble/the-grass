# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
# CPU measurements in sequence (never at the same time as the GPU ones). Run from the spike folder:
#   powershell -NoProfile -File scripts/run-cpu.ps1
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
dotnet build sim/Banco.csproj -c Release | Out-Null
$exe = 'sim/bin/Release/net8.0/Banco.dll'
dotnet $exe fid --methods intpar --out resultados/fid-intpar.txt
dotnet $exe tormenta --methods int,mr,int8 --out resultados/tormenta-coste-4km.txt
dotnet $exe dep --methods int,mr --out resultados/depresiones.txt
dotnet $exe tormenta-fid --methods int,mr,int8 --out resultados/tormenta-fid.txt
