# Historia 018: Las necesidades de un mod no matan mal ni tumban la partida

> **Épica**: necesidades · **Estado**: En curso · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A5 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-283, TD-284, TD-301.
> **Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada), reglas 18 y 19 · **ADR**: ADR-0007 (aprobado)
> **Hash**: los datos base no cambian; ni el hash ni el contenido deben moverse. Nada visible.

## Defectos comprobados en el código
- `src/Content/NeedsRules.cs:54` solo exige las horas si `lethal` es true; `NeedsTyping.cs:68` las lee siempre: con `lethal: false` y `lethal_exhausted_h` la necesidad mata.
- `DeprivationDeath.cs:120-126` (`CauseOf`) lanza al construir la partida si una necesidad letal no es `water`, `food` ni `warmth`; el validador la admite.
- `ExhaustedRest.cs:19` y `NeedsStepProcess.cs:23` usan `First(...)` sobre la fuente `activity`: sin necesidad de sueño, la partida no arranca.

## Criterios de aceptación
- [ ] CA-H018-1: una necesidad con `lethal: false` y `lethal_exhausted_h` carga con `LethalExhaustedHours` nulo y nadie muere por ella. Hoy falla: el valor no es nulo.
- [ ] CA-H018-2: una necesidad `lethal: true` cuyo ID no tiene causa de muerte da un error de contenido con su línea y el ID, también si es de tipo `condition` (`NeedErrors` sale antes para ellas, `NeedsRules.cs:36-39`). Hoy falla: la carga no da ningún error.
- [ ] CA-H018-3: con datos sin necesidad de fuente `activity`, `ExhaustedRest` y el proceso de necesidades se construyen y dan un paso sin descanso forzado. Hoy falla: `InvalidOperationException`.
- [ ] CA-H018-4: con los datos base, `data_hash` y el punto del día 1 12:00 no cambian.

## [PREGUNTA: aplicada la recomendada]
- TD-283: se ignoran las horas (así un mod desactiva la letalidad parcheando solo `lethal`), en vez de rechazar el dato.
- TD-284: se rechaza en la carga, en vez de añadir una causa de muerte genérica (ampliaría el conjunto cerrado de ciclo de vida).

## Archivos (5, recontados)
`src/Content/NeedsTyping.cs`, `src/Content/NeedsRules.cs`, `src/Simulation/Settlers/Needs/DeprivationDeath.cs`, `ExhaustedRest.cs`, `NeedsStepProcess.cs`. `NeedsDefinition.cs` (citado por el triaje) no hace falta.

## Dependencias
Ninguna. La tanda A6 toca `NeedsRules.cs`: va después.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NeedsDefinitionTests|FullyQualifiedName~NeedsStepProcessTests" -m:1`): 5 fallan, 47 pasan.
- `Load_ANeedThatIsNotLethalButHasLethalHours_HasNoneAndKillsNobody`: `Assert.Null() Failure … Actual: Ratio { Numerator = 192 }`
- `Load_ALethalNeedWithoutACauseOfDeath_IsRejectedWithItsLineAndId` (rest, shelter): `Assert.Throws() Failure: No exception was thrown`
- `Run_WithoutANeedServedByAnActivity_StepsWithoutAForcedRest` e `Import_ARestingSettlerIntoDataWithoutSleep_DoesNotHoldIt`: `InvalidOperationException: Sequence contains no matching element` (`ExhaustedRest.cs:19`)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (mismo hash).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
