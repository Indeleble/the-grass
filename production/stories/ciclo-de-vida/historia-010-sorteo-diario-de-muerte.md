# Historia 010: Sorteo diario de muerte

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-010
> **Versión del manifiesto**: 2026-12-08a
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 10, F3, caso 12, requisito 3
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-11, CA-12, CA-18, CA-50 (parte de muerte), CA-54
**Requisitos**: TR-ciclo-001, TR-ciclo-005, TR-ciclo-007
**ADR**: ADR-0005 — Azar determinista (estado: aprobado); ADR-0002 (estado: aprobado)
**Resumen del ADR**: tirada por clave (semilla, colono, día, propósito) sin flujo secuencial; el paso diario (fase 3) corre en orden de proceso declarado, en orden de id y sin partir el paso.
**Versión del ADR**: ADR-0005 2026-11-30 · ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: paso diario de este sistema ordenado trabajo → atributos → ciclo de vida → necesidades; propósito `lifecycle.death` (nombre derivado del glosario) declarado una vez; muere si la tirada `u` es **estrictamente menor** que `p`.
- Prohibido: flujo secuencial de azar; que el orden de la lista de colonos cambie quién muere; `Parallel.For` con estado por hilo.
- Límite: O(colonos) por paso diario, medido en 026.

## Criterios de aceptación
- [ ] CA-11: GIVEN `p` = 0,25 WHEN la tirada es 0,2499 THEN emite `die(settler, risk)`; con 0,25 exacto y con 0,2501, no.
- [ ] CA-12 y CA-54: GIVEN el mismo mundo y la semilla S WHEN se invierte el orden de la lista de colonos THEN mueren los mismos el mismo día; con semillas distintas la lista difiere y con la misma, dos ejecuciones son idénticas.
- [ ] CA-18: GIVEN tres colonos con `p` = 1 el mismo día WHEN corre el paso diario THEN se emiten tres `die` ordenados por id, se aplican en la fase 1 siguiente y el aviso (022) los agrupa.
- [ ] CA-50 (muerte): GIVEN el primer día parcial con inicio a las 06:00 WHEN se calcula `p` con riesgo 0,003 THEN usa 4,565625 días naturales: 0,0000375.

## Notas de implementación
- El sorteo recorre solo Vivos por id ascendente; los sorteados para morir ese día quedan marcados para excluirlos de pareja, concepción y parto (013, 015, 016; C17).
- El proceso se registra en la lista de procesos con su orden parcial (ADR-0002 D5); su ID sigue el glosario (`lifecycle.daily`).

## Fuera de alcance
- Historia 009: la aplicación. Historia 026: la cohorte estadística.

## Archivos
- src/Simulation/Settlers/Lifecycle/DailyDeathRoll.cs
- src/Simulation/Settlers/Lifecycle/LifecycleDailyProcess.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DailyDeathRollTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter FullyQualifiedName~DailyDeathRollTests` — `Con error: 18, Superado: 0, Total: 18`. Todos por `System.NotImplementedException` en las firmas (`DailyDeathRoll.IsFatal`, `ClosingDay.Of`, `LifecycleDailyProcess.Run` y `.Descriptor`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 008, 009; `production/stories/bucle-y-hash/` (005, 006, 009)
- Desbloquea: 013, 015, 016, 025

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
