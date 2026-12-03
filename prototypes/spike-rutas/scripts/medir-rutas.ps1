# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6 rutas a escala / Fecha: 2026-12-03
# Reproduces every measurement of the ficha (docs/30-investigacion/spike-rutas.md). Run from prototypes/spike-rutas/sim.
$ErrorActionPreference = 'Stop'
dotnet build -c Release
$exe = 'bin/Release/net8.0/Banco.dll'
$b = 'tec_cauce_modo=1'   # SP-1b channel (b), medium wavelength
function Run($name, $argv) { dotnet $exe @argv --set $b --out "../resultados/$name.txt" }

# M3 connectivity (sectors of 16 and 32)
Run 'm3-conect-4km' @('rutas-conect')
Run 'm3-conect-8km' @('rutas-conect', '--size', '8000')
# M1 cost per route (A, A-w, B, C, C-w) and unreachable destinations in the storm
Run 'm1-micro-4km' @('rutas-micro')
Run 'm1-micro-4km-dilate2' @('rutas-micro', '--dilate', '2')
Run 'm1-micro-8km' @('rutas-micro', '--size', '8000')
Run 'm1-inalcanzables-4km' @('rutas-micro', '--solo-inalcanzables')
Run 'm1-inalcanzables-8km' @('rutas-micro', '--size', '8000', '--solo-inalcanzables')
# M2 flow fields
Run 'm2-campo-4km' @('rutas-campo')
Run 'm2-campo-8km' @('rutas-campo', '--size', '8000')
# M4 one day with the route queue, 1 thread
Run 'm4-jornada-4km' @('rutas-jornada', '--configs', 'C,Cw,C+D,Cw+D', '--caps', '5,25,50,100,200,0', '--passes', '3')
Run 'm4-jornada-4km-A' @('rutas-jornada', '--configs', 'A,A+D', '--caps', '25,200,0', '--passes', '1')
Run 'm4-jornada-8km' @('rutas-jornada', '--size', '8000', '--configs', 'C+D,Cw+D', '--caps', '25,100,200,0', '--passes', '1')
# M5 threads and determinism (two executions per row)
Run 'm5-hilos-4km' @('rutas-hilos', '--configs', 'Cw+D,C+D,A', '--caps', '100,200,0', '--threads', '1,8,24')
