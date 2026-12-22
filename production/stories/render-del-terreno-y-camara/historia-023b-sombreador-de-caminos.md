# Historia 023b: Caminos en el sombreador del terreno

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Partida (2026-12-22, sesión r623) en [023b-0](historia-023b-0-datos-del-camino-dibujado.md) (datos), [023b-1](historia-023b-1-almacen-de-teselas-de-camino.md) (almacén e indirección, sin pintar) y [023b-2](historia-023b-2-caminos-en-el-sombreador.md) (sombreador y muestra); no se ejecuta, este archivo queda como índice y como fuente del «Contrato del campo». Recuento contra `main` en `74c2833c`: 11 archivos de producción (3 de datos y su binding, 5 de código, el sombreador, `ValleyView.cs` y `RoadFieldSampleTiles.cs`); ver «Partición del 2026-12-22» abajo. Antes: Bloqueada. **2026-12-18, revisión r295 (hallazgos 3 y 4)**: la ficha fija almacenamiento, formato, convenio de muestras y origen de la trama (sección «Contrato del campo», decisiones con `[PREGUNTA: aplicada la recomendada …]` por confirmar con el usuario). Con ellas la historia pasa de 5 a 6 archivos de producción (nace el almacén de teselas) y **se parte en 023b-1 (puerto, almacén e indirección, sin pintar) y 023b-2 (sombreador y datos)**: no pasa a Lista hasta crear las dos fichas. /story-readiness del 2026-12-18 contra `main` en 10f30d6c: 5 archivos de producción recontados; comparte `Terrain3DView.cs`, `TerrainBuildSource.cs` y `ValleyView.cs` con 028b-1/028b-2/019b-3 (`ValleyView.cs`) y 019b-4 (`Terrain3DView.cs`): en serie, después de 028b-2. Permisos: P-S concedido (D128); P-T en uso por 016/027/030 Implementadas, sin concesión nueva en D127–D130 `[PREGUNTA: aplicada la recomendada: vigente]`. Sin hash montado ni soak. Pide capturas revisadas por el usuario y revisión del `godot-shaders-specialist`
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-023b-sombreador-de-caminos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte 2 de 3 de la [023](historia-023-pintar-los-caminos-en-el-valle.md): el adaptador implementa el puerto de la [023a](historia-023a-puerto-y-tope-de-teselas-de-camino.md) y el sombreador del terreno pinta la franja. Se verifica con teselas de prueba, sin red de caminos.

**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D2 con su nota del 2026-12-16, D3 y D7
**Resumen del ADR**: el sombreador propio del terreno lee el campo de distancias por teselas (confirmado por SP-8).
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: sombreador `spatial` de Terrain3D, `ImageTexture` o `Texture2DArray`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el adaptador nombra tipos de Terrain3D.
- Prohibido: números de diseño en el sombreador; modificar `src/Game/addons/terrain_3d/`.
- Límite: terreno ≤ 2 ms de GPU por fotograma.

## Criterios de aceptación
- [ ] CA-H023b-1 (antes CA-H023-1): `ITerrainView` incluye `IRoadFieldTarget` y `Terrain3DView` la implementa; una tesela vacía la quita; `Terrain3DIsolationTests` sigue en verde.
- [ ] CA-H023b-2 (antes CA-H023-2): una tesela de prueba de camino construido se ve como franja de su ancho con borde, pegada al terreno y sin parpadeo de cerca ni de lejos (capturas y grabación).
- [ ] CA-H023b-3 (antes CA-H023-3; decisión del usuario 2026-12-18): el camino en obras es un **fantasma del terminado** (mismo dibujo y color; interior al `road_in_works_fill_opacity_fraction` 0,35 y borde al `road_in_works_edge_opacity_fraction` 0,75; borde oscurecido por `road_edge_shade_fraction` 0,75 en ambos estados), sin rayas ni tinte propio. Se distingue del construido por la forma (borde marcado con interior tenue frente a franja maciza), no por trama ni por color. Capturas en los cinco sustratos, en escala de grises y de noche. Propuesta completa: scratchpad `propuesta-camino-en-obras.md` (agente `art-director`). Cae el punto 4 del contrato del campo (trama por posición del mundo), `road_pattern_step_mm` se retira de `data/` y de `TerrainViewBinding` (cambio de esquema: anotar la migración; entra en la 023b-2) y `road_in_works_colour` se retira. Nombres con sufijo `_fraction` por confirmar con `data.md`.
- [ ] CA-H023b-10 (petición del usuario 2026-12-18, investigación; no bloquea la historia): al hacer el sombreador de caminos se investiga cómo integrar el camino con el terreno de debajo (el mismo camino no se ve igual sobre arena que sobre tierra de distintos tonos): que el sombreador adapte color y borde al sustrato que tiene debajo. Resultado: nota en la ficha con la opción elegida y capturas sobre arena, tierra y limo; si pide trabajo propio, se abre una historia aparte, no se amplía esta.
- [ ] CA-H023b-4 (antes CA-H023-5, su uso): cambiar en `data/game/terrain_view/` un color, la trama o el ancho del borde cambia lo dibujado sin tocar código (dos capturas).
- [ ] CA-H023b-5: se conservan la media celda de la 027 (un borde de franja puesto en una coordenada conocida cae ahí con error menor de 0,1 m) y los colores por sustrato de la 028b fuera de la franja (captura).
- [ ] CA-H023b-6: capturas en `production/informes/capturas/` revisadas por el usuario.
- [ ] CA-H023b-7 (contrato del campo): una tesela con un camino diagonal se lee con distancia correcta a media celda del terreno (error < 0,1 m en el borde, como CA-H023b-5), sin escalones de ~16 mm (formato de 16 bits), y con una tesela vecina el borde compartido no tiene costura (captura ampliada).
- [ ] CA-H023b-8 (almacén): con más teselas que `road_tiles_resident_max` la que no cabe se anota y las demás siguen visibles; `RemoveTile` libera la capa y una tesela nueva la reutiliza (test sin motor del reparto de capas, escrito antes; si el reparto se aísla en `Presentation`).
- [ ] CA-H023b-11 (auditoría de spikes H3, prototipo `geometria-uniones` K8 aprobado por el usuario el 2026-11-29): el aspecto del camino construido es el del enfoque C aprobado (borde irregular y textura de tierra, como `prototypes/geometria-uniones/capturas/*-C-*.png`), no una banda de borde duro; captura comparada con esas imágenes y revisada por el usuario. Además, una tesela de prueba con una plataforma de unión de esquinas redondeadas (radio `union_corner_radius_m`) se pinta sin escalones en las esquinas (captura ampliada).

## Contrato del campo (revisión r295, 2026-12-18; leído contra `main` en `ba1dad43`)
Hechos del código: `RoadFieldTile` (022) trae, por trozo de vista, `SamplesPerSide = ChunkSideMm / CellMm + 1` muestras (con `road_field_cell_mm = 500` y trozos de 16 celdas de 2 m, 65 × 65) con `DistanceMm` (float, de −`road_field_margin_mm` a +`road_field_margin_mm`, es decir −2000 a 2000 mm) y `Kind` (`None`, `Built`, `InWorks`). Las muestras caen en las **esquinas** de las celdas de 0,5 m (la muestra `i` está en `origen + i·CellMm`), con el borde repetido entre trozos vecinos. El sombreador de la 027 lee alturas, color y control en espacio de texel (la altura de la celda `i` es el centro, `(i + 0,5)·celda`) y desplaza el vértice `draw_offset_m` (media celda) en x y z. Un mapa de 2048 × 2048 celdas tiene hasta 128 × 128 = 16 384 trozos.
1. **Almacenamiento.** Un `Texture2DArray` de capas de `SamplesPerSide²` con una capa por tesela presente, más una **textura de indirección** de `ChunksX × ChunksZ` (un texel por trozo de vista, entero de 16 bits: 0 = sin camino, `n + 1` = capa `n`). Capas libres en una lista; `RemoveTile` libera la capa y pone 0. El tope de capas residentes es un valor de `data/game/terrain_view/` (`road_tiles_resident_max`, nuevo; hay que validarlo con el esquema, y la tesela que no cabe se anota en el registro de diagnóstico, no se pierde en silencio). Se descartan «una textura por trozo» (16 384 objetos de motor) y «un mapa por región» (4160² muestras por región con 2 canales de 16 bits: ~69 MB por región, ~277 MB en el mapa real). `[PREGUNTA: aplicada la recomendada: matriz de capas con indirección y tope en datos]`
2. **Formato.** Dos canales de 16 bits flotantes por muestra (`Image.Format.Rgh`): R = distancia en **metros** con signo (mm / 1000, así ±2,0, precisión de ~1 mm), G = tipo (0, 1, 2). 8 bits por canal no sirven: el rango de ±2000 mm a 256 niveles da pasos de ~16 mm, el 10 % del borde de 150 mm. La distancia se interpola a mano con cuatro `texelFetch` (el filtro bilineal del motor mezclaría los tipos); el tipo se toma de la muestra más cercana, y en una muestra con distancia ≥ margen el tipo es `None`.
3. **Convenio de muestras.** El sombreador calcula la posición del fragmento en **metros del mundo de la simulación** (posición de texel más `draw_offset_m`, que es donde el vértice se dibuja), y de ahí la muestra con `origen + i·CellMm`, esquina frente a centro. Leer el campo con la posición de texel cometería un error de media celda del terreno (1 m con celdas de 2 m, frente a los 0,1 m de CA-H023b-5). CA-H023b-5 lo mide con una tesela de prueba cuyo borde cae en una coordenada conocida.
4. **Origen de la trama de la obra.** El campo no trae coordenada a lo largo del camino (solo distancia con signo y tipo), así que la trama de «en obra» se calcula por **posición del mundo**: rayas diagonales por `(x + z) / road_pattern_step_mm`, sin cambiar el puerto ni la tesela. Consecuencia: la trama no sigue la dirección del camino. Si el usuario quiere rayas transversales al camino, habría que ampliar `RoadFieldTile` con un tercer canal (otra historia en la 022 y un cambio del puerto de la 023a). `[PREGUNTA: aplicada la recomendada: trama por posición del mundo; el comentario de `terrain_view.jsonc:28` («paso de la trama a lo largo de los caminos») pasa a decir «paso de la trama en el mundo»]`

## Notas de implementación
- **Paso de los datos al adaptador**: color de construido, color en obra, paso de la trama y ancho del borde los carga la 023a en `TerrainViewBinding`. `ValleyView` los lee de `BaseGameContent` y los entrega en `TerrainBuildSource`; `Terrain3DView` los pone como parámetros del sombreador en `Build`. El sombreador no tiene valores por defecto para ellos. CA-H023b-4 comprueba la cadena entera. `[PREGUNTA: aplicada la recomendada: los datos viajan en TerrainBuildSource, como la paleta de la 028b-1, y no por un método nuevo del puerto]`
- **Se parte de `terrain_surface.gdshader` (027), con lo que le haya añadido la 028b.** No se crea un `terrain_roads.gdshader` aparte: el material tiene un solo sombreador y uno nuevo desharía la corrección de media celda. `[PREGUNTA: aplicada la recomendada: ampliar el sombreador de la 027 en lugar del archivo nuevo que preveía la ficha original]`
- El sombreador de `prototypes/spike-render` no se copia: se reescribe.
- **Revisión del especialista**, como en la 027 y la 026: `godot-shaders-specialist` (solo lectura) revisa sombreador, material y coste de GPU antes de pasar la historia a Implementada.

## Fuera de alcance
- Alimentar las teselas desde la partida (023c). Pasarelas, muros, acequias, barro y desgaste.

## Archivos
- src/Game/Terrain/ITerrainView.cs
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/terrain_surface.gdshader (de 027)
- src/Game/Terrain/TerrainBuildSource.cs (lleva los colores y la trama cargados de datos)
- src/Game/Valley/ValleyView.cs (de 019a: los lee de `BaseGameContent`; permiso P-S, D128)

5 archivos de producción, recontados contra `main` el 2026-12-17. **Recuento del 2026-12-18**: con el contrato del campo se suman el almacén de capas e indirección (nuevo, en `src/Presentation/View/` si se aísla sin motor para testear el reparto de capas) y `data/game/terrain_view/terrain_view.jsonc` con su esquema (`road_tiles_resident_max`, comentario de la trama): 6 archivos o más. Partición propuesta: **023b-1** (`ITerrainView`, `Terrain3DView`, almacén, `TerrainBuildSource`; escribe y quita teselas sin pintar, con CA-H023b-1 y CA-H023b-8) y **023b-2** (sombreador, datos, `ValleyView`; CA-H023b-2 a 7). Se crean las dos fichas al dar la historia por Lista.

### Partición del 2026-12-22 (sesión r623, recontada contra `main` en `74c2833c`)
Hechos del código que cambian el plan de 2026-12-18:
- `Terrain3DView.cs` tiene **349 líneas** (umbral de clase ~300) y la 036 (refactor) sigue sin hacer: el almacén de teselas no cabe dentro; va en una clase de motor propia, `Terrain3DRoadField.cs`, a la que `Terrain3DView` delega `IRoadFieldTarget`.
- `road_tiles_resident_max`, `road_in_works_fill_opacity_fraction`, `road_in_works_edge_opacity_fraction` y `road_edge_shade_fraction` **no existen** en `data/`; `road_pattern_step_mm` y `road_in_works_colour` siguen en `terrain_view.jsonc`, su esquema y `TerrainViewBinding.cs` (solo los usan el binding y `TerrainViewDataTests`). Son 3 archivos de datos con migración de esquema: historia propia.
- Ninguna 028b-2 bloquea ya: su código está en `main` y el usuario aceptó sus capturas el 2026-12-22; la línea del borde pasó a la 020a. Lo que queda abierto de la 028b-2 (CA-3, -4, -6) no toca lo que hacen estas historias.

| Parte | Qué | Archivos de producción | Criterios |
|---|---|---|---|
| [023b-0](historia-023b-0-datos-del-camino-dibujado.md) | Datos: valores nuevos, retirada de la trama y del color en obras, migración | 3 | CA-H023b-3 (parte de datos), CA-H023b-8 (tope en datos) |
| [023b-1](historia-023b-1-almacen-de-teselas-de-camino.md) | Puerto, almacén de capas e indirección; escribe y quita teselas sin pintar | 5 | CA-H023b-1, CA-H023b-8, CA-H023b-7 (16 bits) |
| [023b-2](historia-023b-2-caminos-en-el-sombreador.md) | Sombreador, parámetros desde `data/`, muestra solo en Debug | 4 | CA-H023b-2 a -7, -10, -11 |

Orden: 023b-0 en paralelo con la 036 y la 020a (no comparten archivos); 023b-1 después de la 036 (`Terrain3DView.cs`); 023b-2 después de la 023b-1 y de la 020a (`ValleyView.cs`, y el sombreador si la 020a lo toca).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime revisadas por el usuario (excepción TDD de CLAUDE.md).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [023a](historia-023a-puerto-y-tope-de-teselas-de-camino.md), [027](historia-027-media-celda-del-terreno.md) (ambas sustituyen el sombreador del mismo material: la 027 va antes) y [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md) (mismo adaptador, mismo sombreador y mismo `ValleyView.cs`).
- Desbloquea: [023c](historia-023c-caminos-de-la-partida-en-el-valle.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
