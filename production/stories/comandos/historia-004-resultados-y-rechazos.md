# Historia 004: Resultados, rechazos y contador de diagnóstico

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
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
- [x] CA-C004-1: GIVEN un comando aplicado y otro rechazado en el paso k THEN su emisor consulta durante k el resultado de cada uno (con el `ResultValue` que devolvió `Apply` y el motivo del rechazo); en k + 1 `TryGet` devuelve falso. — `TryGet_DuringTheStepOfTheCommand_…`, `TryGet_InTheNextStep_…`
- [x] CA-C004-2: GIVEN rechazos de un comando de sistema y de uno de mod THEN el contador sube en la entrada (tipo, emisor) correspondiente y solo en ella; los rechazos del jugador no cuentan ahí (CA-23h b). — `Rejections_OfASystemCommand_…`, `Rejections_ByTypeAndEmitter_…`, `Rejections_OfAPlayerCommand_…`
- [x] CA-C004-3: GIVEN un dueño falso con un plano empezado WHEN llega el comando de cancelarlo THEN se rechaza con su motivo y el estado no cambia (CA de TR-trazado-005: lo confirmado se revierte con otra orden que se puede rechazar). — `Cancel_PlanAlreadyStarted_…`, `Cancel_PlanNotStarted_…`
- [x] Determinismo: resultados y contadores no entran en el estado; con ellos o sin consultarlos la aplicación es la misma. — `Apply_WithOrWithoutReadingOutcomesAndCounters_…`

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 3435, Presentation 491, 0 con error; `dotnet build` con 0 advertencias; `dotnet format --verify-no-changes` sin cambios. `CommandQueueAllocationTests` sigue en 0 asignaciones.

## Desviaciones y decisiones
- Soak aplazado: no existe SimCli (decisión del usuario).
- Manifiesto: la historia pasa de 2026-12-03c a 2026-12-07f (indicado por el usuario).
- CA-23h: cubierta (b), con el contador de diagnóstico como «sumidero de errores». (c1), (c2) y (d) no se cubren: no existen todavía el registro de órdenes (comandos 008), el doble de avisos ni la repetición de una partida.
- Decidido (2026-12-08): los resultados se borran al empezar cada `ApplyPending`. En las rondas de la creación (ADR-0024 D2, todas en el paso 0) solo se ven los de la última ronda: estado-de-la-partida 004 debe mirarlos tras cada ronda.
- Decidido (2026-12-08): `RejectionCounters` solo se lee con `Entries()`, ordenado por ID de tipo (ordinal), origen y emisor; acumula toda la ejecución, no se guarda ni se reinicia.
- Decidido (2026-12-08): los resultados de las órdenes del jugador también se pueden consultar durante el paso (los usará comandos 008); solo el contador las excluye.
- Cambio en `CommandQueue.cs`, que luego tocan las historias 005, 007 y 009: propiedades `Outcomes` y `Rejections`, borrado de los resultados al empezar `ApplyPending`, método `Report`, y `Channel.Apply` devuelve el resultado.
- Un comando aplicado lleva `ReasonCode.None` aunque el dueño devuelva otro motivo con `IsValid`.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `CommandOutcomes.cs`, `RejectionCounters.cs`, `CommandQueue.cs`, `CommandOutcomeTests.cs`
1. `RejectionCount` nombra al emisor por su índice y `EmitterTable` no permite volver al ID de texto — Consecuencia: SimCli no podrá decir qué sistema o mod acumula los rechazos — Propuesta: deuda (disparador: bucle-y-hash 012)
2. `CommandQueueAllocationTests` solo mide comandos aplicados, no rechazados — Consecuencia: una asignación por rechazo pasaría sin verse — Propuesta: deuda (disparador: la próxima historia que reclame ese test)
3. CA-23h (c1), (c2) y (d) siguen sin cubrir — Consecuencia: TD-181 podría darse por cerrada con solo (b) — Propuesta: deuda (disparador: (c1) comandos 008; (c2) épica de avisos; (d) bucle-y-hash, repetición de partida)

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: historias 008 y 012 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak aplazado porque no existe SimCli (decisión del usuario); de CA-23h solo queda cubierta la parte (b) · **Evidencias**: `tests/Simulation.Tests/Commands/CommandOutcomeTests.cs`; Simulation 3435 y Presentation 491 en verde, build sin warnings y formato sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (autorrevisión; sugerencias en TD-184, TD-185 y TD-181) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Los resultados se borran al empezar cada `ApplyPending`; en la creación de la partida solo se ven los de la última ronda (`CommandQueue.cs`) · se queda, 2026-12-08
- Los contadores solo se leen con `Entries()` en orden estable, acumulan toda la ejecución y no se guardan (`RejectionCounters.cs`) · se queda, 2026-12-08
- Los resultados de las órdenes del jugador se pueden consultar durante el paso; solo el contador las excluye (`CommandQueue.cs`, `RejectionCounters.cs`) · se queda, 2026-12-08
