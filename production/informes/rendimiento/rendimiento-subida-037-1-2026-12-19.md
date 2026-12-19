# Rendimiento: subida con 4096 trozos sucios tras el planificador por anillos (historia 037-1), 2026-12-19

**Medida con carga** (otras sesiones compilaban y corrían tests; no «máquina libre»): **pendiente de remedir en reposo** por la principal. Rama `sesion/r310-render-035-037-1`.

## Equipo y compilación
- i7-13700HX, 32 GB, RTX 4070 Laptop (Vulkan 1.4, Forward+), Windows 11 Home.
- `Godot_v4.7.2-stable_mono_win64_console.exe --path src/Game --rendering-method forward_plus --rendering-driver vulkan --resolution 1920x1080 --windowed -- --valley-probe --valley-probe-relief-only`.
- Ensamblados: `dotnet build src/Game/TheGrass.Game.csproj -c Debug -p:Optimize=true` (el método del informe en reposo de la 031; no es Release ni una exportación).
- Semilla `development`, sin vsync, región 0 con sus 4096 trozos sucios a la vez, bomba de la sonda **sin `TerrainColourFeed`** (solo relieve).

## Tres pasadas: `UploadFrame` (128 fotogramas)
| Pasada | Primer fotograma (ms) | p50 (ms) | p99 (ms) | máx (ms) |
|---|---|---|---|---|
| 1 | 4,347 | 0,338 | 0,509 | 4,347 |
| 2 | 4,470 | 0,533 | 1,195 | 4,470 |
| 3 | 5,909 | 0,389 | 0,693 | 5,909 |
| Mediana | 4,470 | 0,389 | 0,693 | 4,470 |

Antes (031 en reposo, con color): primer fotograma 4,2–5,8 ms, p50 1,14–1,30 ms, p99 3,67–4,60 ms. La 037-1 de la sonda mide solo relieve, así que la comparación no es exacta: ahora se quita el color de la medida.

## Cota de rangos (test, no la sonda)
`RankEvaluations` del primer `NextBatch` con la región de 4096 sucios y los topes reales: **43** (pivote dentro), **40** (borde), **36** (esquina), **68** (fuera, a la izquierda), **41** (fuera, lejos), frente a 4096 antes y a la cota de 256. El primer `NextBatch` cuesta ~7–15 µs una vez caliente (medido en un test con `Stopwatch`; la primera llamada en frío, 5 ms, es la compilación JIT del propio método, no el recorrido).

## Veredicto sobre CA-H037-1-6
- **p99 ≤ 2 ms: cumple** en las tres pasadas (0,51 / 1,20 / 0,69 ms). Con 128 muestras el p99 por rango más cercano es la 127.ª, es decir, la segunda más lenta, así que el primer fotograma (el máximo) queda fuera del p99 pero está en la serie.
- **El primer fotograma sigue en 4,3–5,9 ms** (> 2 ms), una vez por obra. No es el planificador: con 36–68 rangos el planificador cuesta decenas de microsegundos. Lo probable es el coste de primera vez de la ruta (compilación JIT de la subida y alta de la región en Terrain3D en la primera escritura), no localizado con un perfil por llamada; no se ha supuesto más.
- El límite de 2 ms **no se ha tocado**. Si la principal, en reposo, ve el p99 por encima de 2 ms, las opciones son (a) bajar `uploads_per_frame_max`, (b) regiones de 512 (cambia ADR-0017 D2), (c) mover los mipmaps fuera del hilo principal (037-2), y (d) calentar la ruta (JIT) antes de la primera obra, que no cambia ningún límite.
- Sin captura: no cambia lo visible (orden y contenido de lo subido idénticos, comprobado contra la referencia de fuerza bruta en 200 escenarios).
