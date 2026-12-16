# Historia 012: Réplica por trozo, igual a la publicación completa

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-vista
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), regla 13
**Pruebas**: criterios de ADR-0010 (validación 7)
**Requisitos**: TR-capas-001
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado); ADR-0011 (aprobado)
**Resumen del ADR**: la vista aplica todas las publicaciones en orden a su réplica (arrays por trozo y versión) y devuelve cada búfer en cuanto sobra; la réplica por deltas es igual a la de una publicación completa.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Game (`TheGrass.Presentation`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la réplica aplica todas las publicaciones en orden; se devuelve cada búfer en cuanto sobra.
- Prohibido: retener un span, array o publicación tras `Release`; leer fuera de la vista.
- Límite: tomar, aplicar y devolver dentro de ≤ 0,5 ms por fotograma en el principal.

## Criterios de aceptación
- [x] CA-PUB012-1: GIVEN un `FullSnapshot` y publicaciones posteriores WHEN se aplican THEN la réplica inicia con él e ignora trozos de pasos anteriores o iguales a su origen. — `AFullSnapshotStartsTheReplica`, `ChunksOfTheOriginStepOfTheSnapshotOrEarlierAreIgnored`
- [x] CA-PUB012-2: GIVEN pasos al azar (semilla), tomas aleatorias y fusiones THEN la réplica incremental es igual a la construida desde una publicación completa del mismo paso, y la secuencia de sucesos recibida es la de todos los pasos. — `TheIncrementalReplicaEqualsOneBuiltFromAFullSnapshot` (3 semillas, 400 pasos, con fusiones)
- [x] CA-PUB012-3: `ChunkVersion(capa, trozo)` es el paso de la última edición; capa o trozo inexistente lanza `ArgumentOutOfRangeException`; sin datos, versión 0 (confirmado por el usuario, 2026-12-05). — `TheVersionOfAChunkIsTheStepOfItsLastEditAndZeroWithoutData`, `AChunkOrLayerThatDoesNotExistIsRejected`
- [x] Determinismo: tomas con semilla fija. — CA-PUB012-2
- [x] Rendimiento: aplicar es proporcional a los trozos sucios. — recorre solo las cabeceras publicadas; `ApplyingAPublicationAllocatesNothing`

## Notas de implementación
- `ViewMirror` de ADR-0010 «Interfaces». `TryTakeDirtyForRender` y el tope de subidas por fotograma quedan fuera de esta historia (ADR-0017, aprobado el 2026-12-07): no se implementan aquí.

## Fuera de alcance
- Terrain3D y render (ADR-0017).

## Archivos
- src/Presentation/View/ViewMirror.cs
- src/Presentation/View/MirrorLayer.cs
- src/Presentation/View/PublicationConsumer.cs
- tests/Presentation.Tests/View/ViewMirrorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ViewMirrorTests"` → `Con error: 15, Superado: 0`: `System.NotImplementedException` en `PublicationConsumer.Consume` y `ViewMirror.ChunkVersion`; el de capas repetidas, `Assert.Throws() Failure: No exception was thrown`.
**Verde final** (lo rellena /dev-story): mismo filtro, 15/15 (test `71ef6c92`, feat `fb4b9a17`). Batería completa de la sesión: Presentation 1023/1023; Simulation 6197/6199, con `Presentation_ReadsNoWorkingStateOfTheSimulation` (de la historia 014, arreglado en `a3117826`) y `Run_WholeBattery_FitsTheTimeBudget` (tiempo, bajo carga); ambos en verde al repetir arquitectura y publicación (567/567). Build sin warnings y `dotnet format --verify-no-changes` OK. Soak aplazado (no hay línea base).

**Desviaciones y decisiones**:
- Además de los criterios: una publicación de un paso ya tenido (republicación en pausa) sustituye a la actual y conserva la anterior, para que la interpolación no salte.
- [PREGUNTA: aplicada la recomendada] Un trozo de una capa que la réplica no tiene lanza `InvalidOperationException`.
- [PREGUNTA: aplicada la recomendada] Las capas se declaran al construir la réplica (`MirrorLayer<T>`: id y número de trozos).
- Los sucesos de las publicaciones devueltas se leen con una devolución de llamada de `PublicationConsumer`.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: ViewMirror, MirrorLayer, PublicationConsumer, ViewMirrorTests, ViewFakes
1. Las dos publicaciones retenidas mantienen vivos los arrays del `FullSnapshot` que compartan, y en pausa no se sueltan hasta el siguiente paso — Consecuencia: unos 16 MB por capa retenidos tras cargar en pausa — Propuesta: deuda (disparador: réplica del terreno real).
2. La réplica ignora una foto completa de un paso no posterior al de la ya aplicada — Consecuencia: si se reutilizara entre partidas, la cargada no se vería — Propuesta: deuda (disparador: historia que cargue una partida en `Game`: crear una réplica por partida).
3. Una capa publicada y no replicada detiene el consumo con la publicación sin devolver — Consecuencia: un mod con capa propia rompería la vista — Propuesta: deuda (disparador: primera capa publicada por un mod).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-005-publicacion-completa.md; production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md
- Condición previa (permiso del usuario): carpetas nuevas bajo `src/Presentation/` y `tests/Presentation.Tests/`.
- Desbloquea: réplica del terreno (épica del terreno) y capas (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
