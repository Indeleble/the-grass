# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿se cumplen en Godot 4.7.2 mono las comprobaciones de ADR-0027? / Fecha: 2026-12-06
# Single run of the closed list: build, import, checks x3 + capture in the editor binary, export, checks + capture exported.
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-traduccion-motor\scripts\medir.ps1"
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$fecha = Get-Date -Format 'yyyy-MM-dd-HHmm'
$res = Join-Path $raiz 'resultados'
$exp = Join-Path $raiz 'exportado'
$godotDir = Join-Path $raiz 'godot'
$extpo = Join-Path $raiz 'externo\external_es.po'
New-Item -ItemType Directory -Force $res | Out-Null
$log = Join-Path $res "$fecha-registro.txt"
function Paso([string]$t) { "== $t" | Tee-Object -FilePath $log -Append | Write-Host }
function Ejecutar([string]$exe, [string[]]$a) {
    "> $exe $($a -join ' ')" | Out-File $log -Append
    $ErrorActionPreference = 'Continue' # native stderr is logged, not thrown
    & $exe @a 2>&1 | ForEach-Object { "$_" } | Out-File $log -Append
    "exit=$LASTEXITCODE" | Out-File $log -Append
}
function Exportado([string[]]$a, [string]$nombre) {
    "> SpikeGodot.exe $($a -join ' ')" | Out-File $log -Append
    $pr = Start-Process -FilePath (Join-Path $exp 'SpikeGodot.exe') -ArgumentList ($a | ForEach-Object { "`"$_`"" }) -Wait -PassThru `
        -RedirectStandardOutput (Join-Path $res "$fecha-$nombre-stdout.txt") -RedirectStandardError (Join-Path $res "$fecha-$nombre-stderr.txt")
    "exit=$($pr.ExitCode)" | Out-File $log -Append
}

Paso 'build + import'
Ejecutar 'dotnet' @('build', '-nologo', '-v', 'q', (Join-Path $godotDir 'SpikeGodot.csproj'))
Ejecutar $godot @('--headless', '--path', $godotDir, '--import')

Paso 'ED checks x3 (editor binary, --headless)'
foreach ($i in 1..3) {
    Ejecutar $godot @('--headless', '--path', $godotDir, '--', 'mode=checks', "extpo=$extpo", "out=$(Join-Path $res "$fecha-ED-checks-$i.txt")")
}

Paso 'ED capture (window)'
Ejecutar $godot @('--path', $godotDir, '--', 'mode=capture', "capture=$(Join-Path $res "$fecha-ED-captura")", "out=$(Join-Path $res "$fecha-ED-capture.txt")")

Paso 'export release Windows Desktop'
if (Test-Path $exp) { Remove-Item -Recurse -Force $exp }
New-Item -ItemType Directory -Force $exp | Out-Null
# The .NET export needs a solution next to the project (not versioned).
if (-not (Test-Path (Join-Path $godotDir 'SpikeGodot.sln'))) {
    Ejecutar 'dotnet' @('new', 'sln', '-n', 'SpikeGodot', '-o', $godotDir)
    Ejecutar 'dotnet' @('sln', (Join-Path $godotDir 'SpikeGodot.sln'), 'add', (Join-Path $godotDir 'SpikeGodot.csproj'))
}
Ejecutar $godot @('--headless', '--path', $godotDir, '--export-release', 'Windows Desktop', (Join-Path $exp 'SpikeGodot.exe'))
(Get-ChildItem $exp | ForEach-Object { $_.Name }) -join ' ' | Out-File $log -Append

if (Test-Path (Join-Path $exp 'SpikeGodot.exe')) {
    Paso 'EXP checks'
    Exportado @('--headless', '--', 'mode=checks', "extpo=$extpo", "out=$(Join-Path $res "$fecha-EXP-checks.txt")") 'EXP-checks'
    Paso 'EXP capture (window)'
    Exportado @('--', 'mode=capture', "capture=$(Join-Path $res "$fecha-EXP-captura")", "out=$(Join-Path $res "$fecha-EXP-capture.txt")") 'EXP-capture'
} else { Paso 'EXP not run: no SpikeGodot.exe after export (see log)' }
Paso 'fin'
