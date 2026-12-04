# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: S-7f estabilidad del núcleo del agua: tandas 1–4 de la gemela (depósito, remedios, reapertura, combinación y regresión) / Fecha: 2026-12-04
# One launch runs the closed list and writes resultados/2026-12-04-cpu-<name><tag>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-estabilidad-agua\prototypes\spike-estabilidad-agua\scripts\medir-cpu.ps1" [-Only a,b] [-Tag x]
param([string]$Only = '', [string]$Tag = '')
$root = Split-Path -Parent $PSScriptRoot
$sim = Join-Path $root 'sim'
$res = Join-Path $root 'resultados'
New-Item -ItemType Directory -Force $res | Out-Null
dotnet build (Join-Path $sim 'Canales.csproj') -c Release -nologo -v q | Out-Null
$dll = Join-Path $sim 'bin\Release\net8.0\Canales.dll'
$combo = 'pa=0.8,theta=0.9'   # part A choice (Rα × 0.8 + Rθ 0.9)
$comboB = 'pa=0.8,theta=0.9,cl=1' # + CL (measured in t2/t3 and in the first t4; discarded: it spills water onto the field)
$runs = [ordered]@{}
# 1. isolation (A0) and replica
$runs['t1-iso'] = @(, @('estab', '--which', 'iso'))
$runs['t1-replica'] = @(
    @('estab', '--which', 'replica', '--alpha', '0.85'), @('estab', '--which', 'replica', '--alpha', '0.75'), @('estab', '--which', 'replica', '--alpha', '0.3'),
    @('estab', '--which', 'replica', '--alpha', '0.3', '--int'), @('estab', '--which', 'replica', '--nx', '20', '--ny', '1', '--alpha', '0.85'),
    @('estab', '--which', 'replica', '--nx', '20', '--ny', '1', '--alpha', '0.85', '--int'), @('estab', '--which', 'replica', '--alpha', '0.6', '--int', '--theta', '0.9'),
    @('estab', '--which', 'replica', '--alpha', '0.85', '--theta', '0.9'))
# 2. pond remedies (list) + the combinations
$t2 = @()
foreach ($r in @('theta=0.9', 'theta=0.8', 'theta=0.7', 'fi=1', 'pa=0.7071', 'pa=0.7071,theta=0.9', 'pa=0.88,theta=0.9', $combo, $comboB)) { $t2 += , @('estab', '--which', 'set', '--rem', $r) }
foreach ($n in @('D1D', 'DR', 'DA-n')) { $t2 += , @('estab', '--which', 'one', '--name', $n, '--rem', $combo); $t2 += , @('estab', '--which', 'one', '--name', $n, '--rem', $comboB) }
$runs['t2-remedios'] = $t2
# 3. reopening options on S1 and S2
$t3 = @()
foreach ($r in @('none', 'pv=1', 'pe=1', 'cl=1', 'cf=1', $combo, $comboB)) { foreach ($w in @('s1', 's2')) { $t3 += , @('gate', '--which', $w, '--rem', $r) } }
$runs['t3-reapertura'] = $t3
# 4. combination: S-7c, determinism, regression of S-7b/S-7
$t4 = @()
foreach ($r in @('none', $combo)) {
    foreach ($w in @('rectas', 'arcos')) { $t4 += , @('libre', '--which', $w, '--rem', $r) }
    foreach ($cmd in @('linea', 'conducto', 'compuerta')) { $t4 += , @($cmd, '--rem', $r) }
    $t4 += , @('estab', '--which', 'det', '--rem', $r)
}
$runs['t4-combinacion'] = $t4
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $out = Join-Path $res "2026-12-04-cpu-$name$Tag.txt"
    if (Test-Path $out) { Remove-Item $out }
    Write-Host "== $name"
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (before)"
    foreach ($a in $runs[$name]) {
        $tmp = Join-Path $res '_tmp.txt'
        & dotnet $dll @a --out $tmp | Out-Null
        Add-Content -Path $out -Value (Get-Content $tmp)
        Remove-Item $tmp
    }
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (after)"
}
