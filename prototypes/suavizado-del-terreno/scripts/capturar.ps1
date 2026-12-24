# PROTOTIPO — NO PARA PRODUCCIÓN
# Pregunta: ¿se pueden ver rectas las diagonales (zanja, orillas, franjas de arena) sin cambiar las casillas de 2 m y sin engañar sobre lo que la simulación recorre?
# Fecha: 2026-12-24
# Guarda las capturas (3 encuadres x 7 variantes, más una de malla fina) y las medidas. Necesita ventana (el render sin pantalla no da imagen).
param([string]$Godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe')
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$proyecto = Join-Path $raiz 'godot'
$variantes = @(
    @{ n = '0-antes'; a = @('mode=0') },
    @{ n = '1-A-casillas'; a = @('mode=1') },
    @{ n = '1b-A-casillas-ancho'; a = @('mode=1', 'blur=1.5') },
    @{ n = '2-B-linea'; a = @('mode=2') },
    @{ n = '3-AB-hibrida'; a = @('mode=3') },
    @{ n = '3b-AB-hibrida-ancho'; a = @('mode=3', 'blur=1.5') },
    @{ n = '3c-AB-hibrida-color-ancho'; a = @('mode=3', 'blur=1.5', 'blurh=0') }
)
foreach ($cam in 'general', 'zanja', 'orilla') {
    foreach ($v in $variantes) {
        $png = Join-Path $raiz "capturas\$cam-$($v.n).png"
        & $Godot --path $proyecto -- @($v.a) "cam=$cam" "capture=$png" | Out-Null
    }
}
& $Godot --path $proyecto -- mode=2 sub=8 cam=zanja "capture=$(Join-Path $raiz 'capturas\zanja-2-B-linea-malla025m.png')" | Out-Null

# Fidelidad (sin ventana no hace falta, pero se lanza igual): distancia entre lo que se ve y las casillas.
& $Godot --path $proyecto -- mode=0 metrics=1 bench=1 "out=$(Join-Path $raiz 'resultados\fidelidad.txt')" | Out-Null
& $Godot --path $proyecto -- mode=0 metrics=1 blur=1.5 bench=1 "out=$(Join-Path $raiz 'resultados\fidelidad-ancho.txt')" | Out-Null

# Coste: 400 fotogramas sin vsync por variante y encuadre; "antes" también con la malla de 2 m (sub=1), que es la del juego.
foreach ($cam in 'general', 'zanja') {
    & $Godot --path $proyecto -- mode=0 sub=1 "cam=$cam" bench=400 "out=$(Join-Path $raiz "resultados\coste-$cam-0-antes-malla2m.txt")" | Out-Null
    foreach ($v in $variantes) {
        & $Godot --path $proyecto -- @($v.a) sub=4 "cam=$cam" bench=400 "out=$(Join-Path $raiz "resultados\coste-$cam-$($v.n).txt")" | Out-Null
    }
    & $Godot --path $proyecto -- mode=2 sub=8 "cam=$cam" bench=400 "out=$(Join-Path $raiz "resultados\coste-$cam-2-B-linea-malla025m.txt")" | Out-Null
}
