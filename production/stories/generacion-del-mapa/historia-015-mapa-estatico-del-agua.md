# Historia 015: Mapa estático del agua y orillas

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 7 y regla 2 (orillas)
**Pruebas**: `pruebas.md` de generación, CA-12a a CA-12d
**Requisitos**: TR-mapa-007, TR-mapa-008
**ADR**: ADR-0009 D11 (aprobado)
**Resumen del ADR**: el mapa estático se deriva de la forma del valle, más las celdas de entrada y salida; no lleva agua.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: datos inmutables.
- Prohibido: cualquier dato de agua en la generación.
- Límite: sin impacto.

## Criterios de aceptación
- [x] CA-12a y CA-12b: celdas de cauce, ramblas, meandros y charca, con entrada y salida en el borde. (`Water_Holds…`, `ChannelCells_…`, `EntryAndExit_…`; «ningún dato de agua» lo garantiza el tipo: solo índices de celda)
- [x] CA-12c: anchos del cauce y de las ramblas. (`Channel_IsAsWide…`, `Wadis_AreNoWider…`)
- [x] CA-12d: orillas llanas a los dos lados del cauce y un tramo de cruce en cada rambla. (`ChannelBanks_…`, `EveryWadi_…`; 100 de 100 en `HundredSeeds_HaveCrossableBanks`)

## Notas de implementación
- La comprobación de orillas usa solo el terreno.

## Fuera de alcance
- Agua y pasarelas.

## Archivos
- src/Simulation/MapGeneration/StaticWaterMap.cs
- src/Simulation/MapGeneration/DryStreams.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/StaticWaterMapTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `StaticWaterMapTests` en Release 4 de 7 con error (`NotImplementedException` de `StaticWaterMap.Of`; `ChannelBanks_AreFlatEnoughToCrossAnywhere` con orillas de más de 5° en las bocas de las ramblas de `valle-1` a `valle-3`).
**Verde final** (lo rellena /dev-story): `MapGeneration` en Release 546 de 546; las tres baterías explícitas de 100 semillas (drenaje, afloramientos, orillas) en verde; `dotnet format --verify-no-changes` limpio. Soak aplazado.

## Decisiones propias
1. `[PREGUNTA: aplicada la recomendada]` Para que las orillas se crucen también en las bocas de rambla (CA-12d no las exceptúa), el lecho de una rambla no baja del «umbral de boca»: cota del cauce + `profundidad_cauce_m` − 0,9 × 2 m × tan(`pendiente_orilla_cruce_max_grados`) (≈ 0,34 m sobre el fondo del cauce). Sobre el lecho seco y la llanura, donde el suelo ya está a esa altura, la celda sigue siendo rambla con corte nulo. Alternativa no tomada: exceptuar las bocas de rambla en CA-12d (cambio de especificación).
2. La tolerancia de CA-12c es una celda: hasta su diagonal cuando el cauce corre en oblicuo.
3. «Hasta `separacion_nodos_min_m` a cada lado» se mide entre la primera celda fuera del cauce y la que está a 2 m de la orilla.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: StaticWaterMap, DryStreams, MapGenerator, MapGenerationStep
1. El umbral de boca hace poco profundas las ramblas en los 120 m del lecho seco (≤ 0,16 m, frente a `profundidad_rambla_m` = 1) — Consecuencia: cambia lo que se verá — Propuesta: revisarlo en la primera captura del valle (disparador: render del terreno).
2. Las pasarelas del mapa estático no llevan agua ni profundidad — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: historias 010 y 014
- Desbloquea: historia 018; hidrología

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Cierre: BLOCKED (2026-12-12)
No se cierra. `StaticWaterMapTests` pasa (también su barrido de 100 semillas, sobre `FinishedMaps`), pero las garantías de la 019, que generan el valle completo como el juego, incumplen sus criterios:
- Datos base, `HundredSeeds_MeetTheGuarantees`: CA-12c en `valle-13` (cauce de 6 m de ancho) y CA-12d en `valle-57` (orilla empinada).
- Pendiente del cauce 0,005, `HundredSeeds_MeetTheGuaranteesAtTheExtremeGradients`: CA-12d en unas 50 de las 100 semillas. Con 0,0002, CA-12c en `valle-13` y CA-12d en `valle-57`.
Falta explicar por qué difieren los dos barridos y corregir la causa. Siguiente paso: `/dev-story`, junto con la 019. TD-420 sigue abierta.
El resto de la definición de hecho se cumple (build, format, tests de la suite, revisión APPROVED WITH SUGGESTIONS); sin soak.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
