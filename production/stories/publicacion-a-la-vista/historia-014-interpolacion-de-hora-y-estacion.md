# Historia 014: Hora y estación interpoladas

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r3-vista
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Vista» y caso 19
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-53; criterios de ADR-0010 (validación 6)
**Requisitos**: TR-tiempo-016
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado), D7
**Resumen del ADR**: la fase continua de hora y estación es la del paso k − 1 más f × un paso; a 50x se muestra la última publicación sin interpolar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Game (`TheGrass.Presentation`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: interpolación en funciones puras con la fracción como entrada.
- Prohibido: `DateTime` o `Stopwatch`; interpolar a través de una fusión.
- Límite: —

## Criterios de aceptación
- [x] CA-53 (parte de interpolación): GIVEN el juego a las 23:00 y a las 10:00 WHEN se cambia de 1x a 5x THEN la fase publicada en el fotograma anterior y en el siguiente difiere como mucho lo que avanza la hora en un fotograma a 5x, sin saltos; en pausa no cambia. — `ChangingFromOneToFiveSpeedDoesNotJumpAndPauseDoesNotChange`
- [x] CA-PUB014-1: GIVEN f creciente, también al reescalarla, THEN la hora interpolada es continua y monótona, incluido el cambio de día y de estación. — `TheHourIsContinuousAndMonotonicAcrossStepsDaysSeasonsAndYears`, `MidnightStartsTheNextDayWithItsSeasonAndYear`
- [x] CA-PUB014-2: GIVEN una publicación fusionada THEN se usa la fase del paso más nuevo. — `AMergedPublicationShowsTheNewestStepWithoutInterpolating`
- [x] Determinismo: función pura. — la publicación solo copia la fecha; los tests de hash de publicación siguen en verde
- [x] Rendimiento: sin asignaciones. — `InterpolatingTheCalendarAllocatesNothing`

## Notas de implementación
- `StepInterpolation.Calendar`; la misma función la usa el ciclo de luz. Reescalar f lo hace el planificador (épica bucle-y-hash o Presentación del tiempo): aquí solo se consume.

## Fuera de alcance
- Curva de luz: épica del ciclo de luz.

## Archivos
- src/Presentation/View/StepInterpolation.cs
- src/Presentation/View/CalendarPhase.cs
- src/Simulation/Publication/StepPublication.cs
- tests/Presentation.Tests/View/CalendarInterpolationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/View/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CalendarInterpolationTests"` → `Con error: 14, Superado: 0`: `System.NotImplementedException` en `StepPublication.Date`, `StepInterpolation.Calendar` y `CalendarPhase`.
**Verde final** (lo rellena /dev-story): mismo filtro, 14/14 (test `0176b42b`, feat `3d89184f`, fix `a3117826`). La batería completa hizo fallar `Presentation_ReadsNoWorkingStateOfTheSimulation` (`TheGrass.Simulation.Time.Season`); tras el fix, arquitectura y publicación 567/567 y Presentation 1023/1023. Soak aplazado.

**Desviaciones y decisiones**:
- Archivos reales (6 sin tests): los de la lista (`StepInterpolation`, `CalendarPhase`, `StepPublication`) más `PublicationPool`, `PublisherRegistry` y `PublishedDate`.
- La publicación lleva su fecha como `PublishedDate` (estación como índice, 0 = primavera): `Presentation` no puede nombrar `Simulation.Time.Season` y la lista permitida del test de arquitectura estaba fuera del reclamo.
- Solo se interpola desde el paso inmediatamente anterior y sin fusión; en cualquier otro caso se da la fecha de la publicación actual.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: StepInterpolation, CalendarPhase, PublishedDate, StepPublication, PublicationPool, PublisherRegistry, CalendarInterpolationTests
1. La estación viaja como `int` y no como un tipo con nombre — Consecuencia: el consumidor puede confundir el índice — Propuesta: deuda (disparador: ciclo de luz; permitir el enum `Season` en el test de arquitectura o darle uno en `Publication`).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md; production/stories/publicacion-a-la-vista/historia-002-conjunto-de-buferes-y-fusion.md; épica bucle-y-hash (calendario)
- Desbloquea: ciclo de luz (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
