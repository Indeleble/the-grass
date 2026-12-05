# Historia 027: Deuda del calendario

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-bucle-027
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), calendario
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`
**Requisitos**: TR-determinismo-001
**ADR**: ADR-0002 (estado: aprobado); ADR-0004 (estado: aprobado)
**Resumen del ADR**: el calendario deriva la fecha del número de paso con fracciones exactas.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún resultado cambia para entradas válidas.
- Prohibido: valores de diseño en el código.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] TD-024: `Calendar` rechaza un `startSecondOfDay` negativo, fuera del día o que no sea múltiplo del paso.
- [ ] TD-047: el test comprueba que cada año difiere exactamente 1461/4 días naturales.
- [ ] TD-049: los factores se calculan una vez y no en cada llamada, midiendo antes y después.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).
- La validación de los datos de tiempo sigue en la historia 004.

## Fuera de alcance
- Historias 004 y 009.

## Archivos
- src/Simulation/Time/Calendar.cs
- src/Simulation/Time/NaturalDays.cs
- tests/Simulation.Tests/Time/CalendarTests.cs
- tests/Simulation.Tests/Time/NaturalDaysTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CalendarTests|FullyQualifiedName~NaturalDaysTests"`
- `StartSecond_OutsideTheDay_IsRejected` (7 casos) y `StartSecond_ThatIsNotAMultipleOfTheWorldStep_IsRejected` (4 casos):
  ```
  Assert.Throws() Failure: No exception was thrown
  Expected: typeof(System.ArgumentOutOfRangeException)
  Con error: 11, Superado: 54, Total: 65
  ```
- `StartSecond_AtTheLimitsOfTheDay_IsAccepted` y `EveryYear_AddsExactly1461Quarters_AndTheyMatchTheValueAtOnce` (TD-047) pasan ya: fijan un comportamiento que existe.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-003-dias-naturales-y-factor.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
