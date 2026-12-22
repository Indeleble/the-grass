# Historia 023b-2: Caminos en el sombreador del terreno

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada (espera a la [023b-1](historia-023b-1-almacen-de-teselas-de-camino.md) y a la [020a](historia-020a-faldon-y-borde-del-mapa.md): mismo `ValleyView.cs`, y el sombreador si la 020a lo toca). 4 archivos de producción contados contra `main` en `74c2833c` (2026-12-22, sesión r623). Pide revisión del `godot-shaders-specialist` antes de Implementada y capturas revisadas por el usuario
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 2 de 3 de la [023b](historia-023b-sombreador-de-caminos.md). El sombreador del terreno (027, con el color de la 028b-2) lee el almacén de la 023b-1 y pinta la franja del camino sobre el color del sustrato. Se verifica con una **muestra de teselas** compilada solo en el editor y en Debug, sin red de caminos (la red llega en la 023c). Contrato del campo: puntos 1 a 3 de la 023b; el 4 (trama) cae con CA-H023b-3.

**Permiso**: `src/Game/Valley/` (P-S), concedido por el usuario el 2026-12-17 (D128).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D2 con su nota del 2026-12-16, D3 y D7
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: sombreador `spatial` de Terrain3D 1.1.0 (`sampler2DArray`, `texelFetch`), `set_shader_param` del material
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el adaptador nombra tipos de Terrain3D; el aspecto sale de `data/game/terrain_view/`.
- Prohibido: números de diseño en el sombreador (ni valores por defecto de los parámetros de aspecto); modificar `src/Game/addons/terrain_3d/`.
- Límite: terreno ≤ 2 ms de GPU por fotograma.

## Criterios de aceptación
- [ ] CA-H023b2-1 (CA-H023b-2): con la muestra, una tesela de camino construido se ve como franja de su ancho con borde, pegada al terreno y sin parpadeo de cerca (`min_distance_m`) ni de lejos (`initial_distance_m` y la distancia máxima) (tres capturas y una grabación corta).
- [ ] CA-H023b2-2 (CA-H023b-3): el tramo en obras de la muestra se ve como fantasma del terminado: mismo dibujo y color, interior a `road_in_works_fill_opacity_fraction`, borde a `road_in_works_edge_opacity_fraction`, borde oscurecido por `road_edge_shade_fraction` en los dos estados; sin rayas ni tinte propio. Capturas sobre los cinco sustratos, en escala de grises y de noche (si el ciclo de luz aún no existe, se anota y la de noche queda pendiente en la ficha).
- [ ] CA-H023b2-3 (CA-H023b-11, aspecto C de K8): el construido tiene el borde irregular (`road_edge_noise_mm`, `road_noise_wavelength_mm`) y la textura de tierra (`road_surface_variation_fraction`) del enfoque C; captura comparada lado a lado con `prototypes/geometria-uniones/capturas/*-C-*.png` y revisada por el usuario. (La segunda mitad de CA-H023b-11, la plataforma de unión con esquinas redondeadas sin escalones, pasa a la [023d](historia-023d-campo-con-el-contorno-de-las-piezas.md): `RoadFieldSection` solo da distancia al eje con su ancho y no puede formar esa plataforma.)
- [ ] CA-H023b2-4 (CA-H023b-4): cambiar en `terrain_view.jsonc` el color del construido, el ancho del borde o una fracción cambia lo dibujado sin tocar código (dos capturas, antes y después de cambiar el color).
- [ ] CA-H023b2-5 (CA-H023b-5 y -7, contrato punto 3): el sombreador calcula la muestra desde la posición del mundo de la simulación (texel + `draw_offset_m`), con las muestras en las esquinas (`origen + i·CellMm`). La muestra trae un borde en una coordenada conocida y un tramo diagonal que cruza el borde de dos trozos: el borde cae donde debe con error < 0,1 m (captura ortográfica o cenital con la medida anotada), sin escalones de ~16 mm y sin costura entre las dos teselas (captura ampliada).
- [ ] CA-H023b2-6: fuera de la franja (distancia ≥ ancho del borde) el terreno conserva el color por sustrato de la 028b-2 (captura junto a una frontera de sustratos).
- [ ] CA-H023b2-7 (CA-H023b-10, investigación, no bloquea): nota en la ficha sobre cómo adaptar el color y el borde del camino al sustrato de debajo, con capturas sobre arena, tierra y limo; si pide trabajo propio, se propone otra historia.
- [ ] CA-H023b2-8: GPU del terreno con caminos: con la muestra a la vista, a `initial_distance_m`, el coste del terreno no supera los 2 ms; se anota la medida (método de la 019c o, si ya existe, la sonda de GPU de la 020b) y si la máquina estaba cargada.
- [ ] CA-H023b2-9: el `godot-shaders-specialist` (solo lectura, contexto limpio) revisa sombreador, material y coste; sus hallazgos se arreglan o se anotan antes de Implementada. Capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- **Se amplía `terrain_surface.gdshader`** (027 y 028b-2), sin sombreador nuevo: el material tiene uno solo y otro desharía la media celda.
- **Lectura**: índice de capa con `texelFetch` en la indirección (por trozo); distancia con cuatro `texelFetch` de la capa e interpolación a mano; tipo de la muestra más cercana; con distancia ≥ margen, tipo `None`. El filtro del motor no se usa (mezclaría tipos).
- **Parámetros**: `Terrain3DRoadField` (023b-1) enlaza la matriz, la indirección y el aspecto de `TerrainBuildSource.Roads` con `set_shader_param` en `Build`. Ningún `uniform` de aspecto con valor por defecto.
- **Muestra** (`RoadFieldSampleTiles.cs`, solo `#if TOOLS`, como `RoadScenarioRunner`): con `--road-field-sample` en la línea de órdenes, `ValleyView` le pasa el adaptador cuando el terreno está construido y la muestra genera con `RoadFieldTile.Generate` (022) y escribe en el puerto unas secciones fijas junto al centro del mapa: un tramo recto construido con el borde en una coordenada conocida, uno diagonal que cruza dos trozos, una unión de tres ramas, un tramo en obras y uno sobre cada sustrato visible. Las capturas se hacen con el camino del puente de la 028b-2 (Godot lanzado a mano y `run_project attach:true`; `run_script` pide confirmación). `[PREGUNTA: aplicada la recomendada: muestra por línea de órdenes, sin `run_script`, para que una sesión sin ventana pueda capturar]`

## Fuera de alcance
- Alimentar las teselas desde la partida (023c). Contorno de las piezas (023d). Pasarelas, muros, acequias, barro y desgaste.

## Archivos
- src/Game/Terrain/terrain_surface.gdshader (de 027)
- src/Game/Terrain/Terrain3DRoadField.cs (de 023b-1: enlaza los parámetros)
- src/Game/Valley/ValleyView.cs (de 019a: `Roads` en la fuente desde `BaseGameContent`, y la muestra; permiso P-S, D128)
- src/Game/Valley/RoadFieldSampleTiles.cs (nuevo, solo `TOOLS`)

4 archivos de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime revisadas por el usuario y revisión del `godot-shaders-specialist` (excepción TDD de CLAUDE.md).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [023b-1](historia-023b-1-almacen-de-teselas-de-camino.md) (y por ella 023b-0 y 036), [020a](historia-020a-faldon-y-borde-del-mapa.md) (mismo `ValleyView.cs`; mismo sombreador si lo toca), 027 y 028b-2 (en `main`).
- Desbloquea: [023c](historia-023c-caminos-de-la-partida-en-el-valle.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
