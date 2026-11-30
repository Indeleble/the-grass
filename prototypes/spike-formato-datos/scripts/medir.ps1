# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿TOML o JSON con esquema para data/? (SP-5) / Fecha: 2026-11-30
# Tanda única: compila en Release, lista paquetes (M1), mide M2–M9 y calcula el hash dos veces (M8).
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$proyecto = Join-Path $raiz 'FormatoDatos.csproj'
$res = Join-Path $raiz 'resultados'
$sello = Get-Date -Format 'yyyy-MM-dd_HHmm'
New-Item -ItemType Directory -Force $res | Out-Null

dotnet build $proyecto -c Release -nologo -v q | Out-Null
dotnet list $proyecto package --include-transitive | Out-File -Encoding utf8 (Join-Path $res "paquetes-$sello.txt")
dotnet run --project $proyecto -c Release --no-build -- medir | Out-File -Encoding utf8 (Join-Path $res "medida-$sello.txt")
$h1 = dotnet run --project $proyecto -c Release --no-build -- hash
$h2 = dotnet run --project $proyecto -c Release --no-build -- hash
@('ejecucion 1') + $h1 + @('ejecucion 2') + $h2 + @("iguales entre ejecuciones: $((($h1 -join ';') -eq ($h2 -join ';')))") |
    Out-File -Encoding utf8 (Join-Path $res "hash-$sello.txt")
"hecho: $sello"
