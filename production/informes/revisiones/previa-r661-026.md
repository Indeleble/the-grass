# Revisión previa: sesion/r661-026 (historia 026, superficie del agua)

> **Fecha**: 2026-12-22 · **Revisor**: sesión r665-previa-026 (Opus, solo lectura) · **Diff**: `main...sesion/r661-026` (7c329e05, 452f95e3, eb44dc31)

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r661-026`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r661-026`: TD-473 (CARPETA, `src/Game/`): su disparador (velocidad guardada en `Game`) no se cumple con esta rama.
- Batería rápida: la de la sesión (ficha, «Verde final»). No se repite: es presentación pura y no cambia `Simulation` ni `data/`.

## Lo comprobado sin defecto
- **Criterios**: ninguno marcado; todos son de captura o medida (CA-H026-1 a -9), y quedan pendientes en la ficha (regla 3 de «Revisión independiente antes de integrar»). CA-H026-7 y -9 están en el código: `Attach` deja el nodo oculto, `Show(null)` lo vacía y lo oculta, y `Show` vuelve a pedir la textura en cada fotograma, también en pausa, y vuelve a enlazarla si cambia el `Rid`.
- **Vida de recursos**: Godot avisa a los hijos de que salen del árbol antes que a su padre, y en orden inverso, así que la escena del valle (último hijo de `/root`) suelta su `TextureRdRid` en `WaterSurfaceView._ExitTree` antes de que `SessionHost._ExitTree` libere el solver. Una vez liberado, `GpuWaterSolver.Surface` devuelve null (`GpuWaterSolver.cs:266`), así que no se vuelve a enlazar una textura ya liberada.
- **Sin reservas por fotograma**: `WaterSurfaceTexture` es un `readonly record struct` (`GpuWaterSurface.cs:12`); `GpuWaterPort.Surface` solo toma un cerrojo; el cierre `_attachWater` se crea una vez y se suelta; `Show` compara un `Rid` y sale.
- **Geometría**: los vértices caen en los centros de las celdas pares, desde la −2 (`origin = (0.5 − 2)·lado`; 127 subdivisiones son 128 tramos de 2 celdas); los bloques comparten el borde; `BlocksToCover` cubre `W + 2` celdas; `texelFetch` acota con `clamp`; el fragmento descarta lo que queda fuera del mapa. Los bloques no tienen transformación propia, igual que `Terrain`.
- **Descartes del especialista**: el 1 está bien descartado. Un píxel solo lee las celdas de la `c` a la `c + 2` del cuadrado de vértices en el que cae, y todas están a ±2 de cada esquina: ningún triángulo que enseña agua tiene una esquina con `near_water = 0` ni apoyada en el suelo seco. El 6 está bien descartado (`exclusiveMinimum` del esquema). Los 2 y 3 están arreglados en 452f95e3. Los 7 y 8 dependen de capturas.
- **Coste**: hasta 25 `texelFetch` por cada vértice seco, para unos 1 M de vértices si se ve todo el mapa, más una pasada única de `HeightAt` (~1 M de muestras) al montar el valle. Es un riesgo real en una GTX 1660, pero aplazarlo a CA-H026-6 está justificado: es una medida que exige ventana (regla 3), y el corte previo propuesto es local al sombreador. No es un hallazgo; la medida bloquea el cierre.
- **5.º archivo (`SessionHost.cs`)**: una propiedad de solo lectura de una línea; el puerto del agua era privado. Con 5 archivos de producción, la historia sigue dentro del tope de la ficha.
- **Game solo lee la simulación**: `WaterSurfaceView` lee la textura, `BaseGameContent.WaterView` y el `TerrainHeightSampler`. No envía comandos, no contiene reglas del agua y no tiene números de diseño (las constantes técnicas llevan comentario). CA-H026-10 queda sin cerrar, como ya anota la ficha: necesita una historia que publique la cota del agua por celda en `WaterCeilingMirror`, y la tiene que escribir la principal.
- **Commits**: feat → fix → docs, con el arreglo separado. Historia Visual: la excepción TDD se aplica.

## Hallazgos
1. **Menor**, `src/Game/Water/water_surface.gdshader:25` y `src/Game/Water/WaterSurfaceView.cs:20`. `SHORE_REACH_CELLS = 2` solo es correcto si es igual a `VertexStrideCells`: el argumento del descarte 1 depende de esa igualdad. El sombreador lo dice, pero la constante de C# no menciona el sombreador. **Escenario**: alguien sube el paso a 4 celdas para ahorrar vértices; el alcance se queda en 2, y las esquinas de un cuadrado de 4 celdas que enseña agua no la encuentran: esos triángulos se descartan (huecos en la orilla) o se apoyan en la cota del suelo y la lámina trepa por la ladera (CA-H026-3). **Arreglo**: pasar el paso como `uniform int vertex_stride_cells` desde `MaterialOf` y usarlo como alcance del bucle. Como mínimo, añadir un comentario en `VertexStrideCells` que obligue a cambiar las dos a la vez.

## Para la principal
- Escribir la historia que publique el agua por celda en `WaterCeilingMirror` (destino de CA-H026-10).
- Al cerrar quedan pendientes, sin ser hallazgos: las capturas CA-H026-1 a -5, -7, -8 y -9 y la medida CA-H026-6, que decide los puntos 4 y 5 del especialista.

## Repaso (2026-12-23, r676-repaso-026)
Hallazgo 1 cerrado por `a2bfa600`: `shore_reach_cells` pasa a `uniform int` y `MaterialOf` lo fija con `VertexStrideCells`, así que el alcance sigue al paso. Solo cambia eso (3 archivos, ficha incluida); sin hallazgos nuevos.

Veredicto: APROBADA
Hallazgos abiertos: 0
