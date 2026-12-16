# Historia 014: Lluvia de la tormenta

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r73-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 4 y 5
**Pruebas**: `pruebas.md` (en borrador), CA-06a, CA-07a, CA-07b, CA-46
**Requisitos**: TR-agua-007
**ADR**: ADR-0023 — Microclima (aprobado), D7; ADR-0001 D6, D8
**Resumen del ADR**: la lluvia del paso es la diferencia entre fracciones acumuladas aplicadas a la lámina total, en enteros.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `IRainSource` puro; clima nunca escribe la entrada del agua.
- Prohibido: lámina × fracción en `double`; entregar una tormenta de otro día.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-46: con un doble de clima (lámina L, duración D, inicio k0), los pasos k0 a k0 + D − 1 reciben las diferencias de fracción, la suma es L exacta y fuera no llueve. — `StormSteps_GetTheDifferencesOfTheCumulativeFraction`, `Rain_FallsOnTheOneClimateRegionAndNothingOutsideAStorm`
- [x] CA-07b: tormenta de 20 mm en 1, 2 y 3 h: total exacto y nunca en un solo paso. — `Storm_IsSpreadOverItsDurationAndAddsUpExactly`
- [x] CA-06a: la lluvia total de la estación es la del doble (80, 48 y 112 mm). — `Season_GetsTheRainOfItsStormsOnTheirDaysOnly`
- [x] CA-07a (parte de superficie): en roca, lo que llega a la rambla es la lluvia sobre la ladera. — `RockSlope_SendsItsRainToTheGully`

## Notas de implementación
- `IRainSource.TryGetStormStep` devuelve L en la unidad mínima, F(j − 1) y F(j) en Q16 y la marca de primer paso (agua-nucleo §2). El doble es del test: `mundo/clima` no está implementado.
- La parte de infiltración de CA-07a la cubre la historia 018.

## Fuera de alcance
- 018: infiltración de la tormenta.

## Archivos
- src/Simulation/Water/IRainSource.cs
- src/Simulation/Water/StormRain.cs
- src/Simulation/Water/WaterStepInput.cs
- tests/Simulation.Tests/Water/StormRainTests.cs
- src/Simulation/Water/WaterSources.cs (la lluvia entra tras las extracciones y activa todos los trozos)
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/FaceMoves.cs (refactor: movimiento por caras, nota de la historia 007)
- tests/Simulation.Tests/Water/WaterTestValley.cs, CpuWaterSolverFlowTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StormRainTests|FullyQualifiedName~InputsOfLaterStories"` → 12 fallan, 1 pasa (13):
- `StormRainTests` (CA-46, CA-06a, CA-07b, región): `System.NotImplementedException` en `StormRain.At`.
- `Rain_OnADryMap_WetsEveryCell`, `RainOfAStep_IsNotServedToAWithdrawalOfThatStep`: `NotSupportedException : The twin does not take rain yet.`
- `NegativeRain_IsRejected`: `Assert.Throws() Failure: No exception was thrown`.
- Pasa `InputsOfLaterStories_AreNotSilentlyIgnored` (ahora con la región 1): hoy el gemelo rechaza cualquier lluvia.
**Verde final** (lo rellena /dev-story): `dotnet build` (0 warnings), `dotnet format TheGrass.sln --verify-no-changes` y `dotnet test TheGrass.sln`: Presentation 1119/1119, Simulation 7490/7490. Sin /soak-test (pendiente).

Segundo rojo, ya con la implementación a medias (commit `f5356bc4`): `Rain_AfterADryStep_ReachesTheSkippedChunksAndRunsDownThem` falló con `Assert.True() Failure` porque la lluvia no reactivaba los trozos secos.

## Decisiones propias
- La lluvia de la región 0 cae en todas las celdas (un solo clima regional); el gemelo rechaza otras regiones.
- `StormRain` no da entrada en un paso cuya diferencia es 0.
- El parámetro de `TryGetStormStep` es `worldStep`, no `step` (CA1716).
- La lluvia negativa se rechaza en `WaterStepInput`.
- `InputsOfLaterStories_AreNotSilentlyIgnored` usa ahora la región 1, porque la 0 ya se admite.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: IRainSource, StormRain, WaterStepInput, WaterSources, CpuWaterSolver, FaceMoves (la hizo la misma sesión)
1. El resumen del paso no informa de la lluvia caída (sí de la entrada del río) — Consecuencia: el saldo de agua tendría que recalcularla fuera del solver — Propuesta: deuda (disparador: historia 036).
2. Nadie llama aún a `StormRain.At` al componer la entrada del paso (`agua.entradas`) — Consecuencia: en partida no llueve hasta que se cablee — Propuesta: deuda (disparador: historia 015).

## Dependencias
- Depende de: production/stories/hidrologia/historia-006-entradas-y-extracciones.md
- Desbloquea: historia 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
