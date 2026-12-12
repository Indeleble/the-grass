# Historia 014: Retirar `SubscriberPhase` (refactor)

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Refactor (commit aparte de cualquier cambio funcional)
> **Estimación**: S
> **Rama**: sesion/dev-montaje-014
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: transversal (mods)
**Requisitos**: TR-mods-002, TR-mods-005
**ADR**: ADR-0029 (aprobado), D6 y D10 historia 14; ADR-0021 (aprobado), D2
**Resumen del ADR**: la única vía de los mods en la fase 4 es `ModHost`; `SubscriberPhase` (`loop.subscribers`) no se registra y se retira: no tiene suscriptores y su contención de mods duplica la del anfitrión. `ISubscriberErrorSink` desaparece con ella.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: A4
**Comprobado en el código (2026-12-12)**: `SubscriberPhase` e `IStepSubscriber` (con `ISubscriberErrorSink`) en `src/Simulation/Loop/`; solo los usa `tests/Simulation.Tests/Loop/SubscriberPhaseTests.cs`. Ningún `IStepSubscriber` implementado.

## Criterios de aceptación
- [ ] CA-MON014-1: no existen `SubscriberPhase`, `IStepSubscriber` ni `ISubscriberErrorSink`; build y todos los tests en verde.
- [ ] CA-MON014-2: la lista dorada de 010a sigue igual (no contenía `loop.subscribers`).
- [ ] CA-MON014-3: los casos de `SubscriberPhaseTests` que probaban contención de mods tienen equivalente en los tests de `ModHost`; si alguno no lo tiene, se añade a los de `ModHost` antes de borrar (en commit de test).
- [ ] CA-MON014-4: la superficie pública de `ModApi` no cambia (`ModApiSurfaceGolden`, en `tests/Simulation.Tests/Architecture/`, intacta).

## Notas de implementación
- Refactor: el historial muestra primero el test que faltara en `ModHost` y después el borrado.
- La nota posterior en ADR-0021 o ADR-0002 (D2) la escribe la principal en admin.

## Fuera de alcance
- Cambiar `ModHost`.

## Archivos
- src/Simulation/Loop/SubscriberPhase.cs (se borra)
- src/Simulation/Loop/IStepSubscriber.cs (se borra)
- tests/Simulation.Tests/Loop/SubscriberPhaseTests.cs (se borra o se reparte)
- tests/Simulation.Tests/Mods/ModHostTests.cs (si falta algún caso)

## Casos de prueba
N/A.

## Evidencias
**Tipo**: Refactor · **Exigido**: tests en verde antes y después; commit de refactor separado.

## Dependencias
- Depende de: 010a (solo para CA-2; el borrado en sí no la necesita: comprobado el 2026-12-12 que ningún archivo de `src` ni `tools` usa estas piezas).
- Desbloquea: —
- En paralelo con: 010b, 011, 013.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia el mundo montado.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
