# Historia 009: Traspasos con instante y viaje encadenado

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/cadena-comandos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 (crédito de tiempo)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-62 (la parte de comandos)
**Requisitos**: TR-ltrans-003 (parte: traspasos en la fase 1)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D4, D6; ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D10
**Resumen del ADR**: los traspasos de un viaje encadenado llevan `InstantMs` dentro del paso en que se aplican; se aplican por instante creciente tras los de instante 0 de su etapa; si uno se rechaza, los posteriores del mismo viaje se descartan.
**Versión del ADR**: ADR-0003 2026-12-08 (notas posteriores; no tocan el instante); ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: instante ≠ 0 solo en tipos `ITimedCommand`.
- Prohibido: aplicar un comando en el paso en que se emite.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-C009-1: GIVEN traspasos con instante 20 000 ms de un emisor de índice menor y 10 000 ms de otro mayor, y comandos de instante 0 THEN se aplican primero los de instante 0 y después 10 000 antes que 20 000; la etapa `Terrain` sigue antes que todo. — `Apply_TimedAndUntimed_…`, `Apply_TerrainStage_…`
- [x] CA-C009-2: GIVEN un viaje de tres traspasos WHEN el segundo se rechaza THEN el tercero se descarta sin aplicarse ni cambiar el estado, y los traspasos de otro viaje se aplican. — `Apply_SecondTransferOfATripRejected_…`
- [x] CA-C009-3 (tipo de valor): con `paso_mundo_s` = 60 inyectado, instante 0 y 59 999 se aceptan; −1 y 60 000 → `ArgumentOutOfRangeException` al emitir; un comando que no es `ITimedCommand` tiene siempre instante 0. (confirmado por el usuario, 2026-12-05: excepciones) — `Emit_InstantWithinTheStep_…`, `Emit_InstantOutsideTheStep_…`, `Apply_CommandThatIsNotTimed_…`
- [x] Determinismo: el orden de emisión entre colonos no cambia la secuencia de aplicación. — `Apply_EmittersInEitherOrder_…` (ver revisión, punto 1: a igual instante y mismo emisor manda la secuencia)

## Notas de implementación
- `ITimedCommand` lleva además el identificador de viaje; la cola descarta los posteriores del viaje rechazado, para no repetirlo en cada dueño. ADR-0003 dice «para que el dueño lo reconozca» y sus interfaces solo declaran `InstantMs`. (confirmado por el usuario, 2026-12-05: el descarte lo hace la cola)
- El crédito de tiempo es estado del colono (épica de transporte); aquí solo la clave y el descarte.

## Fuera de alcance
- Medir la pérdida con logística real (CA-52, ADR-0003 «Criterios de validación»): épica de logística.

## Archivos
- src/Simulation/Commands/ITimedCommand.cs
- src/Simulation/Commands/CommandQueue.cs
- src/Simulation/Commands/CommandTypeRegistry.cs
- src/Simulation/Commands/RejectionReasons.cs
- tests/Simulation.Tests/Commands/TimedCommandTests.cs

`CommandSink.cs` y `ModCommandScope.cs` no se tocan: el instante va dentro del comando y la firma de `Enqueue` no cambia.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter FullyQualifiedName~TimedCommandTests` → 10 fallan, 8 pasan.
- `Apply_TimedAndUntimed_…`: Expected "note", Actual "late" (la clave lleva instante 0).
- `Apply_SecondTransferOfATripRejected_…`: Expected "other", Actual "three" (no hay descarte).
- `Emit_InstantOutsideTheStep_…` (−1, 60000) y `…FromAModCall_…`: No exception was thrown.
- `Emit_InstantWithinTheStep_IsAccepted(59999)` Actual [0]; `Commit_…KeepTheirInstant` Actual [0, 0]; `Apply_EmittersInEitherOrder_…` (2 casos); `Register_TimedTypeWithoutTheWorldStep_Throws`.
- Los 8 que pasan son guardas de lo que no debe cambiar (etapa `Terrain`, instante 0, tipo sin instante, lo que no se descarta, cero asignaciones).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 3886 y Presentation 598 pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` sin cambios.

## Desviaciones y decisiones
- Soak aplazado: no existe SimCli (decisión del usuario).
- CA-23h: (c2) y (d) siguen sin cubrir. (d) no cabe aquí: no hay repetición desde el registro (comandos 008) ni hash del estado en esta historia.
- TD-158: no se guarda nada nuevo. Instante y viaje salen del propio comando; los viajes rotos viven solo dentro de `ApplyPending`.
- [PREGUNTA: aplicada la recomendada] El viaje es `TripId(long)`, con `TripId.None` (valor por defecto) = «no es parte de ningún viaje»: su rechazo no descarta nada.
- [PREGUNTA: aplicada la recomendada] Un viaje se identifica por (origen, emisor, `TripId`): un mod no puede romper el viaje de un sistema ni de otro mod.
- [PREGUNTA: aplicada la recomendada] El traspaso descartado tiene resultado consultable (no aplicado, `RejectionReasons.TripDiscarded` = −2), no se valida y no suma en el contador de rechazos (solo suma el que rompió el viaje).
- [PREGUNTA: aplicada la recomendada] El descarte dura la fase 1 en curso: en el paso siguiente el mismo `TripId` vuelve a valer.
- [PREGUNTA: aplicada la recomendada] `paso_mundo_s` se inyecta como `CommandTypeRegistry(int worldStepSeconds)`; un registro sin él rechaza al arrancar un tipo `ITimedCommand`.

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ITimedCommand.cs, CommandQueue.cs, CommandTypeRegistry.cs, RejectionReasons.cs, TimedCommandTests.cs (revisión en la misma sesión, sin especialistas)
1. A igual instante y mismo emisor ordena la secuencia, es decir, el orden de emisión; todos los colonos comparten emisor — Consecuencia: si transporte los recorre en orden inestable, la partida deja de ser determinista — Propuesta: deuda (disparador: primera historia de colonos/transporte que emita traspasos: iterar colonos en orden estable, con test)
2. La unicidad de `TripId` entre los colonos de un emisor no la comprueba la cola — Consecuencia: dos colonos con el mismo número se descartan los traspasos entre sí — Propuesta: deuda (mismo disparador: el contador de viajes es estado del sistema, no del colono suelto)
3. Las interfaces de ADR-0003 solo declaran `InstantMs`; el código añade `Trip` (confirmado el 2026-12-05) — Consecuencia: quien lea solo el ADR no sabrá que existe — Propuesta: nota posterior en ADR-0003 (principal, modo admin)
