# Historia 018: Las necesidades de un mod no matan mal ni tumban la partida

> **Épica**: necesidades · **Estado**: Implementada · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A5 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-283, TD-284, TD-301.
> **Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada), reglas 18 y 19 · **ADR**: ADR-0007 (aprobado)
> **Hash**: los datos base no cambian; ni el hash ni el contenido deben moverse. Nada visible.

## Defectos comprobados en el código
- `src/Content/NeedsRules.cs:54` solo exige las horas si `lethal` es true; `NeedsTyping.cs:68` las lee siempre: con `lethal: false` y `lethal_exhausted_h` la necesidad mata.
- `DeprivationDeath.cs:120-126` (`CauseOf`) lanza al construir la partida si una necesidad letal no es `water`, `food` ni `warmth`; el validador la admite.
- `ExhaustedRest.cs:19` y `NeedsStepProcess.cs:23` usan `First(...)` sobre la fuente `activity`: sin necesidad de sueño, la partida no arranca.

## Criterios de aceptación
- [x] CA-H018-1: una necesidad con `lethal: false` y `lethal_exhausted_h` carga con `LethalExhaustedHours` nulo y nadie muere por ella. Hoy falla: el valor no es nulo.
- [x] CA-H018-2: una necesidad `lethal: true` cuyo ID no tiene causa de muerte da un error de contenido con su línea y el ID, también si es de tipo `condition` (`NeedErrors` sale antes para ellas, `NeedsRules.cs:36-39`). Hoy falla: la carga no da ningún error.
- [x] CA-H018-3: con datos sin necesidad de fuente `activity`, `ExhaustedRest` y el proceso de necesidades se construyen y dan un paso sin descanso forzado. Hoy falla: `InvalidOperationException`.
- [x] CA-H018-4: con los datos base, `data_hash` y el punto del día 1 12:00 no cambian.

## [PREGUNTA: aplicada la recomendada]
- TD-283: se ignoran las horas (así un mod desactiva la letalidad parcheando solo `lethal`), en vez de rechazar el dato.
- TD-284: se rechaza en la carga, en vez de añadir una causa de muerte genérica (ampliaría el conjunto cerrado de ciclo de vida).
- [PREGUNTA: aplicada la recomendada] Fuente `activity` (hallazgo 2 de la revisión previa): se rechaza en la carga cualquier actividad distinta de `sleep` y una segunda necesidad servida por una actividad, en vez de recuperar varias (hoy solo dormir recupera, y solo la primera declarada).

- [PREGUNTA: aplicada la recomendada] Hallazgo 3: una `condition` con cualquier fuente (no solo `activity`) se rechaza en la carga. La especificación (regla 1, líneas 61 y 62) solo da fuente a las necesidades con nivel, y con `resource_tag` la simulación podía tomarla por la del calor.

## Archivos (6, recontados)
`src/Content/NeedsScheduleRules.cs`, `src/Content/NeedsTyping.cs`, `src/Content/NeedsRules.cs`, `src/Simulation/Settlers/Needs/DeprivationDeath.cs`, `ExhaustedRest.cs`, `NeedsStepProcess.cs`. `NeedsDefinition.cs` (citado por el triaje) no hace falta.

## Dependencias
Ninguna. La tanda A6 toca `NeedsRules.cs`: va después.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NeedsDefinitionTests|FullyQualifiedName~NeedsStepProcessTests" -m:1`): 5 fallan, 47 pasan.
- `Load_ANeedThatIsNotLethalButHasLethalHours_HasNoneAndKillsNobody`: `Assert.Null() Failure … Actual: Ratio { Numerator = 192 }`
- `Load_ALethalNeedWithoutACauseOfDeath_IsRejectedWithItsLineAndId` (rest, shelter): `Assert.Throws() Failure: No exception was thrown`
- `Run_WithoutANeedServedByAnActivity_StepsWithoutAForcedRest` e `Import_ARestingSettlerIntoDataWithoutSleep_DoesNotHoldIt`: `InvalidOperationException: Sequence contains no matching element` (`ExhaustedRest.cs:19`)

**Fallo inicial, segunda parte** (2027-01-01, tras traer `main`; misma orden): 1 falla, 52 pasan.
- `Load_AConditionThatIsLethal_IsRejectedNamingTheNeed`: `Assert.Contains() Failure: Filter not matched in collection` (ningún error decía «cannot be lethal»)

**Verde final** (2027-01-01, código en `6f779c4f4`):
- Build sin warnings; `dotnet format --verify-no-changes` sin cambios en los archivos tocados.
- Rápidas (`Category!=Slow`): Presentation 4199 pasan; Simulation 12470 pasan, 1 omitida; 0 fallan.
- Lentas en Release (`Content`, `Session`, `SimCli`; `Settlers` no tiene): 452 pasan.
- SimCli con río, `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, `data_hash` `680997d75771…`: los de referencia. Sin soak: el hash no cambia.

**Arreglos de la revisión previa** (2027-01-01):
- **Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NeedsDefinitionTests" -m:1`): 2 fallan, 38 pasan. `Load_ANeedServedByAnActivityOtherThanSleep_IsRejectedWithItsLineAndId` y `Load_ASecondNeedServedBySleeping_IsRejectedWithItsLineAndId`: `Assert.Throws() Failure: No exception was thrown`.
- Quitados la rama inalcanzable de `ExhaustedRest.Import` y su test `Import_ARestingSettlerIntoDataWithoutSleep_DoesNotHoldIt` (citado arriba): `SavedNeedsRules` rechaza antes ese guardado.
- **Verde final**: rápidas, Presentation 4199 y Simulation 12471 pasan (1 omitida); lentas de `Content` en Release, 382 pasan; SimCli con río, semilla 1, 1 día: mismos hashes y `data_hash` de arriba.

**Hallazgo 3 del repaso** (2027-01-01):
- **Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NeedsDefinitionTests" -m:1`): 7 fallan, 40 pasan. `Load_AConditionWithASource_IsRejectedWithItsLineAndId`: `Expected: typeof(ContentLoadException) Actual: typeof(NullReferenceException)` (`NeedsScheduleRules.Sleep`), `No exception was thrown` (fuente de agua o de recurso) o `Not found: "no source"`. `Load_EveryCombinationOfKindAndSource_LoadsOrGivesContentErrors`: `Assert.Empty() Failure` (condiciones con fuente `activity`).
- **Verde final**: rápidas, Presentation 4199 y Simulation 12478 pasan (1 omitida); lentas de `Content` en Release, 382 pasan; SimCli con río, semilla 1, 1 día: mismos hashes y `data_hash` de arriba.

**Decisión propia**: una necesidad `condition` letal se rechaza aunque su ID tenga causa de muerte: no tiene nivel que agotar y nunca mataría. Amplía CA-H018-2.

## Revisión de código
Pendiente: revisión independiente previa a la integración.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (mismo hash).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
