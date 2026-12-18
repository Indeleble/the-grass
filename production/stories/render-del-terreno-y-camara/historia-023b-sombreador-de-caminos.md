# Historia 023b: Caminos en el sombreador del terreno

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada (espera a 023a y 028b-2; la 027 ya está Implementada). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: 5 archivos de producción recontados; comparte `Terrain3DView.cs`, `TerrainBuildSource.cs` y `ValleyView.cs` con 028b-1/028b-2/019b-3 (`ValleyView.cs`) y 019b-4 (`Terrain3DView.cs`): en serie, después de 028b-2. Permisos: P-S concedido (D128); P-T en uso por 016/027/030 Implementadas, sin concesión nueva en D127–D130 `[PREGUNTA: aplicada la recomendada: vigente]`. Sin hash montado ni soak. Pide capturas revisadas por el usuario y revisión del `godot-shaders-specialist`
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
- [ ] CA-H023b-3 (antes CA-H023-3): una tesela en obra se distingue de la construida por trama, no solo por color (captura, también en escala de grises).
- [ ] CA-H023b-4 (antes CA-H023-5, su uso): cambiar en `data/game/terrain_view/` un color, la trama o el ancho del borde cambia lo dibujado sin tocar código (dos capturas).
- [ ] CA-H023b-5: se conservan la media celda de la 027 (un borde de franja puesto en una coordenada conocida cae ahí con error menor de 0,1 m) y los colores por sustrato de la 028b fuera de la franja (captura).
- [ ] CA-H023b-6: capturas en `production/informes/capturas/` revisadas por el usuario.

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

5 archivos de producción, recontados contra `main` el 2026-12-17.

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
