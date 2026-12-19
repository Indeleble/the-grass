# Revisión independiente: render del terreno y cámara, historias `Hecha`

Sesión de solo lectura `r363-revision-render-hecho`, 2026-12-19, con la mirada de un especialista en Godot 4.7 y sombreadores (regla 2 de «Revisión independiente y agentes especialistas»). Se revisa lo anterior a la norma (decisión del usuario del 2026-12-19). No se repiten las historias del grupo de r341 (028b-2, 031, 035, 037-1, 037-2 y 037-3) ni los hallazgos abiertos de r295 (3-5 y 12, campo de caminos; 11, reloj e idioma; 13 y 14, en la 036). No he compilado ni pasado tests: había otra sesión compilando.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Presentation`: sin hallazgos. `-Ruta src/Game`: sin hallazgos.
- Última batería: `production/informes/baterias/2026-12-19-bateria-b.md` (cc04f63f, PASS, 1878 + 9474). El código revisado no ha cambiado desde entonces.

## Lo leído
- **Sombreador**: `terrain_surface.gdshader` entero.
- **Game**: `Terrain3DView.cs`, `TerrainUploader.cs`, `ValleyView.cs`, `CameraNode.cs`, `CameraController.cs`, `CameraActions.cs`, `PivotMarker.cs`, `GodotInputAdapter.cs` y la cabecera de `ValleyFrameProbe.cs`.
- **Presentation/Camera**: `CameraRig`, `CameraConstraints`, `CameraGestures`, `CameraProjection`, `CameraFormulas`, `CameraFlight`, `TerrainPicker` y `LineOfSight`.
- **Presentation/View**: `TerrainHeightSampler`, `WaterCeilingMirror`, `ValleyTerrainFeed`, `TerrainRenderGrid`, `MirrorLayer` y `ViewMirror`.
- **Datos**: `data/game/camera` y `data/game/terrain_view`.
- **Tests**: los nombres de `Camera/`, `Valley/`, `Terrain/` y `View/`.
- **Especificación**: `camara-y-controles`, solo los casos límite (líneas 400-420) y la regla 2.
- **Fichas**: 021 y 026.
- No he releído el campo de caminos (022, 023a): lo cubre r295.

## Hallazgos

### 1. Medio. La cota del agua de la cámara no la alimenta nadie, y ninguna historia lo tiene asignado (021, 019b-3)
- **Dónde**: `CameraNode.cs:44-46` crea `new WaterCeilingMirror(layout)` y no lo guarda. En `src/` nadie llama a `WaterCeilingMirror.Apply`: `ValleyTerrainFeed.cs:93` solo aplica la publicación a la réplica del relieve y del sustrato.
- **Qué pasa**: la 021 (`Hecha`) publica la columna `ChunkWaterCeilingRow` y el puerto, pero en la partida la cámara no la recibe nunca. Por eso las reglas 1 y 5 («nunca bajo el agua», el pivote sobre la lámina) no actúan en el juego. El comentario dice «hasta la 026», pero la ficha de la 026 no habla de la cámara ni de la cota (lo he comprobado con Grep: «cámara|cota|techo»). Ninguna historia lo cierra.
- **Escenario**: cuando la 026 dibuje la lámina, el jugador acerca la cámara a un embalse con la rueda. `LowestPivotM` y `IsClear` solo ven el lecho, así que la cámara baja hasta 1,5 m sobre el fondo y queda bajo la lámina dibujada.
- **Arreglo**: añadir un criterio a la 026, o crear una 038 de ≤ 3 archivos, para que el valle aplique cada publicación también al `WaterCeilingMirror` de la cámara. Archivos: `ValleyView`/`CameraNode` (guardar y pasar el espejo) y `ValleyTerrainFeed` (aplicarle la publicación), con un test del feed: después de una publicación con cota, `SurfaceHeightAt` la da. Debe ir antes o junto a la 026.

### 2. Medio (latente hasta el hallazgo 1). Se selecciona el suelo contra el techo conservador del agua y no contra su superficie (011, 021)
- **Dónde**: `CameraGestures.cs:254-263` (`GroundUnder`) usa `IWaterSurfaceView.SurfaceHeightAt`. Esa función, por ADR-0017 D12 y CA de la 021, devuelve la **mayor de 3 × 3 trozos** (`WaterCeilingMirror.cs:38-56`): es un techo pensado para que la cámara no quede bajo el agua, no la superficie que hay bajo el cursor.
- **Escenario**: un trozo de ribera seca está 2 m por debajo de la lámina de una balsa vecina, a menos de un trozo (32 m). El clic derecho agarra un punto a la cota de la balsa, flotando sobre la ribera:
  - el arrastre desliza el suelo bajo el cursor;
  - la rueda acerca la cámara hacia un punto en el aire;
  - el anillo de la órbita (`PivotMarker`) se dibuja en el aire.
- **Arreglo, en la misma historia que el 1** (≤ 3 archivos de producción):
  - Separar en el puerto el techo (`CeilingAt`, para `LineOfSight`) de la superficie bajo un punto (`SurfaceAt`, la del trozo propio, o nula mientras no haya agua por celda). `GroundUnder` usa la segunda.
  - Archivos: `IWaterSurfaceView`, `WaterCeilingMirror` y `CameraGestures`, con un test de gestos: agua en un trozo vecino más alta, y el punto elegido está en el suelo.

### 3. Menor. El desplazamiento por los bordes sigue tras perder el foco o sacar el ratón de la ventana (011, 018)
- **Dónde**: `CameraController.cs:129-142`. `LoseFocus` no borra `_cursor`, y `Tick` sigue sumando `EdgeMoves(_cursor)`. `GodotInputAdapter.cs:78-92` no atiende `NotificationWMMouseExit`.
- **Escenario**: con `edge_scroll` activado, el jugador baja el ratón a la barra de tareas. El último movimiento queda a ≤ 8 px del borde y la cámara sigue retrocediendo con la ventana sin foco. Eso contradice el caso límite de la línea 413 de la especificación («se sueltan todos: fin … del desplazamiento»).
- **Es latente**: la opción está a `false` en `data/` y no hay interfaz para activarla.
- **Arreglo**: `LoseFocus` y un evento nuevo de «ratón fuera» ponen `_cursor = null`. Test en `CameraControllerTests`.

### 4. Menor. `LineOfSight` recorre la línea de visión a 1 m fijo y sigue más allá del borde del mapa (012, 013)
- **Dónde**: `LineOfSight.cs:20` y `:45-54`.
- **Coste**: a la distancia máxima, unos 6369 m con 16:9 y 4 km, y con el suelo lejano de 30°, salen unas 5500 muestras por `ClearPitchDeg`. Cada muestra hace 4 lecturas del relieve, 9 del agua, `Atan2`, `Asin`, `Cos` y `Acos`, y la función se llama dos veces si `_behindHill`. `Resolve` corre en cada `Tick` y en cada evento de arrastre u órbita (`MovePivot`/`MoveTo`).
- **Lo medido**: el recorrido de la sonda (019c/035) llega a la distancia máxima con la rueda y cumple el presupuesto, pero no mide un arrastre ni una órbita allí.
- **Lo que sobra**: fuera del mapa, `HeightAt` repite la celda del borde, así que esas muestras no cambian nada. Además, el comentario «half a terrain cell of 2 m» ata la constante a un tamaño de celda que vive en `data/`.
- **Arreglo**: cortar el recorrido en el borde del mapa (como `TerrainPicker.ClipToSide`) y derivar el paso de `CellSideMetres / 2`. Opcional: medir con la sonda un arrastre a la distancia máxima.

### 5. Menor. Las cuatro alturas que añade el sombreador para las normales centrales van siempre por el camino lento (027)
- **Dónde**: `terrain_surface.gdshader:548-551`.
- **Qué pasa**: `get_height(index_id, offset)` llama a `get_index_coord` y, con `_background_mode` en su valor por defecto (1, que `Terrain3DView` no cambia), a `get_region_blend`: 4 lecturas de `_region_map`, más `exp` y `log` sobre un `vec2`. En la rama `bilerp` (cerca, `region_mip < 4`) cada píxel hace 12 mezclas de región, 4 más que el original de Terrain3D. Las otras cuatro (`i4..i7`) ya usan `idx_fast`.
- **Coste**: no hay divergencia nueva (la rama es la del original), pero en una GPU modesta es coste por píxel en la zona más grande de la pantalla.
- **Arreglo**: con `idx_fast` y `index[3].x ≥ 1`, `index[3].y ≥ 1`, derivar el oeste y el norte de `index[3]` y saltarse la mezcla de región dentro de una región. Medir antes y después con la sonda. Si no se nota, descartar.

### 6. Menor. `Terrain3DView.CreateTerrain` libera el nodo anterior con `Free()` inmediato (016)
- **Dónde**: `Terrain3DView.cs:208`.
- **Qué pasa**: liberar en mitad de `_Process` un nodo de GDExtension que tiene instancias en el servidor de render no es lo idiomático: lo seguro es `RemoveChild` + `QueueFree`. Hoy solo hay un `Build` por partida, así que es latente.
- **Arreglo**: va con la refactorización de la 036 (hallazgo 13 de r295).

### 7. Menor. Valores de diseño de la marca de la órbita en el código (019b-3)
- **Dónde**: `PivotMarker.cs:10-12` (radio de 24 px, grosor y color).
- **Qué pasa**: el comentario los llama técnicos «hasta que los colores de la interfaz tengan su historia», pero no hay deuda registrada (Grep en `deuda-tecnica.md`).

### 8. Menor. El identificador `"no_tool"` está duplicado (019b-3)
- **Dónde**: `CameraNode.cs:20` y `CameraController.cs:18`.
- **Qué pasa**: el comentario dice que deben ser el mismo, pero nada lo obliga.

### 9. Menor. Una segunda instantánea completa tras `Built` no reconstruye (019a)
- **Dónde**: `ValleyTerrainFeed.cs:77-81`.
- **Qué pasa**: una carga dentro de la sesión subiría los 4096 trozos poco a poco, con el tope por fotograma, en vez de reconstruir tras la pantalla de carga.
- **Es latente**: hoy no hay carga en sesión.

### 10. Menor. Hay dos clases `TerrainRenderGridTests` (027, 016)
- **Dónde**: `tests/Presentation.Tests/Terrain/` y `tests/Presentation.Tests/View/`, para la misma clase de producción.
- **Qué pasa**: cuesta saber dónde va un test nuevo.

## Sin hallazgos (verificado leyendo)
- **Sombreador**:
  - Las cuatro normales centrales se corresponden con sus vecinas: he comprobado los índices uno a uno.
  - `idx_fast` deja dentro de la región las lecturas +2.
  - El desplazamiento de media celda va solo a `VERTEX`. `v_vertex` sigue en el espacio de los texeles, para los UV y las derivadas, como dice la cabecera.
  - `cull_margin` cubre el desplazamiento y la sombra usa el mismo vértice.
  - `_color_maps` con `source_color` casa con la paleta sRGB. Los formatos `Rf` y `Rgba8` coinciden con los de Terrain3D.
- **Cámara**:
  - El cenit (90°) no es singular: `_up` se inclina hacia delante.
  - La órbita rígida es correcta: la transpuesta de una rotación es su inversa.
  - El paneo combinado con un giro usa la cuerda `sin x / x` y da lo mismo a cualquier ritmo de fotogramas.
  - `Return` termina exactamente al acabar el suavizado.
  - `NorthTurn` va por el camino corto. `FirstClearPitch` está acotado (90 pasos + 20 mitades).
  - `TerrainPicker` resuelve sin saltos de raíz, con la fórmula estable.
  - Con la ventana minimizada todo queda congelado y nada lanza.
- **Godot en C#**:
  - Los eventos de la entrada y `SizeChanged` se desconectan en `_ExitTree`.
  - Las teclas sostenidas se sueltan al perder el foco.
  - La rueda no atraviesa los controles.
  - Sin hilos ni `CallDeferred`. Sin `GetNode` en bucles.
- **Arquitectura y datos**:
  - `Presentation` no usa Godot (premisas).
  - Los parámetros de la cámara y de la vista están en `data/game`, con esquema. Las constantes de `Game` llevan su porqué, salvo la del hallazgo 7.
  - No se escribe texto visible.
  - La cámara usa el tiempo real y no toca la simulación.

## Menores: recomendación
- **Agrupar** el 3, el 4 y el 8 en una historia de limpieza de la cámara (≤ 4 archivos: `CameraController`, `GodotInputAdapter`, `CameraNode` y `LineOfSight`), con sus tests.
- **Llevar a la 036** el 6 y el 10, con los 13 y 14 de r295.
- **El 5**: medir primero. Si la sonda no ve diferencia en la rama cercana, descartar con ese motivo.
- **El 7**: anotar como deuda, con disparador en la historia de colores de la interfaz, o descartar si esos colores van a `data/locale`/tema.
- **El 9**: descartar hasta que exista la carga en sesión. Disparador: esa historia.

## Veredicto por submódulo
| Submódulo | Historias `Hecha` | Veredicto | Afectadas |
|---|---|---|---|
| Sombreador del terreno y media celda | 027 | CON SUGERENCIAS | 027 (menor 5) |
| Adaptador Terrain3D y subida | 016, 017, 028b-1, 030 | CON SUGERENCIAS | 016 (menor 6) |
| Réplica y publicación | 001, 002, 024, 029 | SÓLIDO | — |
| Datos de la vista y de la cámara | 006a, 006b, 015a, 015b, 019b-1, 025, 028a | SÓLIDO | — |
| Núcleo de la cámara (reglas, límites, proyección, gestos) | 003-005, 007-014, 019b-2, 021, 032-034 | CON DEFECTOS | 021 (medio 1), 011 y 021 (medio 2), 012 y 013 (menor 4), 011 (menor 3) |
| Entrada y cámara en pantalla | 018, 019b-3, 019b-4 | CON SUGERENCIAS | 018 (menor 3), 019b-3 (menores 7 y 8) |
| Valle y presupuesto | 019a, 019c | SÓLIDO | 019a (menor 9, latente) |
| Campo de caminos | 022, 023a | No revisado de nuevo (r295) | — |

Veredicto: CON DEFECTOS
Hallazgos abiertos: 10 (0 serios, 2 medios, 8 menores). Para `hallazgos-abiertos.md`: los medios 1 y 2 van a una historia (o a un criterio de la 026) que debe estar `Lista` antes de empezar la 026. Los menores, según la recomendación de arriba.
