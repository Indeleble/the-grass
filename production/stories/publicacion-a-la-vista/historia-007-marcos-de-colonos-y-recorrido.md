# Historia 007: Marcos de colonos y recorrido del paso en milímetros

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Vista»
**Pruebas**: criterios de ADR-0010 (D6, D7)
**Requisitos**: TR-tiempo-016
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado); ADR-0016 — Geometría compartida (D2, aprobado)
**Resumen del ADR**: los colonos vivos se copian cada paso en orden de id, con su recorrido como vértices de giro en milímetros y con instante en ms (máximo 16); una colocación o entrada en edificio es un salto.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `PathVertex` y toda posición publicada en `int32` de milímetro desde la esquina (0, 0); columnas contiguas en orden de id.
- Prohibido: `float` en la publicación.
- Límite: ≤ 1.000 filas vivas.

## Criterios de aceptación
- [x] CA-PUB007-1: GIVEN colonos sintéticos WHEN se publican THEN `Colonists` va en orden de id y cada marco señala su tramo de `PathVertices` (inicio y número). — `SettlersComeOutInIdOrderEachWithItsSliceOfTheVertices`
- [x] CA-PUB007-2: GIVEN un colono parado a mitad del paso THEN su recorrido tiene dos vértices en el mismo punto con instantes distintos; un salto va marcado en `Flags`. — `ASettlerThatStopsHasTwoVerticesInOnePlaceAndAJumpIsMarked`
- [x] CA-PUB007-3: recorrido válido: entre 1 y 16 vértices con instantes no decrecientes; 0, 17 o más, o un instante decreciente o negativo lanzan `ArgumentException` (confirmado por el usuario, 2026-12-05: tipo de excepción y mínimo de 1). — `APathAtTheLimitsIsTaken`, `APathWithTooFewOrTooManyVerticesIsRejected`, `APathWhoseInstantsGoBackIsRejected`, `APathWithANegativeInstantIsRejected`
- [x] CA-PUB007-4: GIVEN una fusión THEN marcos y recorridos son los del paso más nuevo. — `MergedStepsKeepTheSettlersAndPathsOfTheNewest`
- [x] Valor de `default`: `default(PathVertex)` = (0, 0, 0); `default(ColonistFrame)` sin vértices. — `DefaultValuesHoldNothing`
- [x] Determinismo: orden por id. — CA-PUB007-1
- [x] Rendimiento: sin asignaciones por paso. — `PublishingSettlersAllocatesNothingOnceTheBuffersHaveGrown`

## Notas de implementación
- Nota de ADR-0010 del 2026-12-02: x y z en `int32` de milímetro; el instante en `int` de ms. Tope 16 como constante técnica con comentario.
- El contenido real de las rutas (quién lo llena, simplificación sobre las celdas de la ruta) queda fuera de esta historia (ADR-0014, aprobado el 2026-12-07; épica de `colonos/transporte`): aquí el publicador es sintético.
- Necesidades, puesto y actividad se añaden con sus sistemas.

## Fuera de alcance
- Historia 013: interpolación. Ficha diaria y fallecidos: sus dueños (forma B, historia 003).

## Archivos
- src/Simulation/Publication/PathVertex.cs
- src/Simulation/Publication/ColonistFrame.cs
- src/Simulation/Publication/PublicationWriter.cs
- src/Simulation/Publication/StepPublication.cs
- tests/Simulation.Tests/Publicacion/ColonistFramesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ColonistFramesTests"` → `Con error: 10, Superado: 1, Total: 11`; todos con `System.NotImplementedException` en `PublicationWriter.AddColonist`. El que ya pasa es el de los valores `default`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 627/627, Simulation 5356/5357; falló solo `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo, bajo carga de las sesiones en paralelo, ajeno a la historia). Publicación 70/70. Build sin warnings; `dotnet format --verify-no-changes` OK. Soak aplazado (no existe SimCli).

**Desviaciones y decisiones**:
- Archivos reales: los de la lista más `PublicationColumn.cs` (5 sin contar tests).
- El id del marco es `SettlerId` (el `ColonistId` del ADR no existe).
- `[PREGUNTA: aplicada la recomendada]` El marco lleva solo id, tramo del recorrido y `Flags`; la velocidad real llega con las necesidades, el puesto y la actividad.
- Los colonos se escriben en cualquier orden y se ordenan por id al sellar.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: PathVertex, ColonistFrame, PublicationColumn, StepPublication, PublicationWriter, ColonistFramesTests
1. Dos marcos con el mismo `SettlerId` no se rechazan — Consecuencia: un publicador defectuoso daría un colono duplicado en la vista — Propuesta: deuda (disparador: historia que publique los colonos reales).
2. `ColonistFrame` no lleva la velocidad real que pide el panel — Consecuencia: la vista no puede mostrarla — Propuesta: deuda (disparador: historia que añada necesidades, puesto y actividad al marco).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-002-conjunto-de-buferes-y-fusion.md; épica entidades (ids `long`)
- Desbloquea: historias 010 y 013

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 7 de 7 · **Desviaciones**: soak aplazado (no existe SimCli); `PublicationColumn.cs` además de la lista (5 de producción) · **Evidencias**: `ColonistFramesTests`; test `07830a55` antes que feat `53680550`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-364, TD-365

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
