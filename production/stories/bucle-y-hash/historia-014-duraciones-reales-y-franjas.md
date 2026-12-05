# Historia 014: Duraciones reales: franjas, velocidades y pasos por segundo

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-bucle-014
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 6 y 7; F1, F3, F4
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-10, CA-11, CA-12, CA-26 (y CA-51, CA-55)
**Requisitos**: TR-tiempo-015, TR-tiempo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D8, D9; ADR-0011 — Presentación sin Godot (estado: aprobado)
**Resumen del ADR**: el planificador de pasos es lógica de presentación sin Godot; `Simulation` no conoce velocidades.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0011 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna (Presentation)
**Reglas del manifiesto (Presentation)**:
- Obligatorio: lógica probada en `tests/Presentation.Tests`; tiempo inyectado.
- Prohibido: Godot, `Content`, `DateTime`, `Stopwatch`; valores de diseño en código.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-10 y CA-51: duración de cada franja a 1x con 600 s por día (suma 600 ± 0,01) y asignación [inicio, fin) de cada paso. — `SlotAtReferenceSpeed_LastsTheSumOfItsSteps`, `WholeDayAtReferenceSpeed_Lasts600Seconds`, `StepStart_BelongsToTheSlotThatHoldsIt`
- [x] CA-11 y CA-55: sin franjas fuera de 1x; duración de hora, noche, día y año a 0,1x, 0,25x, 5x y 50x. — `AwayFromReferenceSpeed_EveryHourLastsTheSame`, `AwayFromReferenceSpeed_TheNightHasNoSlotWeight`, `WholeDays_LastTheirShareOfTheDayDividedBySpeed`
- [x] CA-12 y CA-26: duración de 0 días, un día y un año; `pasos_por_s` de cada franja y velocidad, y 2.400 y 660,2 en los casos extremos (± 0,1 %). — `WholeDays_LastTheirShareOfTheDayDividedBySpeed`, `ProposedData_AsksForTheseStepsPerSecond`, `HundredfoldSpeedOnA60SecondDay_AsksFor2400StepsPerSecond`, `ShortestValidSlotAtReferenceSpeed_AsksFor660StepsPerSecond`
- [x] Tipo de valor: decimales como exactos en milésimas (`Ratio`), sin coma flotante en las comparaciones; una velocidad ≤ 0 → `ArgumentOutOfRangeException`. — `Durations_AreExactFractions`, `SpeedThatIsNotPositive_IsRejected`

## Notas de implementación
- Los datos llegan tipados (historia 015). `Ratio` de `Simulation`: `Presentation` puede referenciarlo.

## Fuera de alcance
- Historia 015: validación. Historia 016: estados.

## Archivos
- src/Presentation/Presentation.csproj
- src/Presentation/Time/StepTiming.cs
- src/Presentation/Time/DaySlots.cs
- TheGrass.sln
- tests/Presentation.Tests/Presentation.Tests.csproj
- tests/Presentation.Tests/Time/StepTimingTests.cs
- tests/Simulation.Tests/Arquitectura/ReferenciasProhibidasTests.cs
- tests/Simulation.Tests/Simulation.Tests.csproj

*Esta historia creó `Presentation` y `Presentation.Tests` (permiso del 2026-12-05). Los dos últimos archivos vienen de la sugerencia 1 de la revisión; el usuario permite los archivos de más (2026-12-05).*

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --logger "console;verbosity=minimal"`, con solo las firmas (`dotnet build`: 0 avisos). Fallan los 55 casos de `StepTimingTests` por la razón esperada, p. ej.:
```
[FAIL] StepTimingTests.AwayFromReferenceSpeed_TheNightHasNoSlotWeight(speed: "50", expected: "4")
  System.NotImplementedException : at StepTiming.RealSecondsPerStep(Int32 secondOfDay, Ratio speed)
[FAIL] StepTimingTests.ShortestValidSlotAtReferenceSpeed_AsksFor660StepsPerSecond
  System.NotImplementedException : at StepTiming.StepsPerRealSecond(Int32 secondOfDay, Ratio speed)
Con error:    55, Superado:     0, Omitido:     0, Total:    55 - TheGrass.Presentation.Tests.dll (net8.0)
```
**Verde final** (lo rellena /dev-story): `dotnet build` (0 avisos), `dotnet format TheGrass.sln --verify-no-changes` (sin cambios) y `dotnet test TheGrass.sln`:
```
Correctas! - Con error: 0, Superado:   55 - TheGrass.Presentation.Tests.dll
Correctas! - Con error: 0, Superado: 1679 - TheGrass.Simulation.Tests.dll
```
Sin soak: no cambia `Simulation`. Sin captura: no cambia lo visible.

**Test de arquitectura de `Presentation`** (tras la revisión, 2026-12-05): `ReferenciasProhibidasTests` comprueba que `Presentation` no referencia Godot, `Content`, `Game`, JsonSchema.Net ni un ECS.
- Fallo inicial: 1 de 42, `Ensamblado_NoReferenciaNadaProhibido("TheGrass.Presentation")`: `FileNotFoundException`, porque `Simulation.Tests` aún no referenciaba `Presentation`. Con la referencia: 42 de 42.
- Prueba negativa: con una referencia temporal de `Presentation` a `Content` (revertida, sin commit), el mismo caso falla con `Assert.Empty() Failure: ["TheGrass.Content"]`.
- Verde final: `dotnet build` (0 avisos), `dotnet format TheGrass.sln --verify-no-changes` (sin cambios) y `dotnet test TheGrass.sln`: 55 de `Presentation.Tests` y 1981 de `Simulation.Tests`, sin fallos.

## Desviaciones y decisiones
- `[PREGUNTA: aplicada la recomendada — mandan las cifras de F1 con el día de 600 s]`. CA-11 conserva las del día de 240 s (2 s por hora a 5x, 0,2 s a 50x, noche de 16 s). Los tests exigen 5 s, 0,5 s y 40 s (noche a 50x: 4 s). Proponer la corrección de CA-11 por `/propagate-design-change`; el caso límite 19 de la especificación (8,7 s y 16 s) está igual.
- El «reloj inyectado» de CA-10 es aquí la suma de las duraciones de los pasos; el planificador con `IRealTimeSource` no entra en esta historia.
- Las franjas se dan en segundos del día; una franja cuyo fin no es posterior a su inicio cruza la medianoche, y si coinciden cubre el día entero.
- La velocidad de referencia (1x) es una constante del código con su comentario (regla 7: es la referencia por definición).
- `StepTiming` y `DaySlots` solo rechazan la velocidad ≤ 0, los días negativos y un segundo fuera del día; el resto de los datos lo valida la historia 015.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md
- Condición previa (permiso del usuario, **concedido el 2026-12-05**): crear los proyectos `src/Presentation` y `tests/Presentation.Tests` y añadirlos a `TheGrass.sln`. El proyecto de tests usa los mismos paquetes y versiones que `tests/Simulation.Tests`.
- Desbloquea: historias 015 y 016 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: 8 archivos de código y tests, por encima de 6, permitidos por el usuario (2026-12-05); ninguna bloqueante · **Evidencias**: `StepTimingTests` (55) y `ReferenciasProhibidasTests`; soak N/A; captura N/A
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios. Sugerencia 1: aplicada aquí (el diff nuevo lo repasó esta sesión con los mismos criterios, sin cambios obligatorios); 2 y 3: las lleva la sesión principal; resto: descartadas. · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Mandan las cifras de F1 con el día de 600 s; CA-11 y el caso límite 19 se corrigen desde la principal (`StepTimingTests`) · se queda, 2026-12-05
- El «reloj inyectado» de CA-10 es la suma de las duraciones de los pasos; sin planificador (`StepTimingTests`) · se queda, 2026-12-05
- Franjas en segundos del día; cruzan la medianoche si el fin no es posterior al inicio y cubren el día si coinciden (`DaySlots.cs`) · se queda, 2026-12-05
- La velocidad de referencia (1x) es una constante del código (`StepTiming.cs`) · se queda, 2026-12-05
- Solo se rechazan velocidad ≤ 0, días negativos y segundo fuera del día; el resto lo valida la historia 015 (`StepTiming.cs`, `DaySlots.cs`) · se queda, 2026-12-05
