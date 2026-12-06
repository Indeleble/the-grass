# Historia 008: Riesgo anual y probabilidad diaria de morir

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/ciclo-de-vida-008-riesgo-anual-y-probabilidad-diaria
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 10 y 11, F2, F3, F8, caso 11
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-07, CA-08, CA-09, CA-10, CA-13
**Requisitos**: TR-ciclo-001, TR-ciclo-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: factores no enteros como `Ratio`, probabilidades de datos con `Chance` en enteros, comparaciones exactas con 1/365,25 días.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tabla de riesgo interpolada linealmente, constante tras el último punto; `p` = min(1, riesgo × `dias_naturales_del_dia` / 365,25); la comparación de la tirada es estrictamente menor (en 010).
- Prohibido: valores de la tabla, factores o referencias en el código; trascendentes.
- Límite: O(1) por colono y día.

## Criterios de aceptación
- [ ] CA-07: GIVEN Salud efectiva 50 sin carencias WHEN se calcula el riesgo anual THEN a los 30 años vale 0,003; a los 40, 0,006333; a los 3, 0,007; a los 0, 0,030; a los 100 y a los 120, 1,000.
- [ ] CA-08 y CA-09: GIVEN 65 años y Salud efectiva 31,5 THEN 0,08295 (± 1e-9); con una necesidad En carencia o Agotada, 0,24885; `factor_salud` vale 1, 0,5 y 1,49 para Salud 50, 100 y 1, y se acota a [`factor_salud_min`, `factor_salud_max`].
- [ ] CA-10: GIVEN riesgo 0,003 WHEN un día completo THEN `p` = 0,00005 (± 1e-9); con el primer día parcial de las 06:00, 0,0000375; con riesgo 100, `p` = 1.
- [ ] CA-13: GIVEN `riesgo_extra_anual` 0,5 WHEN a los 30 años THEN el riesgo es 0,503: el término se suma, no se multiplica; con 0 (MVP), 0,003.

## Notas de implementación
- Salud efectiva y `riesgo_extra_anual` y el estado de carencia al cierre del día entran por puertos de lectura mínimos con dobles (atributos, salud y necesidades no tienen épica todavía).
- La probabilidad se entrega como `Chance` en enteros; el cociente con `dias_naturales_del_dia` se hace con `Ratio` sin pérdida.
- F8 (esperanza de vida) no se calcula en el código: la mide el soak (026).

## Fuera de alcance
- Historia 010: sortear con la tirada y emitir `die`. Historia 026: la cohorte de CA-51.

## Archivos
- src/Simulation/Settlers/Lifecycle/DeathRisk.cs
- src/Simulation/Settlers/Lifecycle/AgeTable.cs
- src/Simulation/Settlers/Lifecycle/IHealthInputs.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DeathRiskTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~DeathRiskTests"` — 16 fallan, 0 pasan, todos con `System.NotImplementedException` en `DeathRisk..ctor` (DeathRisk.cs:10): `YearlyRisk_*` (tabla CA-07, CA-08/09, factor de salud, extra CA-13) y `DailyChance_*` (CA-10).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 003, 006; `production/stories/numeros-exactos/`
- Desbloquea: 010, 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
