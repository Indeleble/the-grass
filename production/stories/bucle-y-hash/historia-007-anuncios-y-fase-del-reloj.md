# Historia 007: Anuncios de calendario y fase del reloj y del clima

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/cadena-bucle
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23, CA-23c, CA-23i, CA-46 (primer anuncio)
**Requisitos**: TR-tiempo-012
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D2
**Resumen del ADR**: el paso que termina a las 24:00 anuncia día, estación y año en la fase 3; el reloj avanza en la fase 5, donde clima cambia.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: fases fijas; clima es lo único que cambia en la fase 5.
- Prohibido: partir un paso.
- Límite: cierre del día ≤ 50 ms de simulación (con los sistemas reales).

## Criterios de aceptación
- [x] CA-23: al cerrar los días 5 y 15 de primavera y 15 de invierno se anuncia solo día; día y estación; día, estación y año, en ese orden y una vez. — `Run_StepThatClosesADay_AnnouncesItsChangesInOrderAndOnce`
- [x] CA-23c: contenido de los anuncios al cerrar el año 3 y fecha antes y después de la fase 5. — `Run_LastDayOfAYear_AnnouncesTheDateBeingClosed`, `Run_LastDayOfAYear_AnnouncesTheOutgoingAndIncomingSeasonAndYear`, `Run_Subscribers_ReadTheDateOfTheDayBeingClosed`, `Run_AfterTheStepThatClosesTheYear_TheDateIsTheFirstMidnightOfTheNext`
- [x] CA-23i: un doble de clima en la fase 5 cambia solo en el paso que cierra el día; las fases 1 a 4 leen el tiempo del día que se cierra y la 6 el del siguiente. — `Run_ClimateOverADay_ChangesOnlyOnTheStepThatClosesIt`, `Run_Climate_IsReadByPhasesOneToFourOfTheClosedDayAndPhaseSixOfTheNext`
- [x] CA-46 (anuncio): con `hora_inicio_h` = 6 y 9 el primer cambio de día llega tras 1.080 y 900 pasos con la fecha cerrada año 1, primavera, día 1. — `Run_NewGame_FirstAnnouncesTheDayChangeAtItsFirstMidnight`

## Notas de implementación
- `DayAnnouncement` lleva la fecha completa del día que se cierra y los días naturales sumados como `Ratio`; los de estación y año, la saliente y la entrante.
- `default(DayAnnouncement)` no se publica nunca: en pasos sin cierre el contexto lleva `null`.

## Fuera de alcance
- Historia 009: pasos diarios. El asentamiento (CA-03, CA-04b) es de estado-de-la-partida.

## Archivos
- src/Simulation/Loop/DayAnnouncement.cs
- src/Simulation/Loop/SimulationStep.cs
- src/Simulation/Loop/IClockAndClimatePhase.cs
- tests/Simulation.Tests/Loop/AnnouncementTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con el esqueleto (sin anuncio en el contexto, sin llamar al clima y `Changes` vacío), 16 de 23 casos de `AnnouncementTests` en rojo. Los 7 que pasaban son negativos (sin anuncio en fases 1 y 2 y en un paso sin cierre, controles del clima registrado como proceso) y lecturas de la fecha que ya daba la 006.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` 4313 (Simulation) + 605 (Presentation), sin fallos; `dotnet format --verify-no-changes` limpio.
**Desviaciones**: /soak-test aplazado (no existe SimCli). Se trabaja con el manifiesto vigente (2026-12-08b), no con el 2026-12-03c de la cabecera. Dos archivos más que los previstos: `StepContext.cs` (lleva el anuncio) y `Time/Calendar.cs` (pasos por día). `Partitions` del `StepContext` de ADR-0002 sigue sin añadirse.
**Decisiones de implementación**:
- Decidido (2026-12-10): la fase 5 tiene dos vías: el hueco `IClockAndClimatePhase` para clima (propiedad `Climate` del paso) y los procesos declarados en `ClockAndClimate`, que la 006 y ADR-0002 D4 admiten y se mantienen.
- El anuncio va en el contexto desde la fase 3 hasta el final del paso. El de estación y el de año son partes opcionales de `DayAnnouncement`, y `Changes` da el orden de entrega (día, estación, año) para la historia 008.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-003-dias-naturales-y-factor.md; historia-006-fases-del-paso.md
- Desbloquea: historias 008 y 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [ ] /revisar-codigo aprobado. (No ejecutada: autorrevisión.)

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión, sin subagentes) · Archivos: `DayAnnouncement.cs`, `IClockAndClimatePhase.cs`, `SimulationStep.cs`, `StepContext.cs`, `Calendar.cs`, `AnnouncementTests.cs`
1. Un proceso declarado en la fase `ClockAndClimate` puede escribir estado, y el manifiesto dice que clima es lo único que cambia en la fase 5 — Consecuencia: otro sistema podría cambiar ahí sin que nada lo avise — Propuesta: deuda (disparador: primer proceso declarado en `ClockAndClimate`, o la historia de clima, que decide si queda una sola vía). Anotada como TD-309.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli, aceptada por el usuario); sin `/revisar-codigo`, solo autorrevisión sin contexto limpio (aceptada); manifiesto de la cabecera (2026-12-03c) anterior al vigente; dos archivos más que los previstos (`StepContext.cs`, `Time/Calendar.cs`) · **Evidencias**: `tests/Simulation.Tests/Loop/AnnouncementTests.cs`; al cerrar, build sin avisos, format limpio y 4492 (Simulation) + 605 (Presentation) tests en verde
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Se mantienen las dos vías de la fase 5: `IClockAndClimatePhase` y los procesos declarados en `ClockAndClimate` (`SimulationStep.cs`) · se queda, 2026-12-10
- El anuncio de día, estación y año va en el contexto desde la fase 3 hasta el final del paso, en ese orden de entrega (`DayAnnouncement.cs`) · se queda, 2026-12-10
