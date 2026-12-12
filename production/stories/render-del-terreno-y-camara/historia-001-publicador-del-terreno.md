# Historia 001: Publicador del terreno (alturas y sustrato visible)

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-001-publicador-del-terreno
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: los criterios de abajo, sacados de ADR-0010 D4 y ADR-0017 D2
**Requisitos**: TR-render-002, TR-terra-001
**ADR**: ADR-0010 (estado: aprobado), D3 y D4; ADR-0017 (estado: aprobado), D2
**Resumen del ADR**: el dueño del estado publica los trozos de 16 × 16 que cambiaron; la vista los replica en `ViewMirror`. El terreno publica el relieve y el sustrato visible.
**Versión del ADR**: ADR-0010 2026-12-01 · ADR-0017 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el publicador solo lee el estado de su dueño; orden por índice de trozo.
- Prohibido: cambiar estado, consumir azar o enviar comandos desde `Publish`.
- Límite: sin asignaciones por trozo en el paso (se usan los búferes de `PublicationWriter`).

## Criterios de aceptación
- [ ] CA-REN001-1: GIVEN una rejilla en la que el paso cambia la altura de dos trozos WHEN se publica THEN salen esos dos trozos de relieve y ningún otro, con la versión del paso.
- [ ] CA-REN001-2: GIVEN `WholeLayers` THEN salen todos los trozos de las dos capas, cada uno con el paso de su última edición.
- [ ] CA-REN001-3: las alturas publicadas son las de la rejilla en 0,1 mm, fila por fila; el sustrato publicado es el de la capa superior de cada celda.
- [ ] CA-REN001-4: GIVEN un paso sin cambios de terreno THEN no sale ningún trozo.
- [ ] Determinismo: publicar no cambia el hash del estado.

## Notas de implementación
- `IStatePublisher` con identificador estable (`world.terrain`); usa `ITerrainReader.ChunkVersion` y `CopyChunk`.
- Los dos `LayerId` del terreno se declaran junto al publicador, para que `Presentation` los use al construir `ViewMirror`.
- El trozo de la publicación mide `ChunkDeltaSet.ValuesPerChunk` (16 × 16); si la rejilla usa otro lado de trozo, falla al construir.
- Antes de escribir, comprobar qué sustrato da `TopLayerSubstrate` en una celda sin capa superior y publicar el que queda a la vista.

## Fuera de alcance
- La ocupación y los obstáculos; el registro del publicador en la composición de la partida si aún no existe.

## Archivos
- src/Simulation/World/Terrain/TerrainPublisher.cs
- src/Simulation/World/Terrain/TerrainViewLayers.cs
- tests/Simulation.Tests/World/Terrain/TerrainPublisherTests.cs (o la carpeta donde estén los tests de la rejilla)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainPublisherTests"` — «Con error: 9, Superado: 1, Total: 10». Los 9 fallan con `System.NotImplementedException` en `TerrainPublisher.Publish` (firma vacía); el que pasa es `Layers_HaveDifferentIds` (ids distintos, trivial).
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainPublisherTests"` — 10 pasan, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` OK. Batería completa: una sola vez al final de la sesión (ver informe). Soak aplazado (no hay línea base).
**Commits**: test `61828b85` → feat `d899582c`.
**Criterios**: [x] CA-REN001-1 — `Publish_AStepThatMovesTwoChunks_SendsThoseTwoReliefChunksWithItsStep` · [x] CA-REN001-2 — `Publish_WholeLayers_SendsEveryChunkOfBothLayersWithTheStepOfItsLastEdit` · [x] CA-REN001-3 — `Publish_Relief_IsTheSurfaceOfTheGridRowByRow`, `Publish_Substrate_IsTheLayerInSightOfEachCell` · [x] CA-REN001-4 — `Publish_AStepWithoutTerrainChanges_SendsNoChunk` · [x] Determinismo — `Publish_DoesNotChangeTheStateOfTheTerrain` · además cero asignaciones en el camino caliente y falla al construir con otro lado de trozo.
**Decisiones propias**: (1) sustrato visible = el del relleno de más arriba si hay; si no, la capa superior mientras le quede espesor; si no, el de la capa inferior (la nota de la historia lo pedía comprobar; `TerrainPublisher.SubstrateInSight`). (2) Un trozo sale cuando la versión de su grupo (`Relief` para el relieve, `Column` para el sustrato) es la del paso; `WholeLayers` envía todos con su versión. (3) El relieve de un obstáculo (`ObstacleRise`) sale por el grupo `Relief`, como pide el test.

## Revisión de código
Autorrevisión según `/revisar-codigo` (misma sesión): arquitectura (solo `Simulation`, sin Godot, solo lectura del terreno), determinismo (orden por índice de trozo, sin azar), sin números de diseño (el 256 sale de `ChunkDeltaSet.ValuesPerChunk`), TDD en el historial (test `61828b85` antes de feat `d899582c`), métodos pequeños. **Sin cambios obligatorios.**
Sugerencia: el publicador envía un trozo solo si su versión coincide con el paso publicado; si algún día se publica un paso saltándose otro, ese cambio no se enviaría salvo con `WholeLayers`. Disparador: que el bucle publique con pasos agrupados.

## Dependencias
- Depende de: production/stories/rejilla-del-terreno/historia-006-cambios-del-paso.md y production/stories/publicacion-a-la-vista/historia-003-formas-referencia-y-trozo.md
- Desbloquea: historias 002 y 017 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 5 de 5 · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04) · **Evidencias**: `TerrainPublisherTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: autorrevisión sin cambios obligatorios (arriba). Su sugerencia no tiene consecuencia hoy: el bucle publica en la fase 7 de cada paso (`SimulationStep.Run`) · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
