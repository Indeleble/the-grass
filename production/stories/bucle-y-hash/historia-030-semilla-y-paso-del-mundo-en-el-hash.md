# Historia 030: La semilla y el paso del mundo entran en el hash

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista (cambia el hash del día 1: pide el OK del usuario antes de integrar)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), hash del estado
**Pruebas**: criterios de ADR-0002 (D11)
**Requisitos**: TR-determinismo-006
**ADR**: ADR-0002 (estado: aprobado), D11 «Qué entra: todo lo que influye en el futuro de la partida». La semilla y `world_step_s` no están en la enumeración, pero sí en esa regla: la historia la cumple sin cambiar el ADR (la principal puede añadirlos a la lista como nota, con aprobación).
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Origen**: deuda TD-332 (triaje 2026-12-20, bloque H-HASH). Comprobada contra `main` el 2026-12-21 (r534): el reloj hashea `StepCount`, `DetMath.Version`, `DaysPerSeason` y `StartSecondOfDay` (`SimulationWorld.cs:122-128`), no `WorldStepSeconds`; la semilla solo vive en `KeyedRandom` (`GameSession.cs:71`), que no es estado hasheado. Dos partidas que solo difieran en eso dan el mismo hash hasta que cambie algún estado.
**Qué hace**: el hash cambia si cambia la semilla o `world_step_s`, y lo demás queda igual.

## Criterios de aceptación
- [ ] CA-H030-1: dos `SimulationWorld` idénticos salvo `WorldStepSeconds` dan hashes distintos en el paso 0 (fallo inicial: iguales).
- [ ] CA-H030-2: dos partidas creadas con semillas distintas y el mismo valle dan hashes distintos en el paso 0 (fallo inicial: iguales, si el valle no depende de la semilla; si depende y ya difieren, se prueba con una partida de valle fijo y se escribe el caso).
- [ ] CA-H030-3: la sección del reloj sube de versión de estado; guardar y cargar conserva el hash (ida y vuelta) y `SessionLoad.ClockRefusal` sigue leyendo el calendario.
- [ ] CA-H030-4: dos ejecuciones de SimCli `--seed 1 --days 1` dan el mismo hash nuevo; el hash nuevo del día 1 a las 12:00 se anota en la ficha y el usuario da el OK para sustituir `b8dd4e089ab7259d` y renovar la línea base del soak antes de integrar.

## Archivos
Producción (contados contra `main` el 2026-12-21 por la previa r537, 3 de 5, o 4 si la semilla es un estado propio):
- `src/Simulation/Loop/SimulationWorld.cs` (reloj, `:116-150`: `WorldStepSeconds` en el hash y versión de estado; `SavedCalendar`, `:106-112`)
- `src/Simulation/Session/SessionStates.cs` (`Build` ya recibe `game.Request`, `:55-83`; registro `SessionWorldStates`, `:39`; `Hashed`, `:85-86`)
- `src/Simulation/Session/SessionLoad.cs` (`ClockRefusal`, `:84-104`, sigue leyendo el calendario con la versión nueva)
- 1 archivo nuevo en `src/Simulation/Session/` solo si la semilla va en un estado propio y no en el reloj (nombre al implementar).
`src/Simulation/Session/GameSession.cs` no hace falta (la semilla llega por `game.Request` en `SessionStates.Build`); está reclamado por r323: si al final hiciera falta, la historia para y espera a que se integre.

Tests: `tests/Simulation.Tests/Loop/`, `tests/Simulation.Tests/Session/SessionLoadTimeTests.cs`.

## Fuera de alcance
Que algún sistema concreto quede fuera del hash (historia 029).

## Dependencias
- Depende de: 029 integrada (mismo hash; así un cambio de hash de la 029, si lo hay, no se confunde con este).
- `[PREGUNTA: aplicada la recomendada]` la semilla entra como texto (`SeedText`, el mismo del guardado), no su valor derivado.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (cambia el hash: soak corto A y B iguales entre sí y línea base nueva con OK del usuario).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
