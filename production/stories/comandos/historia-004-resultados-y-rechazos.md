# Historia 004: Resultados, rechazos y contador de diagnóstico

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-comandos-004
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8 y 10
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23h (b, c1)
**Requisitos**: TR-trazado-005 (el rechazo de una cancelación), TR-trazado-006
**ADR**: ADR-0003 — Comandos (estado: aprobado), D5, D9
**Resumen del ADR**: aplicar da un `CommandOutcome` (aplicado o rechazado, motivo estable, `ResultValue`) que vive un paso; los rechazos de sistemas y mods se cuentan por tipo y emisor; no hay deshacer.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se aplica entero o nada; los rechazos de sistemas se cuentan por tipo y emisor.
- Prohibido: deshacer en la simulación; registrar comandos de sistemas o mods.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C004-1: GIVEN un comando aplicado y otro rechazado en el paso k THEN su emisor consulta durante k el resultado de cada uno (con el `ResultValue` que devolvió `Apply` y el motivo del rechazo); en k + 1 `TryGet` devuelve falso.
- [ ] CA-C004-2: GIVEN rechazos de un comando de sistema y de uno de mod THEN el contador sube en la entrada (tipo, emisor) correspondiente y solo en ella; los rechazos del jugador no cuentan ahí (CA-23h b).
- [ ] CA-C004-3: GIVEN un dueño falso con un plano empezado WHEN llega el comando de cancelarlo THEN se rechaza con su motivo y el estado no cambia (CA de TR-trazado-005: lo confirmado se revierte con otra orden que se puede rechazar).
- [ ] Determinismo: resultados y contadores no entran en el estado; con ellos o sin consultarlos la aplicación es la misma.

## Notas de implementación
- El motivo es un ID estable declarado por el dueño; el texto lo pone la presentación. Un `CommandOutcome` rechazado lleva `ResultValue` 0.
- `default(CommandOutcome)` es «no aplicado, sin motivo» y nunca lo devuelve la cola. (confirmado por el usuario, 2026-12-05: sin constructor que lo impida)

## Fuera de alcance
- Historia 008: registro de órdenes del jugador. El aviso al jugador es de la épica de avisos; imprimir los contadores, de bucle-y-hash (SimCli).

## Archivos
- src/Simulation/Commands/CommandOutcomes.cs
- src/Simulation/Commands/RejectionCounters.cs
- src/Simulation/Commands/CommandQueue.cs
- tests/Simulation.Tests/Commands/CommandOutcomeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CommandOutcomeTests"` — 10 con error, 0 superados. Todos con `System.NotImplementedException` en las firmas (`CommandQueue.get_Outcomes()`, `get_Rejections()`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: historias 008 y 012 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
