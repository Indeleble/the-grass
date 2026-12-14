# Historia 023: Pintar en el valle los caminos construidos y en obra

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (espera a 016, 017, 019 y 022)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D116. Es el final del camino ★ de herramientas-de-trazado: «ve construirse».
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (aprobado) D2, D3 y D7: el sombreador propio del terreno lee el campo de distancias; 2 teselas por fotograma (provisional).
**Ensamblado**: Game · **APIs de Godot**: sombreador propio de Terrain3D, `ImageTexture` o `Texture2DArray`

**Comprobado en el código (main, 2026-12-14)**: `src/Game/` no tiene aún `Terrain/` ni `Valley/` (los crean 016 y 019); 016 deja `SetRoadFieldTile` para esta épica de dibujo. El sombreador de `prototypes/spike-render` es un prototipo: no se copia, se reescribe.

## Criterios de aceptación
- [ ] CA-H023-1: `ITerrainView` gana `SetRoadFieldTile(chunkIndex, ...)`; una tesela vacía la quita; solo el adaptador nombra tipos de Terrain3D.
- [ ] CA-H023-2: un camino construido se ve como franja de su ancho con borde, pegada al terreno y sin parpadeo de cerca ni de lejos.
- [ ] CA-H023-3: un camino en obra se distingue del construido por trama, no solo por color.
- [ ] CA-H023-4: al cambiar la red se suben solo las teselas marcadas, como mucho las de los datos por fotograma; las demás, en los siguientes.
- [ ] CA-H023-5: colores, trama, ancho del borde y tope por fotograma salen de `data/game/terrain_view/`.
- [ ] CA-H023-6: capturas (cerca, lejos, una unión y una obra) revisadas por el usuario.

## Archivos
- src/Game/Terrain/ITerrainView.cs (de 016)
- src/Game/Terrain/Terrain3DView.cs (de 016)
- src/Game/Terrain/terrain_roads.gdshader (nuevo)
- src/Game/Valley/ValleyView.cs (de 019)
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json

## Fuera de alcance
Pasarelas, muros y acequias (mallas); barro, desgaste y uso; el plano sin confirmar.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: capturas con godot-mcp-runtime revisadas por el usuario (excepción TDD de CLAUDE.md).

## Dependencias
- Depende de: 016, 017, 019 y 022. Comparte `ValleyView.cs` con herramientas-de-trazado 018: en serie.
- Para verlo en una partida real: montaje 019 y 020 y caminos 010c.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
