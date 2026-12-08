# Historia 008: Registro de órdenes y repetición

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-comandos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8 y 10
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15, CA-15b, CA-15f (a1, a2, c, e)
**Requisitos**: TR-tiempo-003
**ADR**: ADR-0003 — Comandos (estado: aprobado), D5, D8, D11
**Resumen del ADR**: solo las órdenes del jugador entran en el registro, al aplicarse, con paso, secuencia, comando y resultado; en una repetición el buzón lo alimenta el registro, orden por orden, en su paso.
**Versión del ADR**: 2026-11-30, con las notas posteriores hasta 2026-12-08
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo se registran las órdenes del jugador, con su resultado.
- Prohibido: registrar comandos de sistemas o mods.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C008-1 (CA-15b): GIVEN órdenes del jugador y comandos de un sistema y un mod falsos WHEN se aplican THEN el registro contiene solo las órdenes, con su paso, secuencia y resultado.
- [ ] CA-C008-2 (CA-15f a1, a2, e): GIVEN O1 que un dueño falso hace fallar y O2 que depende de O1 THEN las dos se rechazan sin cambiar el estado y quedan registradas como rechazadas, en ese orden; GIVEN O1 retirada antes THEN no está en el registro y solo está O2.
- [ ] CA-C008-3 (CA-15, CA-15f c): GIVEN un registro WHEN se repite desde el mismo estado inicial THEN cada orden se aplica en su paso, con el mismo resultado, y el estado final de los dobles es idéntico.
- [ ] Tipo de valor: un registro cuyo paso retrocede o cuya secuencia no crece se rechaza al cargar para repetir (`InvalidOperationException`); un registro vacío es válido. (confirmado por el usuario, 2026-12-05)

## Notas de implementación
- La comparación con el hash real del estado (paso k + 1.000) se hace en bucle-y-hash (historia 022); aquí, igualdad del estado de los dobles.
- El recorte del registro en partidas largas es de ADR-0012; no se recorta aquí.

## Fuera de alcance
- Historia 013: serializar el registro.

## Archivos
- src/Simulation/Commands/OrderLog.cs
- src/Simulation/Commands/OrderLogReplay.cs
- src/Simulation/Commands/PlayerCommandInbox.cs
- tests/Simulation.Tests/Commands/OrderLogTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~OrderLogTests"` → `Con error: 12, Superado: 0, Total: 12`, todos por `System.NotImplementedException` de las firmas vacías (p. ej. `Apply_OrdersAndCommandsOfASystemAndAMod_…`, `Replay_FromTheSameInitialState_…`, `Replay_ALogWhoseStepGoesBackOrSequenceDoesNotGrow_IsRefused`, que esperaba `InvalidOperationException`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-004-resultados-y-rechazos.md; production/stories/comandos/historia-007-buzon-del-jugador.md
- Desbloquea: historia 013 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
