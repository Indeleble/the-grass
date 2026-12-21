# Historia 029: Ningún sistema con estado queda fuera del hash

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), hash del estado
**Pruebas**: criterios de ADR-0002 (D11)
**Requisitos**: TR-determinismo-006
**ADR**: ADR-0002 (estado: aprobado), D11 «Qué entra: el estado de cada sistema y mod»
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Origen**: deuda TD-331 (triaje 2026-12-20, bloque H-HASH). Comprobada contra `main` el 2026-12-21 (r534): `SimulationWorld` (`SimulationWorld.cs:31-42`) hashea solo lo que recibe, y la raíz arma esa lista a mano (`GameSession.cs:133-142`, `SessionStates.Hashed`); `SessionStates.RequireSavable` comprueba que lo recibido sea guardable, no que esté todo. Un sistema nuevo que no se añada a la lista queda fuera del hash sin error y su divergencia no se ve en el soak.
**Qué hace**: una prueba de arquitectura falla si un tipo de `TheGrass.Simulation` con estado (`IHashableState`) no entra en el hash de una partida montada por la raíz, salvo los de una lista de exentos con motivo.

## Criterios de aceptación
- [ ] CA-H029-1: un comprobador (en tests) toma los tipos concretos de `TheGrass.Simulation` que implementan `IHashableState` y los compara con los tipos de `World.SavableStates()` de una partida creada con `SessionCreation` (con río y sin río); devuelve los que faltan. Con un tipo de ejemplo fuera de la lista, la prueba lo nombra (fallo inicial: el comprobador con firma que compila devuelve vacío y la aserción `Assert.Contains` falla).
- [ ] CA-H029-2: sobre la partida real, el comprobador no devuelve ninguno fuera de la lista de exentos; cada exento lleva su motivo en el test (p. ej. sistemas ausentes por composición, dobles de mod).
- [ ] CA-H029-3: si CA-H029-2 encuentra hoy un sistema real fuera del hash, se añade en `SessionStates.Hashed` en un commit aparte y se anota en la ficha y en el informe (cambia el hash: se pide el OK del usuario para el hash nuevo del día 1 antes de integrar).
- [ ] CA-H029-4: si no encuentra ninguno, hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (contados contra `main` el 2026-12-21, 0-1 de 5):
- `src/Simulation/Session/SessionStates.cs` (solo si CA-H029-3 encuentra un sistema fuera).
- `src/Simulation/Session/GameSession.cs` **no se toca** (reclamado por r323); si hiciera falta, la historia para y consulta.

Tests: `tests/Simulation.Tests/Architecture/EveryStateIsHashedTests.cs` (nuevo), con `[Trait("Category", "Slow")]` desde que se escribe: monta partidas reales con `SessionCreation` (con río y sin río), como `SessionCreationTests.cs` y `SessionWaterCreationTests.cs`, que ya la llevan. Se pasa con `--filter "Category=Slow&FullyQualifiedName~EveryStateIsHashed"`. El test de CA-H029-1 con el tipo de ejemplo no monta partida y puede quedar en una clase rápida aparte.

## Fuera de alcance
- La semilla y `world_step_s` en el hash (TD-332): historia 030.
- TD-311: ya resuelta (`SimulationWorld.cs:35-38` añade el diferido por sí solo; su único creador, `GameSession.cs:141`, le pasa el mismo `time` que al paso).

## Dependencias
- Depende de: nada sin integrar. Antes de la 030 (las dos se fijan en el hash; la 030 lo cambia).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
