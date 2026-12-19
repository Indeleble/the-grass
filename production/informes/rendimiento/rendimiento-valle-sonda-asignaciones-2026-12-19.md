# Rendimiento: bytes por fotograma en tres fases de la sonda (historia 035), 2026-12-19

Medida **con carga** (otras sesiones compilaban; Godot en una ventana de 1920×1080, sin vsync). La principal debe repetirla en reposo. Compilación `dotnet build src/Game/TheGrass.Game.csproj -c Debug -p:Optimize=true`, `Godot_v4.7.2-stable_mono_win64_console.exe --path src/Game --rendering-method forward_plus --rendering-driver vulkan --resolution 1920x1080 --windowed -- --valley-probe`. Equipo: i7-13700HX, RTX 4070 Laptop, Windows 11.

## Método
`GC.GetAllocatedBytesForCurrentThread()` entre dos llamadas consecutivas de `ValleyFrameProbe.Frame` (fotograma entero, hilo principal), 600 fotogramas por fase: (a) reposo, (b) cámara en movimiento con `KeyW` y `KeyS` mantenidas directamente en el controlador (`CameraNode.ProbeKey`, sin `ParseInputEvent`), (c) la ruta de siempre con eventos de rueda.

## Antes (sonda de la 019c, una cifra)
`139,2 B por fotograma` de media en la ruta con eventos (la 019c midió 183–240 B; la 031, 292 B).

## Después: tres pasadas
| Pasada | Fase | Mediana (B) | Máximo (B) | Media (B) |
|---|---|---|---|---|
| 1 | (a) reposo | 48 | 528 | 77,0 |
| 1 | (b) cámara sin eventos | 48 | 19 992 | 81,9 |
| 1 | (c) ruta con rueda | 48 | 323 416 | 769,8 |
| 2 | (a) | 48 | 936 | 125,3 |
| 2 | (b) | 48 | 320 992 | 682,4 |
| 2 | (c) | 48 | 17 392 | 143,5 |
| 3 | (a) | 48 | 144 | 48,2 |
| 3 | (b) | 48 | 19 992 | 81,2 |
| 3 | (c) | 48 | 323 416 | 686,4 |

## Atribución (CA-H035-2)
- **Mediana idéntica en las tres fases: 48 B por fotograma.** La reserva sostenida no es de la sonda (c − b = 0), ni de la cámara (b − a = 0): es el **fondo del motor** (a), 48 B por fotograma incluso en reposo. La sonda en reposo no reserva (solo lee el contador).
- **Lo que subía la media son picos aislados**, no una reserva por fotograma: un fotograma suelto de 17–19 KB (probable primera tecla o primera rueda: inicialización perezosa) y otro de 320–323 KB (aparece en (b) o (c), no siempre en la misma fase ni en todas las pasadas). Con 600 fotogramas, un solo pico de 320 KB pone la media en ~700 B. Por eso la media de la 019c (139–292 B) oscilaba sin causa clara.
- La cámara y los eventos de rueda **no muestran reserva por fotograma** medida; los 183–240 B de la 019c no eran 1,8 KB por evento de rueda.
- **Abre historia aparte** (CA-H035-2: (a) pasa de 0 B): localizar con un perfil por llamada el origen de los 48 B de reposo y de los dos picos. No se supone el origen; queda para la principal repartirla.

## CA-H035-3
Los objetos de rueda ya se creaban una vez (campos `_zoomOut` y `_zoomIn` desde la 019c): no hay cambio que hacer en la sonda y la cifra «antes y después» coincide. Lo que cuesta entregar el evento, con la mediana (c) = 48 B, es el coste del motor al entregarlo: no hay ~1,8 KB por evento medibles.

## Efecto colateral anotado
`UploadFrame` en esta ejecución (con carga y con las otras sesiones compilando): primer fotograma 8,5–9,1 ms, p50 2,4–3,9 ms, p99 6,5–7,8 ms. No es la medida de la 037-1; no se usa.
