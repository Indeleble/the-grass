# Historia 017: Ver la acequia construida y el agua que lleva, sin dientes de sierra

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Bloqueada (espera el veredicto del prototipo `prototypes/aspecto-acequia/`; al tenerlo, se parte en piezas de ≤ 5 archivos y pasa a Lista)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: L (provisional; se parte)
> **Rama**: por asignar
> **Versión del manifesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r685: creada)

## Contexto
**Origen**: petición del usuario del 2026-12-23: los canales de 0,5 y 1 m deben verse lisos en curva, «sin dientes de sierra», sobre un terreno de casillas de 2 m que no baja. El prototipo de aspecto (`prototypes/aspecto-acequia/README.md`) compara cuatro formas (pintada, hueco con la lámina de siempre, hueco con cinta de agua, bordos) con criterios de captura fijados antes de construir; esta historia hace en `src/` la que salga, con TDD en lo que no sea dibujo puro (la malla a partir del trazo es lógica comprobable).
**Especificación**: `agua/obras-hidraulicas` (aprobada), «Requisitos visuales y sonoros» (surco con el agua en movimiento, sin etiquetas); regla 2 («la obra visible sigue la curva trazada; el agua se mueve por las celdas»).
**Pruebas**: CA-27 (sin el montón de tierra, ver la 005), CA-41.
**Requisitos**: ninguno propio (TR-agua-006, contrato con la vista, si cambia lo que recibe).
**ADR**: ADR-0017 (aprobado); ADR-0020 (aprobado), D2 «Vista»; ADR-0001 (aprobado), D13 (la vista no escribe el agua).
**Ensamblados**: Presentation y Game · **APIs de Godot**: según la opción (`ArrayMesh`/`SurfaceTool`, sombreador del terreno, `ShaderMaterial`)

### Qué hay hoy (leído en el código, `cda6f72d`)
- El terreno es Terrain3D con el sombreador propio `src/Game/Terrain/terrain_surface.gdshader`; los caminos se pintan con un campo de distancia por trozo (`RoadTileTextures.cs`, render 023b).
- La lámina es `src/Game/Water/water_surface.gdshader`, por celda e interpolada entre centros; con la 012b una celda con zanja da su nivel η, por debajo del terreno.

## Criterios de aceptación (de la opción recomendada, B2; se reescriben con el veredicto)
- [ ] Malla de la zanja a partir del trazo publicado (013): taludes y fondo cada `ditch_mesh_step_m` `[PREGUNTA: el paso y los colores salen del prototipo y van a `data/` por la especificación]`, sobre la altura del terreno muestreada con `TerrainHeightSampler`; función pura en Presentation con test antes (aserción que falla: una recta de 10 m da 0 vértices).
- [ ] El terreno no se dibuja dentro de la franja de la acequia (mismo campo de distancia que los caminos, con su tipo).
- [ ] El agua de la acequia se dibuja dentro de la zanja con el nivel de las celdas de la cadena interpolado a lo largo del trazo.
- [ ] **Captura** (la revisa el usuario; necesita la 016): en el valle, semilla 1, una acequia estrecha y una ancha que arrancan del río (o de una zanja de 2 m de la 088c) y giran con radio 2 y 5 m; con la cámara a 10, 40 y 150 m, alta y baja. **Qué debe mirar el usuario**: bordes lisos (V1), agua sin cuadrados ni peldaños (V2), sin agua fuera de la zanja (V3), 0,5 y 1 m distinguibles (V4), el arranque en el río continuo (V5); y que el agua **entra sola y llega al final** (momento de referencia de la especificación).
- [ ] Coste por fotograma con 40 km de acequia en vista, anotado frente al presupuesto de render (`docs/20-arquitectura/rendimiento.md`).
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada` (toca `.gdshader`; `.claude/rules/sesiones.md`).

## Archivos
Provisional (opción B2): más de 5 → se parte con el veredicto, p. ej. (a) malla de la zanja (Presentation, lógica) y su nodo; (b) recorte del terreno y tipo «acequia» en el campo de distancia; (c) cinta de agua.
- src/Presentation/View/DitchMesh.cs (nuevo)
- src/Game/Water/DitchView.cs (nuevo) `[PREGUNTA: aplicada la recomendada: junto a `WaterSurfaceView`]`
- src/Game/Terrain/terrain_surface.gdshader
- src/Presentation/View/RoadFieldTile.cs o su equivalente para el tipo «acequia»
- src/Game/Water/ditch_water.gdshader (nuevo, B2)
- src/Game/Valley/ValleyView.cs

## Fuera de alcance
- Montón de tierra, compuerta, pozo, shaduf, sonido.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los archivos de cada parte.

## Qué cambia en el hash, la huella y el soak
Nada en la simulación.

## Dependencias
- Depende de: el prototipo de aspecto (veredicto del usuario), 012b, 013, 016.
- Desbloquea: el cierre de lo jugable mínimo de la acequia.

## Evidencias
**Tipo**: Visual · **Exigido**: captura revisada por el usuario; test antes en la malla.
**Fallo inicial** (lo rellena /dev-story, en la parte de lógica):
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
