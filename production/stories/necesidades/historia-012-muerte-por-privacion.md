# Historia 012: Muerte por privación y lectura para ciclo de vida

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: En curso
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
- [ ] CA-34: GIVEN un adulto con agua 0 desde el inicio del paso 1 WHEN pasan 4.320 pasos (72 h) THEN no hay comando; en el 4.321 se emite la muerte por privación con la necesidad `agua`.
- [ ] CA-35: GIVEN comida 0 durante 11.520 pasos (192 h) THEN no hay comando; en el 11.521 sí; con descanso 0 durante 500 h no se emite ninguno.
- [ ] CA-36: GIVEN agua 0 durante 2.400 pasos que bebe y sale de Agotada WHEN vuelve a 0 THEN el contador empieza en 0 y el comando llega 4.321 pasos después de volver a 0.
- [ ] CA-45 y CA-92: GIVEN calor 0 en un colono con plaza o al raso sin leña THEN el comando se emite 4.320 pasos después de llegar a 0 (paso 6.229, o 5.273 al raso); las horas letales no se escalan con `k`.
- [ ] CA-99 de ciclo de vida: GIVEN un colono de 20 años que supera las horas letales de agua, comida o calor WHEN se aplica la muerte THEN muere con la causa de esa necesidad; y GIVEN un mod que emite `morir` sobre un colono de 20 años THEN muere con la causa del mod.
- [ ] Este sistema implementa `IHealthInputs.IsInDeprivation` (carencia de agua, comida o calor) para el sorteo de ciclo de vida.
- [ ] Determinismo: el contador es entero y la causa no depende del orden.
- [ ] Rendimiento: O(agotados) por paso.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 003, 004; ciclo-de-vida 010 y 028 (hechas)
- Desbloquea: ciclo-de-vida 026 (cierre), 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
