# Historia 013: Posición interpolada del colono sobre su recorrido

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r3-vista
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Vista»
**Pruebas**: criterios de ADR-0010 (validación 6)
**Requisitos**: TR-tiempo-016
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado), D7
**Resumen del ADR**: con la fracción f del tramo, la vista busca el instante f × `paso_mundo_s` en el recorrido publicado y devuelve el punto de la polilínea; no interpola un salto ni una publicación fusionada.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Game (`TheGrass.Presentation`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: interpolación en funciones puras sobre la ruta publicada; tipos `System.Numerics`.
- Prohibido: interpolar a través de una fusión o un salto; devolver a la simulación un valor en `float`.
- Límite: —

## Criterios de aceptación
- [x] CA-PUB013-1: GIVEN un recorrido con un giro WHEN f recorre [0, 1] THEN el punto está siempre sobre la polilínea (no corta la esquina). — `ThePointNeverCutsTheCorner`, `ThePointFollowsThePolylineAtTheInstantOfTheFraction`
- [x] CA-PUB013-2: GIVEN dos vértices en el mismo punto con instantes distintos THEN el colono permanece parado entre ellos. — `TwoVerticesInOnePlaceKeepTheSettlerStill`
- [x] CA-PUB013-3: GIVEN f congelada THEN la misma posición; GIVEN un salto o `FirstStep` < `Step` THEN devuelve la posición final sin interpolar. — `AFrozenFractionGivesTheSamePosition`, `AJumpIsNotInterpolated`, `AMergedPublicationIsNotInterpolated`
- [x] CA-PUB013-4: f < 0 o > 1 se recorta a [0, 1]; f `NaN` lanza `ArgumentException` (confirmado por el usuario, 2026-12-05). — `AFractionOutsideTheStretchIsHeldInside`, `AFractionThatIsNotANumberIsRejected`
- [x] Determinismo: función pura. — CA-PUB013-3
- [x] Rendimiento: sin asignaciones. — `InterpolatingAllocatesNothing`

## Notas de implementación
- `StepInterpolation.ColonistPosition` de ADR-0010 «Interfaces». La altura sale de la réplica del terreno, no de aquí. La conversión de mm a metros `float` se hace aquí.

## Fuera de alcance
- Historia 014: hora y estación. Suavizado de cámara: épica de cámara.

## Archivos
- src/Presentation/View/StepInterpolation.cs
- src/Presentation/View/WorldPoint.cs
- tests/Presentation.Tests/View/ColonistInterpolationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/View/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ColonistInterpolationTests"` → `Con error: 21, Superado: 0`: `System.NotImplementedException` en `StepInterpolation.ColonistPosition`.
**Verde final** (lo rellena /dev-story): mismo filtro, 21/21 (test `06b1445a`, feat `507749bb`). Batería completa: ver historia 012. Soak aplazado.

**Desviaciones y decisiones**:
- `ColonistPosition` recibe además `worldStepSeconds` (el `paso_mundo_s` viene de `data/` y la publicación no lo lleva; la firma del ADR-0010 no lo tenía).
- Antes del primer vértice el colono está en él, y después del último, en el último.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: StepInterpolation, WorldPoint, ColonistInterpolationTests
1. Una fila fuera de rango lanza `IndexOutOfRangeException` del span, no `ArgumentOutOfRangeException` — Consecuencia: ninguna (es un defecto del llamante) — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-007-marcos-de-colonos-y-recorrido.md; production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md
- Desbloquea: cámara siguiendo y colonos (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
