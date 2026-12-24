# PROTOTIPO — NO PARA PRODUCCIÓN
# Pregunta: ¿se pueden ver rectas las diagonales (zanja, orillas, franjas de arena) sin cambiar las casillas de 2 m y sin engañar sobre lo que la simulación recorre?
# Fecha: 2026-12-24
# Segunda vuelta: A+B perfeccionado y zanjas de 2, 1,5, 1 y 0,5 m. Capturas en capturas\v2 y medidas en resultados\v2
# (no toca las de la primera vuelta). Necesita ventana. Unos 6 minutos.
param(
    [string]$Godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',
    [switch]$SoloCapturas,
    [switch]$SoloMedidas
)
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$proyecto = Join-Path $raiz 'godot'
$cap = Join-Path $raiz 'capturas\v2'
$res = Join-Path $raiz 'resultados\v2'
$tallada = @('mode=4', 'blur=1.5')
$fina = @('mode=4', 'blur=1.5', 'sub=8')
$pintada = @('mode=4', 'blur=1.5', 'carve=0', 'sub=1')

function Capturar([string]$nombre, [string[]]$a) {
    & $Godot --path $proyecto -- @a "capture=$(Join-Path $cap "$nombre.png")" | Out-Null
}
function Medir([string]$nombre, [string[]]$a) {
    & $Godot --path $proyecto -- @a "out=$(Join-Path $res "$nombre.txt")" | Out-Null
}

if (-not $SoloMedidas) {
    # Parte 1: la escena de la primera vuelta, mismos encuadres, más uno pegado al borde del agua.
    Capturar 'p1-borde-0-primera-vuelta' @('mode=3', 'blur=1.5', 'blurh=0', 'cam=borde')
    foreach ($cam in 'borde', 'zanja', 'orilla', 'general') {
        Capturar "p1-$cam-1-v2-tallada-malla05" ($tallada + "cam=$cam")
        Capturar "p1-$cam-2-v2-pintada-malla2" ($pintada + "cam=$cam")
    }
    foreach ($cam in 'borde', 'zanja') {
        Capturar "p1-$cam-3-v2-tallada-malla025" ($fina + "cam=$cam")
        Capturar "p1-$cam-4-v2-ensanchada" ($tallada + 'widen=1' + "cam=$cam")
    }

    # Parte 2: zanjas estrechas (diagonal, quiebro, cruce y llegada al río), cuatro anchos, seis encuadres.
    Capturar 'p2-normal-0-antes' @('mode=0', 'scene=2', 'cam=normal')
    Capturar 'p2-c-diagonal-0-antes' @('mode=0', 'scene=2', 'cam=c-diagonal')
    foreach ($w in '2', '1.5', '1', '0.5') {
        $n = $w.Replace('.', '')
        foreach ($cam in 'normal', 'media', 'c-diagonal', 'c-quiebro', 'c-cruce', 'c-rio') {
            Capturar "p2-$cam-w$n-tallada-malla05" ($tallada + 'scene=2' + "w=$w" + "cam=$cam")
            Capturar "p2-$cam-w$n-pintada-malla2" ($pintada + 'scene=2' + "w=$w" + "cam=$cam")
        }
    }
    foreach ($w in '1', '0.5') {
        $n = $w.Replace('.', '')
        foreach ($cam in 'c-diagonal', 'c-cruce') {
            Capturar "p2-$cam-w$n-tallada-malla025" ($fina + 'scene=2' + "w=$w" + "cam=$cam")
        }
    }
    foreach ($cam in 'c-diagonal', 'c-cruce') {
        Capturar "p2-$cam-w05-pintada-malla2-distancias0125" ($pintada + 'scene=2' + 'w=0.5' + 'sdf=2048' + "cam=$cam")
    }
}

if (-not $SoloCapturas) {
    # Fidelidad: cuánto se aparta lo que se ve de las casillas (la línea de mode=4 es la v2).
    Medir 'fidelidad-escena1' @('mode=0', 'metrics=1', 'blur=1.5', 'blurh=0', 'bench=1')
    Medir 'fidelidad-escena1-ensanchada' @('mode=0', 'metrics=1', 'blur=1.5', 'blurh=0', 'widen=1', 'bench=1')
    foreach ($w in '2', '1.5', '1', '0.5') {
        Medir "fidelidad-escena2-w$($w.Replace('.', ''))" @('mode=0', 'scene=2', "w=$w", 'metrics=1', 'blur=1.5', 'blurh=0', 'bench=1')
    }
    Medir 'fidelidad-escena2-w2-ensanchada' @('mode=0', 'scene=2', 'w=2', 'widen=1', 'metrics=1', 'blur=1.5', 'blurh=0', 'bench=1')

    # Coste: 400 fotogramas sin vsync.
    foreach ($cam in 'normal', 'c-diagonal') {
        Medir "coste-$cam-antes-malla2" @('mode=0', 'sub=1', 'scene=2', "cam=$cam", 'bench=400')
        Medir "coste-$cam-primera-vuelta-malla05" @('mode=3', 'blur=1.5', 'blurh=0', 'scene=2', "cam=$cam", 'bench=400')
        foreach ($w in '2', '0.5') {
            $n = $w.Replace('.', '')
            Medir "coste-$cam-w$n-v2-tallada-malla05" ($tallada + 'scene=2' + "w=$w" + "cam=$cam" + 'bench=400')
            Medir "coste-$cam-w$n-v2-pintada-malla2" ($pintada + 'scene=2' + "w=$w" + "cam=$cam" + 'bench=400')
        }
        Medir "coste-$cam-w05-v2-tallada-malla025" ($fina + 'scene=2' + 'w=0.5' + "cam=$cam" + 'bench=400')
        Medir "coste-$cam-w05-v2-tallada-malla05-sin-sombreado-por-pixel" ($tallada + 'pn=0' + 'scene=2' + 'w=0.5' + "cam=$cam" + 'bench=400')
    }
}
