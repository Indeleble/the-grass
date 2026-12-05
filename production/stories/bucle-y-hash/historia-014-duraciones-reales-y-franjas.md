# Historia 014: Duraciones reales: franjas, velocidades y pasos por segundo

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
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
- [ ] CA-10 y CA-51: duración de cada franja a 1x con 600 s por día (suma 600 ± 0,01) y asignación [inicio, fin) de cada paso.
- [ ] CA-11 y CA-55: sin franjas fuera de 1x; duración de hora, noche, día y año a 0,1x, 0,25x, 5x y 50x.
- [ ] CA-12 y CA-26: duración de 0 días, un día y un año; `pasos_por_s` de cada franja y velocidad, y 2.400 y 660,2 en los casos extremos (± 0,1 %).
- [ ] Tipo de valor: decimales como exactos en milésimas (`Ratio`), sin coma flotante en las comparaciones; una velocidad ≤ 0 → `ArgumentOutOfRangeException`.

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

*Si `Presentation` ya existe (lo crea la primera historia que la use), sobran el proyecto y la solución.*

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md
- Condición previa (permiso del usuario, **concedido el 2026-12-05**): crear los proyectos `src/Presentation` y `tests/Presentation.Tests` y añadirlos a `TheGrass.sln`. El proyecto de tests usa los mismos paquetes y versiones que `tests/Simulation.Tests`.
- Desbloquea: historias 015 y 016 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
