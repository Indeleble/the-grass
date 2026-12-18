# Rendimiento del valle en pantalla (historia 019c)

Fecha: 2026-12-18 · Rama `sesion/r279-render-019c` · Commit medido: `862bec49` + cambios sin confirmar de la sonda (reloj en vez de `delta`) · Historia: `production/stories/render-del-terreno-y-camara/historia-019c-presupuesto-de-fotograma-del-valle.md`

## Equipo y compilación
- Portátil: Intel Core i7-13700HX (24 hilos), 32 GB, NVIDIA GeForce RTX 4070 Laptop (Vulkan 1.4, Forward+; hay además una Intel UHD, no usada), Windows 11 Home.
- Godot 4.7.2 stable mono, binario del editor (`Godot_v4.7.2-stable_mono_win64_console.exe`, sin plantilla de exportación), lanzado con `--path src/Game --resolution 1920x1080 --windowed -- --valley-probe`.
- Ensamblados C# optimizados: `dotnet build src/Game/TheGrass.Game.csproj -c Debug -p:Optimize=true --no-incremental`. El binario del editor carga la carpeta `Debug`; este es el equivalente a Release que se puede medir sin exportar. **No es una exportación Release real**: una exportación podría ir algo más rápido.
- Semilla `development`, valle generado, partida creada y en pausa antes de medir (sin generación en segundo plano durante la medida), 1920×1080 en ventana, sin sincronía vertical (`Disabled`, `Engine.MaxFps = 0`), sin agua dibujada (026 no existe), máquina en reposo, un solo proceso Godot y ningún `dotnet` abierto.

## Método
La sonda (`ValleyFrameProbe`, solo con `--valley-probe`) espera al terreno construido y a 60 fotogramas seguidos sin subidas (calentamiento: 60 fotogramas en las tres pasadas). Después mide **600 fotogramas** con el reloj (`Stopwatch`) entre dos fotogramas consecutivos. No usa el `delta` del motor: viene suavizado a múltiplos de la tasa de refresco (una primera versión que lo usaba dio valores cuantizados de 1,667/2,083/3,333 ms y se descartó). El recorrido: 300 fotogramas con un paso de rueda de alejar cada 10 (distancia máxima) y 300 de acercar (ras de suelo), inyectados con `Input.ParseInputEvent` por el mismo camino que la rueda del jugador. La altura de la cámara a lo largo del recorrido, igual en las tres pasadas: 114 → 332 → 996 → 3023 → 4512 (tope) → 4512 → 4512 → 1484 → 492 → 167 → 60 → 25 m. Es decir, llega al máximo y vuelve al suelo.

## CA-H019c-3 y 4: fotograma entero (tres pasadas)
| Pasada | p50 (ms) | p99 (ms) | p99 alejando / acercando (ms) | Mediana de fps | Memoria asignada |
|---|---|---|---|---|---|
| 1 | 1,702 | 3,023 | 4,027 / 2,256 | 587,5 | 239,5 B/fotograma |
| 2 | 1,668 | 3,253 | 3,862 / 2,137 | 599,7 | 183,2 B/fotograma |
| 3 | 1,683 | 3,025 | 3,961 / 2,120 | 594,2 | 183,2 B/fotograma |
| **Mediana de las tres** | 1,683 | **3,025** | | **594,2** | |

- CA-H019c-3 (mediana ≥ 60 Hz): **cumple** (594 Hz; el tope de 60 queda a 10× de distancia).
- CA-H019c-4 (mediana de los p99 ≤ 25 ms): **cumple** (3,0 ms).
- Aviso de alcance: el equipo es una GPU de gama alta y el valle actual no dibuja agua, edificios ni vegetación. Estas cifras dicen que el terreno solo cabe de sobra; no dicen nada de la GPU mínima (fuera de alcance, ADR-0019).
- Memoria: el hilo principal asigna 183–240 B por fotograma en la ruta con la cámara en movimiento (sin subidas). No viene de `Terrain3DView` (r263). Se anota para su revisión; no se persigue aquí.
- Doble cálculo de `Projection` por fotograma (nota de la 019b-3): la sonda no puede aislarlo sin tocar `CameraNode` (fuera de los 5 archivos). Solo hay una cota superior: todo el fotograma, con ese doble cálculo incluido, cuesta 1,7 ms de mediana. No se optimiza.
- Dependencia de la generación del mundo: **ninguna cifra depende de ella**. La partida está creada antes del calentamiento y el hilo de generación ha terminado.

## CA-H019c-5: `TerrainUploader.UploadFrame` con una obra grande
Escenario: la sonda ensucia los 4096 trozos (64 × 64) de la región 0 de golpe, con una bomba (`TerrainUploadPump`) propia sobre la misma réplica, el mismo foco y el `Terrain3DView` real, y mide cada `UploadFrame` hasta vaciarlos (128 fotogramas de 32 trozos, tope `uploads_per_frame_max`).

| Pasada | Primer fotograma (ms) | p50 (ms) | p99 (ms) | máx (ms) |
|---|---|---|---|---|
| 1 | 99,945 | 7,430 | 99,945 | 100,843 |
| 2 | 106,282 | 8,007 | 98,680 | 106,282 |
| 3 | 101,054 | 8,724 | 99,221 | 101,054 |

**No cumple los 2 ms** (p50 ≈ 8 ms; el primer fotograma ≈ 100 ms). Es el punto B de la revisión r207: la ordenación de los trozos sucios por fotograma pesa sobre todo en el primero (4096 sucios), y el resto son 32 subidas más un `CommitUploads` por fotograma. La sonda no separa ordenación y subida porque ambas están dentro de `UploadFrame`; la historia de arreglo debe empezar por medir esa separación. **Se propone abrir una historia de arreglo** (no se arregla aquí); la crea la sesión principal.

## Cambio de esquema (CA-H019c-1)
`frame_rate_median_min_hz` = 60 y `frame_time_p99_max_ms` = 25 son obligatorios en `terrain_view.schema.json`, sin subir `schema_version` (sigue en 1) ni migración, como 022 y 032–035: es presentación y fuera del hash de contenido. `[PREGUNTA: aplicada la recomendada: sin migración, como las anteriores]`. Los valores 60 y 25 son los decididos por el usuario en el prompt.

## Qué debe revisar el usuario (CA-H019c-6)
1. Si le sirve la cota de 25 ms de p99 y los 60 Hz ante cifras tan lejanas (3 ms, 594 Hz): quizá convenga apretarlos cuando haya agua, edificios y vegetación, o medir en una GPU mínima.
2. Que acepta el equivalente a Release (ensamblados optimizados en el binario del editor) en vez de una exportación.
3. La historia de arreglo para `UploadFrame` (8 ms / 100 ms frente a 2 ms).
4. Las capturas de la escena no se han tomado: la sonda mide tiempos y no cambia nada visible. Si quiere captura del recorrido, hay que pedirla aparte.
