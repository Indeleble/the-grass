# Historia 007: `lifecycle.daily` como proceso, con su cadena diaria

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r33-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (aprobada), reglas 10 (muerte por riesgo), parejas, concepción y nacimiento; C17 (los sorteados quedan fuera del resto del día)
**Requisitos**: TR-ciclo-005
**ADR**: ADR-0029 (aprobado), D4 y D10 historia 7; ADR-0002 (aprobado), D4 y D5
**Resumen del ADR**: `lifecycle.daily` es un `IStepProcess` de cierre del día que encadena muerte por riesgo → parejas → concepción → nacimiento; los sorteados para morir quedan fuera del resto del día. `ISettlerAgeSource` tiene implementación real sobre la tabla de colonos y el calendario (D7).
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: C4; TD-232, TD-266, TD-269, TD-273
**Comprobado en el código (2026-12-12)**: `LifecycleDailyProcess.Run(long completedSteps, ICommandSink)` devuelve los sorteados y no es `IStepProcess` (`LifecycleDailyProcess.cs:29-58`); su descriptor declara `after: ["attributes.daily"]`. `PartnerFormation.Run(long, IReadOnlyList<SettlerId>)`, `ConceptionStep.Run(long, IReadOnlyList<SettlerId>)` y `BirthEmitter.Run(long, IReadOnlyList<SettlerId>, ICommandSink)` existen sueltos. `StepContext` trae `CompletedSteps` y `ClosesDay`, pero no la cola: el sumidero llega por constructor. `ISettlerAgeSource` solo tiene dobles.

## Criterios de aceptación
- [x] CA-MON007-1: `lifecycle.daily` implementa `IStepProcess` con el descriptor actual (cierre del día, después de `attributes.daily`) y pasa a las cuatro piezas `context.CompletedSteps` (pasos terminados, no el índice del paso: TD-232). — `Descriptor_IsThatOfLifecycleDaily`, `Run_GivesTheFourPartsTheStepsFinished`
- [x] CA-MON007-2: GIVEN colonos con riesgo de muerte, una pareja posible y un embarazo a término THEN en un cierre de día se emiten, en este orden, los `lifecycle.die`, se forman parejas, se sortean concepciones y se emiten los `lifecycle.give_birth`; ningún sorteado para morir forma pareja, concibe ni da a luz ese día. — `Run_ADayCloseWithRiskACoupleAndATermPregnancy_ChainsDeathsPairsConceptionsAndBirths`
- [x] CA-MON007-3: el primer día parcial (inicio que no es medianoche) da la misma parte de día y edades que la especificación (caso 15). — `Run_TheFirstPartialDay_CountsOnlyItsPart` (y los de `ClosingDay` en `DailyDeathRollTests`)
- [x] CA-MON007-4: `SettlerAges` (implementación real de `ISettlerAgeSource`) da la edad de cada colono desde su ficha y el calendario; coincide con `SettlerAge` en los casos de los tests de ciclo de vida. — `SettlerAgesTests`
- [x] CA-MON007-5: con un `SimulationStep` que registra un `attributes.daily` de prueba y este proceso, `ProcessSchedule` acepta el orden. — `Schedule_WithAttributesDaily_RunsItBeforeLifecycle`
- [x] Determinismo: misma semilla y mismos colonos, mismo hash tras 30 días con dos órdenes de alta distintos. — `ThirtyDays_WithTheSamePeopleEnteredInAnotherOrder_GiveTheSameHash` (ver Decisiones)

## Notas de implementación
- La adaptación vive en el propio `LifecycleDailyProcess` o en un adaptador junto a él; las cuatro piezas no cambian su lógica.
- El registro de `GiveBirthCommand` y su manejador en la raíz es de 010a (TD-273 queda resuelta allí).

## Fuera de alcance
- `attributes.daily` neutro (009). Registro en la raíz (010a). Fundadores (ADR-0024).

## Archivos
- src/Simulation/Settlers/Lifecycle/LifecycleDailyProcess.cs
- src/Simulation/Settlers/Lifecycle/SettlerAges.cs (nuevo)
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDailyProcessTests.cs (nuevo; los de muerte por riesgo siguen en `DailyDeathRollTests.cs`)
- tests/Simulation.Tests/Settlers/Lifecycle/SettlerAgesTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~LifecycleDailyProcessTests|FullyQualifiedName~SettlerAgesTests"` con solo las firmas:
```
System.NotImplementedException : The method or operation is not implemented.
   at ...LifecycleDailyChain.get_Descriptor()
System.NotImplementedException : ...LifecycleDailyProcess ...PartnerFormation ... RecordingSink
   at ...LifecycleDailyChain.Run(StepContext& context)
Con error: 12, Superado: 0, Total: 12
```

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 6905 pasan, 1 omitido, 0 fallan; Presentation 1119 pasan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK (una sola batería para 007 y 008a). Soak: no ejecutado, sin línea base hasta 017 (desviación anotada).

## Decisiones
- El proceso es `LifecycleDailyChain`, un adaptador en `LifecycleDailyProcess.cs` (lo admiten las notas); las cuatro piezas no cambian.
- `SettlerAges` lee los pasos terminados por un `Func<long>`; la raíz (010a) le pasa `() => step.StepCount`.
- `[PREGUNTA: aplicada la recomendada]` «Dos órdenes de alta»: el id de un colono es su orden de alta, así que dar de alta los colonos en otro orden produce otros colonos. El test invierte el orden de alta de parejas, gestaciones, riesgos y procesos, con los mismos ids.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `LifecycleDailyProcess.cs`, `SettlerAges.cs` y sus tests
1. `LifecycleDailyProcess` es ya solo la parte de muertes y el proceso de la fase es `LifecycleDailyChain` — Consecuencia: quien monte la raíz puede confundirlos al leer — Propuesta: deuda (renombrar a `DailyDeaths`; disparador: 010a).

## Dependencias
- Depende de: 006.
- Desbloquea: 008b, 010a.
- En paralelo con: 004, 008a, 015.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
