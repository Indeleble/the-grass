# Historia 012: Muerte por privación y lectura para ciclo de vida

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-necesidades-012
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), regla 19, casos 10 y D4/D7; `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md`, reglas 8 y 9 (causas de privación)
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-34, CA-35, CA-36, CA-45 y CA-92; `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-99 (muerte con la causa de cada necesidad)
**Requisitos**: TR-nec-001, TR-ciclo-007
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0002 — Bucle, fases, orden y hash (estado: aprobado)
**Resumen del ADR**: la muerte es el comando `lifecycle.die` con causa, aplicado en la fase 1; los sistemas no matan directamente; las muertes van antes que los nacimientos (etapa `Births`, comandos 016).
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: las horas de agotamiento se cuentan en pasos enteros; el comando se emite a las 72 h de agua o 192 h de comida o calor (más de, D7); la causa es `water_deprivation`, `food_deprivation` o `heat_deprivation`.
- Prohibido: matar sin comando; horas letales hardcodeadas; que el descanso mate (`letal` = no).
- Límite: O(colonos agotados) por paso.

## Criterios de aceptación
- [x] CA-34: GIVEN un adulto con agua 0 desde el inicio del paso 1 WHEN pasan 4.320 pasos (72 h) THEN no hay comando; en el 4.321 se emite la muerte por privación con la necesidad `agua`. — `Run_WaterExhaustedFromTheFirstStep_SendsTheDeathAtStep4321`
- [x] CA-35: GIVEN comida 0 durante 11.520 pasos (192 h) THEN no hay comando; en el 11.521 sí; con descanso 0 durante 500 h no se emite ninguno. — `Run_FoodExhausted_SendsTheDeathAtStep11521`, `Run_RestExhaustedFiveHundredHours_SendsNothing`
- [x] CA-36: GIVEN agua 0 durante 2.400 pasos que bebe y sale de Agotada WHEN vuelve a 0 THEN el contador empieza en 0 y el comando llega 4.321 pasos después de volver a 0. — `Run_WaterExhaustedDrunkAndExhaustedAgain_CountsFromZero`
- [x] CA-45 y CA-92: GIVEN calor 0 en un colono con plaza o al raso sin leña THEN el comando se emite 4.320 pasos después de llegar a 0 (paso 6.229, o 5.273 al raso); las horas letales no se escalan con `k`. — `Run_WarmthWornOutWithoutWood_SendsTheDeath4320StepsLater`, `Run_StepsOfTwoMinutes_SendTheDeathAfterTheSameHours`
- [ ] **(parcial)** CA-99 de ciclo de vida: GIVEN un colono de 20 años que supera las horas letales de agua, comida o calor WHEN se aplica la muerte THEN muere con la causa de esa necesidad; y GIVEN un mod que emite `morir` sobre un colono de 20 años THEN muere con la causa del mod. — Parte de privación cubierta (`Die_ASettlerOfTwentyPastTheLethalHours_DiesWithTheCauseOfThatNeed`); la parte del mod espera a ciclo de vida 011: `lifecycle.die` admite hoy solo sistemas y cuatro causas fijas.
- [x] Este sistema implementa `IHealthInputs.IsInDeprivation` para el sorteo de ciclo de vida. Cuenta toda necesidad con nivel, descanso incluido (F2 de ciclo de vida, aprobada), no solo agua, comida y calor. — `IsInDeprivation_ANeedAtALevel_AnswersForDeprivedOrExhausted`
- [x] Determinismo: el contador es entero y la causa no depende del orden. — `Run_SettlersInEitherOrder_LeaveTheSameDeathsAndHash`, `Run_TwoNeedsDueAtTheSameStep_SendsOneDeathForTheOneDeclaredFirst`
- [x] Rendimiento: O(agotados) por paso. — Por construcción: solo los agotados tienen filas (`Hash_ASettlerThatLeftExhaustion_EqualsThatOfAnEmptyCounter`); sin medición.

## Notas de implementación
- El comando de muerte es el de ciclo de vida (`DieCommand`); las horas letales son datos de este sistema (`letal` por necesidad).
- La 026 de ciclo de vida solo se cierra con esta historia.
Todo valor nuevo va a `data/` (`needs.jsonc` → `lethal_hours` por necesidad).

## Fuera de alcance
- Historia 013: los avisos de carencia. Historia 014: efectos del nacimiento sobre los niveles.

## Archivos
- src/Simulation/Settlers/Needs/DeprivationDeath.cs
- src/Simulation/Settlers/Needs/HealthInputs.cs
- tests/Simulation.Tests/Settlers/Needs/DeprivationDeathTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~DeprivationDeathTests`, con los esqueletos de `DeprivationDeath` y `HealthInputs`: fallan los tests nuevos.
```
System.NotImplementedException : The method or operation is not implemented.
   at ...DeprivationDeath.Run(SettlerId settler, ReadOnlySpan`1 levels, ICommandSink commands)
Run_WaterExhaustedFromTheFirstStep_SendsTheDeathAtStep4321 [FAIL]
New_ALethalNeedWithoutACauseOfDeath_Throws: Assert.Throws() Failure: No exception was thrown
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 4.181 de simulación y 605 de presentación pasan, 0 fallan (las mediciones de rendimiento se omiten); build sin warnings; `dotnet format --verify-no-changes` limpio.

**Soak**: aplazado, no existe SimCli (desviación aceptada por el usuario).

## Desviaciones y decisiones
- `IsInDeprivation` incluye el descanso: F2 de ciclo de vida (aprobada) y la interfaz `IHealthInputs` dicen «toda necesidad con nivel»; el criterio de esta historia decía agua, comida o calor. Decidido (2026-12-10): se sigue la especificación aprobada.
- Dos necesidades que vencen en el mismo paso emiten una sola muerte, con la declarada primero. Decidido (2026-12-10).
- Una necesidad letal sin causa de muerte (de un mod) da error al construir `DeprivationDeath`. Decidido (2026-12-10).
- `HealthInputs` lee niveles y salud efectiva de dos puertos nuevos (`INeedLevelSource`, `IEffectiveHealthSource`), sin implementación todavía; el riesgo extra es 0.
- Nada llama aún a `DeprivationDeath.Run` ni lo suscribe a las muertes: no existe el proceso de necesidades de la fase 2.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión en línea de la misma sesión que implementó, sin contexto limpio) · Archivos: `DeprivationDeath.cs`, `HealthInputs.cs`, `DeprivationDeathTests.cs`
1. El validador admite `lethal: false` con `lethal_exhausted_h`, y `NeedDefinition` no guarda `lethal` — Consecuencia: un mod así mataría con esa necesidad (los datos base no) — Propuesta: deuda (disparador: próximo cambio de `NeedsDefinitionValidator.cs`).
2. Las causas de muerte son un conjunto cerrado y se asignan por el ID de la necesidad — Consecuencia: un mod con una necesidad letal propia pasa el validador y falla al construir — Propuesta: deuda (disparador: ciclo-de-vida 011).
3. El proceso de necesidades debe llamar a `Run` tras el desgaste, una vez por colono vivo y paso, y `SettlerDied` debe recibir las muertes (`DieHandler` admite un solo suscriptor) — Consecuencia: sin ello no hay muerte por privación, o quedan contadores de difuntos en el hash — Propuesta: deuda (disparador: historia que monta el proceso de necesidades).
4. Los contadores entran en el hash pero no se cargan de un guardado — Consecuencia: al cargar, un agotado empezaría de cero — Propuesta: deuda (disparador: historia de guardado de necesidades).

## Dependencias
- Depende de: 003, 004; ciclo-de-vida 010 y 028 (hechas)
- Desbloquea: ciclo-de-vida 026 (cierre), 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Aplazado: no existe SimCli (desviación aceptada).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia lo visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 7 de 8 (CA-99 de ciclo de vida parcial: la parte del mod, en ciclo de vida 011) · **Desviaciones**: sin soak (no existe SimCli); revisión sin contexto limpio · **Evidencias**: `DeprivationDeathTests`; tras `git merge main`, 4.204 tests de simulación y 605 de presentación en verde, build sin warnings y formato limpio. Deuda: TD-283 a TD-288.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- `IsInDeprivation` cuenta también el descanso (`HealthInputs.cs`) · se queda, 2026-12-10
- Dos necesidades que vencen en el mismo paso: una sola muerte, la declarada primero (`DeprivationDeath.cs`) · se queda, 2026-12-10
- Una necesidad letal sin causa da error al construir (`DeprivationDeath.cs`) · se queda, 2026-12-10
