# SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
# Single run of the whole closed list: build, stage the mods folder, run CON, ED and EXP, write resultados/.
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-mods\scripts\medir-mods.ps1"
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$fecha = Get-Date -Format 'yyyy-MM-dd-HHmm'
$res = Join-Path $raiz 'resultados'
$inst = Join-Path $raiz 'instalado'
$exp = Join-Path $raiz 'exportado'
New-Item -ItemType Directory -Force $res | Out-Null
$log = Join-Path $res "$fecha-registro.txt"
function Paso([string]$t) { "== $t" | Tee-Object -FilePath $log -Append | Write-Host }
function Ejecutar([string]$exe, [string[]]$a) {
    "> $exe $($a -join ' ')" | Out-File $log -Append
    $ErrorActionPreference = 'Continue' # native stderr is logged, not thrown
    & $exe @a 2>&1 | ForEach-Object { "$_" } | Out-File $log -Append
    "exit=$LASTEXITCODE" | Out-File $log -Append
}

Paso 'build .NET (Release)'
foreach ($p in 'consola\SpikeModsConsola.csproj', 'mods\ok\ModOk.csproj', 'mods\falla\ModFalla.csproj', 'mods\lento\ModLento.csproj', 'mods\dep2\ModDep2.csproj') {
    Ejecutar 'dotnet' @('build', '-c', 'Release', '-nologo', '-v', 'q', (Join-Path $raiz $p))
}

Paso 'carpeta de mods instalada'
if (Test-Path $inst) { Remove-Item -Recurse -Force $inst }
Copy-Item -Recurse (Join-Path $raiz 'manifiestos') (Join-Path $inst 'mods')
Copy-Item -Recurse (Join-Path $raiz 'datos\data') (Join-Path $inst 'data')
Copy-Item (Join-Path $raiz 'parametros.json') $inst
$salidas = @{ ok = 'mods\ok'; falla = 'mods\falla'; lento = 'mods\lento'; bucle = 'mods\lento'; dep2 = 'mods\dep2' }
foreach ($id in $salidas.Keys) {
    Get-ChildItem (Join-Path $raiz "$($salidas[$id])\bin\Release\net8.0") -File |
        Where-Object { $_.Extension -in '.dll', '.json' } | Copy-Item -Destination (Join-Path $inst "mods\$id")
}

Paso 'CON'
$con = Join-Path $raiz 'consola\bin\Release\net8.0\SpikeModsConsola.exe'
Ejecutar $con @((Join-Path $inst 'parametros.json'), (Join-Path $inst 'mods'), (Join-Path $inst 'data'), (Join-Path $res "$fecha-CON.txt"))

Paso 'pcks de mods (flujo del modder: --export-pack)'
New-Item -ItemType Directory -Force (Join-Path $inst 'pcks') | Out-Null
foreach ($m in 'mod_a', 'mod_b') {
    $dir = Join-Path $raiz "pcks\$m"
    Ejecutar $godot @('--headless', '--path', $dir, '--import')
    Ejecutar $godot @('--headless', '--path', $dir, '--export-pack', 'Windows Desktop', (Join-Path $inst "pcks\$m.pck"))
    $rutas = [regex]::Matches([IO.File]::ReadAllText((Join-Path $inst "pcks\$m.pck"), [Text.Encoding]::GetEncoding(28591)), '(res://)?[A-Za-z0-9_./-]+\.(txt|tscn|tres|gd|gdc|binary|bin|cfg|remap|import)') |
        ForEach-Object { $_.Value } | Sort-Object -Unique
    $rutas | Out-File (Join-Path $res "$fecha-pck-$m-rutas.txt")
}

$argsJuego = @('--', "--parametros=$(Join-Path $inst 'parametros.json')", "--mods=$(Join-Path $inst 'mods')",
    "--datos=$(Join-Path $inst 'data')", "--pcks=$(Join-Path $inst 'pcks')")
$godotDir = Join-Path $raiz 'godot'

Paso 'ED (binario del editor, --path)'
Ejecutar 'dotnet' @('build', '-nologo', '-v', 'q', (Join-Path $godotDir 'SpikeGodot.csproj'))
Ejecutar $godot @('--headless', '--path', $godotDir, '--import')
Ejecutar $godot (@('--headless', '--path', $godotDir) + $argsJuego + @("--salida=$(Join-Path $res "$fecha-ED.txt")"))

Paso 'EXP (exportado release Windows x86_64)'
if (Test-Path $exp) { Remove-Item -Recurse -Force $exp }
New-Item -ItemType Directory -Force $exp | Out-Null
# The .NET export needs a solution next to the project (not versioned: *.sln is ignored).
if (-not (Test-Path (Join-Path $godotDir 'SpikeGodot.sln'))) {
    Ejecutar 'dotnet' @('new', 'sln', '-n', 'SpikeGodot', '-o', $godotDir)
    Ejecutar 'dotnet' @('sln', (Join-Path $godotDir 'SpikeGodot.sln'), 'add', (Join-Path $godotDir 'SpikeGodot.csproj'))
}
Ejecutar $godot @('--headless', '--path', $godotDir, '--export-release', 'Windows Desktop', (Join-Path $exp 'SpikeGodot.exe'))
foreach ($d in 'mods', 'data', 'pcks') { Copy-Item -Recurse (Join-Path $inst $d) (Join-Path $exp $d) }
Copy-Item (Join-Path $inst 'parametros.json') $exp
$argsExp = @('--headless', '--', "--parametros=$(Join-Path $exp 'parametros.json')", "--mods=$(Join-Path $exp 'mods')",
    "--datos=$(Join-Path $exp 'data')", "--pcks=$(Join-Path $exp 'pcks')", "--salida=$(Join-Path $res "$fecha-EXP.txt")")
# The release export has no console wrapper here: run the GUI exe and wait for it (the report goes to --salida).
"> SpikeGodot.exe $($argsExp -join ' ')" | Out-File $log -Append
$pr = Start-Process -FilePath (Join-Path $exp 'SpikeGodot.exe') -ArgumentList ($argsExp | ForEach-Object { "`"$_`"" }) -Wait -PassThru `
    -RedirectStandardOutput (Join-Path $res "$fecha-EXP-stdout.txt") -RedirectStandardError (Join-Path $res "$fecha-EXP-stderr.txt")
"exit=$($pr.ExitCode)" | Out-File $log -Append

Paso 'M12 coste de la exportación'
$dataDir = Get-ChildItem $exp -Directory | Where-Object Name -like 'data_*' | Select-Object -First 1
$m12 = Join-Path $res "$fecha-M12.txt"
if ($dataDir) {
    $dlls = Get-ChildItem $dataDir.FullName -Recurse -File -Filter *.dll
    "carpeta=$($dataDir.Name)" | Out-File $m12
    "dll=$($dlls.Count); MB_total=$([math]::Round(((Get-ChildItem $dataDir.FullName -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), 1))" | Out-File $m12 -Append
    $dlls | Where-Object { $_.Name -match 'Json|Humanizer|ModApi|SharedDep|SpikeModHost|SpikeGodot|GodotSharp' } |
        ForEach-Object { "$($_.Name) $([math]::Round($_.Length / 1KB)) KB" } | Out-File $m12 -Append
    "satelites_humanizer=$((Get-ChildItem $dataDir.FullName -Recurse -File -Filter Humanizer.resources.dll).Count)" | Out-File $m12 -Append
} else { 'sin carpeta data_*' | Out-File $m12 }
Get-ChildItem $exp | ForEach-Object { $_.Name } | Out-File $m12 -Append
Paso 'fin'
