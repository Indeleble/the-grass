# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: S-7g validar el remedio de S-7f: tandas 1 (valle de S-4) y 2 (canales: conducto, compuerta, th_h) de la gemela / Fecha: 2026-12-04
# One launch runs the closed list and writes resultados/2026-12-04-cpu-<name><tag>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-remedio-agua\prototypes\spike-remedio-agua\scripts\medir-cpu.ps1" [-Only a,b] [-Tag x]
param([string]$Only = '', [string]$Tag = '')
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$res = Join-Path $root 'resultados'
New-Item -ItemType Directory -Force $res | Out-Null
dotnet build (Join-Path $root 'valle\Banco.csproj') -c Release -nologo -v q | Out-Null
dotnet build (Join-Path $root 'sim\Canales.csproj') -c Release -nologo -v q | Out-Null
$valle = Join-Path $root 'valle\bin\Release\net8.0\Banco.dll'
$canales = Join-Path $root 'sim\bin\Release\net8.0\Canales.dll'
$vcommon = @('--config', 'valle/agua.params.json', '--valle', 'valle/valle/valle.params.json')
$rem = 'pa=0.8,theta=0.9'
$remh = 'pa=0.8,theta=0.9,th_h=0.1'
$runs = [ordered]@{}
# 1. valley of S-4 (dll, args)
$runs['t1-valle'] = @(
    @($valle, 'fid', '--methods', 'a0,rem,remh'),
    @($valle, 'fid', '--ref', 'a0', '--methods', 'rem,remh'),
    @($valle, 'tormenta-fid', '--ref', 'int', '--methods', 'a0,rem,remh'),
    @($valle, 'tormenta-fid', '--ref', 'a0', '--methods', 'rem,remh'),
    @($valle, 'det', '--methods', 'a0,rem,remh'))
# 2. channels: conduit, gate, th_h ponds and determinism
$t2 = @()
foreach ($r in @('none', $rem, $remh)) {
    $t2 += , @($canales, 'conducto', '--rem', $r)
    foreach ($w in @('s1', 's2')) { $t2 += , @($canales, 'gate', '--which', $w, '--rem', $r) }
}
$t2 += , @($canales, 'estab', '--which', 'set', '--rem', $remh)
foreach ($r in @($rem, $remh)) { $t2 += , @($canales, 'estab', '--which', 'one', '--name', 'DA-0.1m', '--rem', $r) }
$t2 += , @($canales, 'estab', '--which', 'det', '--rem', $remh)
$runs['t2-canales'] = $t2
# 3. isolation, added after t1 (the storm failed against int): storm against the float 0.5 m reference, and each half of the remedy
$runs['t3-diag'] = @(
    @($valle, 'tormenta-fid', '--methods', 'int,a0,rem,rema,remt'),
    @($valle, 'fid', '--methods', 'rema,remt'))
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $out = Join-Path $res "2026-12-04-cpu-$name$Tag.txt"
    if (Test-Path $out) { Remove-Item $out }
    Write-Host "== $name"
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (before)"
    foreach ($a in $runs[$name]) {
        $tmp = Join-Path $res '_tmp.txt'
        $extra = if ($a[0] -eq $valle) { $vcommon } else { @() }
        & dotnet @a @extra --out $tmp | Out-Null
        Add-Content -Path $out -Value (Get-Content $tmp)
        Remove-Item $tmp
    }
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (after)"
}
