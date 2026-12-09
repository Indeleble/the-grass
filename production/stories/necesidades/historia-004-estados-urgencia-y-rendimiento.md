# Historia 004: Estados, urgencia y rendimiento

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha (2026-12-09)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/necesidades-004-estados-urgencia-y-rendimiento
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-09

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), regla 3, regla 17, «Estados» y F3
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-12, CA-13, CA-56, CA-94 y CA-97
**Requisitos**: TR-nec-001
**ADR**: ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: umbrales y niveles en aritmética exacta: las fronteras («justo por encima o por debajo») dan siempre el mismo estado.
**Versión del ADR**: vigente al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: estado derivado del nivel con los umbrales de `data/`; desempate fijo.
- Prohibido: umbrales hardcodeados.
- Límite: O(1) por colono y necesidad.

## Criterios de aceptación
- [x] CA-12: GIVEN umbral de urgencia 30 y de carencia 15 WHEN un nivel vale 30,001; 30; 15,001; 15; 0,001 y 0 THEN el estado es Cubierta, Urgente, Urgente, En carencia, En carencia y Agotada.
- [x] CA-13: GIVEN agua 15, comida 10 y descanso 5 WHEN se calcula el rendimiento THEN 0,6; con solo el descanso en 10, 0,7; con todo por encima de 15, 1.
- [~] CA-56 (parcial): GIVEN agua 15 y comida 100 WHEN se pregunta el rendimiento THEN 0,6 y las horas de práctica son las de un colono con todo cubierto. Cumplido el 0,6; las horas de práctica no tienen API aquí (solo se publica el factor) y lo comprobará atributos al consumirlo.
- [x] CA-94 y CA-97: GIVEN necesidades en distintos estados o en el mismo estado y nivel WHEN se pide la «más baja» THEN gana la de estado más grave (Agotada > En carencia > Urgente > Cubierta), después la de menor nivel y después agua, comida, descanso, calor.
- [x] Determinismo: el desempate es total.
- [x] Rendimiento: sin impacto esperado — O(1).

## Notas de implementación
- El rendimiento lo publica para trabajo y atributos (puerto de lectura con doble).
Todo valor nuevo va a `data/` (`needs.jsonc` → `urgent_threshold`, `deprivation_threshold`, `efficiency_penalty_*`).

- Decidido (2026-12-09): `NeedStates.Lowest` devuelve -1 si no hay ninguna necesidad con nivel.
- Quien consuma el puerto `IWorkEfficiencySource.FactorOf(SettlerId)` (historias 008, 012 y 013) debe implementarlo sobre `WorkEfficiency`.

## Fuera de alcance
- Historia 008: qué hace el colono con el estado.

## Archivos
- src/Simulation/Settlers/Needs/NeedState.cs
- src/Simulation/Settlers/Needs/WorkEfficiency.cs
- tests/Simulation.Tests/Settlers/Needs/NeedStateTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit 10deef37, `dotnet test --filter NeedStateTests`: 23 de 24 en rojo con `NotImplementedException` en `NeedStates.StateOf`/`Lowest` y `WorkEfficiency.FactorOf` (esqueletos); solo pasaba el test del puerto.
**Verde final** (lo rellena /dev-story): commit 225deb9b; 24/24 de `NeedStateTests`; `dotnet test TheGrass.sln` 4092 superados, 0 fallos; `dotnet format --verify-no-changes` limpio. Autorrevisión (/revisar-codigo) hecha sin hallazgos. Soak aplazado (no existe SimCli, desviación anotada).
**Notas**: CA-56 (horas de práctica) no tiene API en esta historia: el rendimiento solo se publica por `IWorkEfficiencySource`; las horas de práctica no se tocan y lo comprobará atributos al consumirlo.

## Dependencias
- Depende de: 001, 002
- Desbloquea: 008, 012, 013

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación (`10deef37` antes que `225deb9b`).
- [~] Si cambia la simulación: /soak-test con semilla fija sin regresiones. Aplazado: no existe SimCli (desviación aceptada por el usuario).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. No aplica (sin presentación).
- [~] /revisar-codigo aprobado. Veredicto APPROVED por autorrevisión en línea de la misma sesión que implementó, sin contexto limpio y sin pasar el skill `/revisar-codigo` (decisión del usuario, 2026-12-09).
