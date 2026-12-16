# Historia 012: Caudal de entrada y pico de crecida

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r62-hidrologia
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 2 y 3, F1
**Pruebas**: `pruebas.md` (en borrador), CA-03a, CA-03b, CA-03c, CA-05a, CA-05b, CA-05c, CA-30
**Requisitos**: TR-agua-007
**ADR**: ADR-0005 — Azar determinista (aprobado); ADR-0004 (aprobado)
**Resumen del ADR**: azar por clave con un propósito registrado; volúmenes en enteros con acumulador.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: propósito de azar propio; aritmética `checked`.
- Prohibido: sortear el tipo de año (es de clima).
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-03a a CA-03c: con un doble de clima, el factor del año se aplica como dice F1, y hidrología no avanza ningún azar al cambiar de año. — `TakeStep_ClimatePublishesNormalThenDry_…`, `TakeStep_WhateverTheYearType_…`, `TakeStep_DryYear_…`, `TakeStep_WetYearOutsideThePeak_…`
- [x] CA-05a: exactamente `dias_pico_crecida` días seguidos, nunca el día 1, los mismos con la misma semilla; 100 semillas con 14 de 15 empiezan el día 2. — `Includes_ASpring_…`, `Includes_PeakOfFourteenDaysOfFifteen_…`, `Includes_ManySeedsAndYears_…`, `Includes_OutsideSpring_…`
- [x] CA-05b y CA-05c: valores del ejemplo; el pico no lleva `factor_calendario`. — `TakeStep_WetPeakDayWithoutCalendarFactor_…`, `TakeStep_PeakDayWithCalendarFactor_…`
- [x] CA-30: 15.778,8 m³ por día de juego con factor 6,0875 (en unidades de 0,1 L, sin perder el resto). — `TakeStep_ASummerDay_…`, `TakeStep_FlowBelowOneUnitPerStep_…`, `Restore_…`

## Notas de implementación
- `IYearTypeSource` (normal, seco, húmedo) es el contrato con clima. El propósito de azar del inicio del pico es `hydrology.flood_peak_day`. `[PREGUNTA: aplicada la recomendada]`
- El propósito se declara en `HydrologyRollPurposes.TextIds` (precedente: `LifecycleRollPurposes`); quien lo entrega al registro de la partida es la raíz (ADR-0029; montaje 018).

## Fuera de alcance
- 013: meter el volumen en las celdas de entrada.

## Archivos
- src/Simulation/Water/RiverInflow.cs
- src/Simulation/Water/FloodPeak.cs
- src/Simulation/Water/IYearTypeSource.cs
- src/Simulation/Water/HydrologyRollPurposes.cs
- tests/Simulation.Tests/Water/RiverInflowTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RiverInflowTests"`, con solo las firmas. Fallan los tests de `RiverInflowTests`, todos por `System.NotImplementedException : The method or operation is not implemented.` en `HydrologyRollPurposes.get_TextIds()` (por ejemplo `TakeStep_DryYear_HalvesEverySeasonAndStopsSummer`, `Includes_PeakOfFourteenDaysOfFifteen_AlwaysStartsOnTheSecondDay`, `TakeStep_ASummerDay_LetsInTheWholeVolume`).
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios. `RiverInflowTests`: 30 de 30. `dotnet test TheGrass.sln` entero: Presentation 1118 de 1119 y Simulation 7339 de 7340; los dos fallos son de presupuesto de tiempo, ajenos a esta historia (`PatternValidatorTests.ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage` y `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget`, 35 s; decisión D28), y los dos pasan al repetirlos aislados. Sin soak (regla de cierre hasta que se indique).

## Desviaciones y decisiones propias
- La versión del manifiesto pasa de 2026-12-08b a 2026-12-12b: sus cambios no tocan esta historia.
- `[PREGUNTA: aplicada la recomendada]` El contrato con clima es `IYearTypeSource.CurrentYearType`, con `YearType { Normal, Dry, Wet }` declarado junto a él (`IYearTypeSource.cs`).
- `[PREGUNTA: aplicada la recomendada]` El pico se sortea por año (palabra A de la clave = año), uniforme entre el día 2 y el último en que cabe entero (`FloodPeak.cs`).
- El caudal se entrega por paso de mundo (F0), en 0,1 L, con un solo resto para todas las estaciones y tipos de año (`RiverInflow.cs`). `factor_calendario` entra con la duración del paso en `RiverClock`.
- Falta declarar `HydrologyRollPurposes.TextIds` en el registro de la partida (`GameSession`, fuera de las rutas de esta sesión): lo hace la raíz (ADR-0029).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: RiverInflow.cs, FloodPeak.cs, IYearTypeSource.cs, HydrologyRollPurposes.cs
1. `RiverInflow.Remainder` es estado del agua y aún no lo guarda ni lo entra en el hash ningún sistema; la historia 016 no lo nombra — Consecuencia: al cargar una partida el caudal se desviaría en menos de 0,1 L por paso y el hash no coincidiría — Propuesta: deuda (disparador: historias 013/016, al conectar `RiverInflow` al paso del agua: `Remainder` al guardado y al hash, con `Restore`).

## Dependencias
- Depende de: production/stories/hidrologia/historia-011-datos-de-hidrologia.md; production/stories/azar-determinista/historia-002-azar-por-clave.md; production/stories/azar-determinista/historia-005-registro-de-propositos.md
- Desbloquea: historias 013 y 028 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (con sugerencias).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
