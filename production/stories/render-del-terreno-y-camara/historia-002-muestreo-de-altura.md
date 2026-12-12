# Historia 002: Altura del terreno en la vista (`TerrainHeightSampler`)

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-002-muestreo-de-altura
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1 y 5
**Pruebas**: criterios de abajo (ADR-0017 D2)
**Requisitos**: TR-camara-001, TR-camara-006
**ADR**: ADR-0017 (estado: aprobado), D2
**Resumen del ADR**: una sola función de `Presentation` da la altura a la cámara, el fantasma y las instancias: bilineal entre centros de celda sobre `ViewMirror`.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la altura sale de la réplica; la conversión de 0,1 mm a metros se hace aquí.
- Prohibido: referenciar Godot; leer la rejilla de trabajo de la simulación.
- Límite: sin asignaciones por consulta.

## Criterios de aceptación
- [ ] CA-REN002-1: GIVEN una réplica con una altura conocida por celda WHEN se pide el centro de una celda THEN sale exactamente esa altura en metros.
- [ ] CA-REN002-2: entre cuatro centros el valor es el bilineal de los cuatro (± 0,001 m), también cruzando el borde de un trozo.
- [ ] CA-REN002-3: en la franja de media celda del borde del mapa y fuera de él sale la altura de la celda de borde más cercana.
- [ ] CA-REN002-4: tras aplicar una publicación que cambia un trozo, las consultas devuelven la altura nueva.

## Notas de implementación
- El tamaño del mapa en celdas y el lado de celda llegan al construir.

## Fuera de alcance
- El rayo contra el terreno (historia 010) y la cota del agua (historia 021).

## Archivos
- src/Presentation/View/TerrainHeightSampler.cs
- tests/Presentation.Tests/View/TerrainHeightSamplerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/View/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainHeightSamplerTests"` — los tests de consulta fallan con `System.NotImplementedException` (firma vacía de `HeightAt`) y `Constructor_AReplicaOfAnotherSize_Throws` por aserción (no lanza).
**Verde final** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainHeightSamplerTests"` — 11 pasan, 0 fallan · build sin warnings · format OK. Batería completa al final de la sesión. Soak N/A (solo Presentation).
**Commits**: test `dfdd9ba0` → feat `0e44d7cf`.
**Criterios**: [x] CA-REN002-1 — `HeightAt_TheCentreOfACell_IsExactlyItsHeightInMetres` · [x] CA-REN002-2 — `HeightAt_BetweenFourCentres_IsTheirBilinearMix`, `HeightAt_AcrossTheEdgeOfAChunk_MixesTheCellsOfBothChunks` · [x] CA-REN002-3 — `HeightAt_TheEdgeStripAndBeyond_…`, `HeightAt_BeyondTheFarCorner_…` · [x] CA-REN002-4 — `HeightAt_AfterAPublicationThatChangesAChunk_IsTheNewHeight` · además cero asignaciones por consulta.
**Decisiones propias**: constructor `(MirrorLayer<int>, TerrainHeightLayout)` con las celdas del mapa, las de un lado de trozo y el lado de celda en metros; lanza `ArgumentException` si el mapa no son trozos enteros o la réplica no tiene los del mapa. La conversión 0,1 mm → m (10 000) es constante universal comentada. **Corrección tras la batería completa** (commit `fix`): la primera versión usaba `GridShape` de `Simulation`, y `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation` lo prohíbe (la capa no lee el estado de trabajo de la simulación); ahora recibe datos planos.

## Revisión de código
Autorrevisión según `/revisar-codigo` (misma sesión): sin Godot, lee solo la réplica, sin asignaciones por consulta (test), sin números de diseño, test antes que implementación. **Sin cambios obligatorios ni sugerencias.**

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-001-publicador-del-terreno.md y production/stories/publicacion-a-la-vista/historia-012-replica-de-la-vista.md
- Desbloquea: historias 010 y 012 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 4 de 4 · **Desviaciones**: ninguna · **Evidencias**: `TerrainHeightSamplerTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: autorrevisión sin cambios obligatorios (arriba) · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
