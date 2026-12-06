# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
# Una sola tanda: cada bloque en su propio proceso de Godot (con ventana; el renderizador headless no dibuja).
# Uso: powershell -NoProfile -File scripts\medir-render.ps1 [-Humo] [-Solo t1,t4]
param([switch]$Humo, [string]$Solo = '')
$ErrorActionPreference = 'Continue'
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$spike = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $spike 'godot'
$res = Join-Path $spike $(if ($Humo) { 'resultados\humo' } else { 'resultados' })
$cap = Join-Path $spike $(if ($Humo) { 'resultados\humo\capturas' } else { 'capturas' })
New-Item -ItemType Directory -Force $res, $cap | Out-Null
$fecha = Get-Date -Format 'yyyy-MM-dd'
$extra = if ($Humo) { @('frames=8', 'passes=1', 'warm=4', 'counts=100000', 'blocks=64') } else { @() }

# Orden: primero T1 y T4 (los de más riesgo), después el resto. Nombre, modo y argumentos.
$tanda = @(
    @('t1', 't1', @()),
    @('t4', 't4', @()),
    @('t2', 't2', @()),
    @('t3-4km', 't3', @('size-km=4')),
    @('t3-8km', 't3', @('size-km=8')),
    @('t5', 't5', @()),
    @('t6-4km', 't6', @('size-km=4')),
    @('t6-8km', 't6', @('size-km=8')),
    @('t9', 't9', @()),
    @('i1', 'i1', @()),
    @('i2', 'i2', @()),
    @('i3', 'i3', @()),
    @('i4', 'i4', @()),
    @('i5', 'i5', @()),
    @('i6', 'i6', @()),
    @('i7', 'i7', @()),
    @('i8', 'i8', @()),
    @('i9', 'i9', @()),
    @('l1', 'l1', @()),
    @('l3', 'l3', @()),
    @('l5', 'l5', @()),
    @('l6', 'l6', @()),
    @('l7', 'l7', @()),
    @('t8-l8-a', 'full', @()),
    @('t8-l8-b', 'full', @('views=media,lejos')),
    @('l9', 'l9', @())
)
# Relojes y uso de la GPU cada 500 ms durante toda la tanda (prueba de que la GPU no baja de reloj); se para al final.
$smi = Start-Process -PassThru -WindowStyle Hidden -FilePath 'nvidia-smi' -ArgumentList '--query-gpu=timestamp,clocks.gr,clocks.max.gr,clocks.mem,power.draw,pstate,utilization.gpu,temperature.gpu','--format=csv','-lms','500','-f',('"' + (Join-Path $res "$fecha-nvidia-smi.csv") + '"')  # quoted: the worktree path has a space and Start-Process does not quote it (the 2026-12-06 run lost the CSV)
$lista = @($Solo -split '[, ]+' | Where-Object { $_ })
& $godot --headless --path $proj --import 2>&1 | Out-Null
foreach ($b in $tanda) {
    $nombre, $modo, $args2 = $b
    if ($lista.Count -gt 0 -and $lista -notcontains $nombre) { continue }
    $out = Join-Path $res "$fecha-$nombre.txt"
    $t0 = Get-Date
    & $godot --path $proj --rendering-driver vulkan -- "mode=$modo" "out=$out" "capdir=$cap" @args2 @extra 2>&1 | Out-File -Encoding utf8 (Join-Path $res "$fecha-$nombre.log")
    $s = [int]((Get-Date) - $t0).TotalSeconds
    $err = (Select-String -Path $out -Pattern '^ERROR' -SimpleMatch:$false -ErrorAction SilentlyContinue | Measure-Object).Count
    Write-Host "$nombre ($modo): $s s, errores=$err"
}
Stop-Process -Id $smi.Id -ErrorAction SilentlyContinue
