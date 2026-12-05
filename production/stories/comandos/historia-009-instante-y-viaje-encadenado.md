# Historia 009: Traspasos con instante y viaje encadenado

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/comandos-009-instante-y-viaje-encadenado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 (crédito de tiempo)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-62 (la parte de comandos)
**Requisitos**: TR-ltrans-003 (parte: traspasos en la fase 1)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D4, D6; ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D10
**Resumen del ADR**: los traspasos de un viaje encadenado llevan `InstantMs` dentro del paso en que se aplican; se aplican por instante creciente tras los de instante 0 de su etapa; si uno se rechaza, los posteriores del mismo viaje se descartan.
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: instante ≠ 0 solo en tipos `ITimedCommand`.
- Prohibido: aplicar un comando en el paso en que se emite.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C009-1: GIVEN traspasos con instante 20 000 ms de un emisor de índice menor y 10 000 ms de otro mayor, y comandos de instante 0 THEN se aplican primero los de instante 0 y después 10 000 antes que 20 000; la etapa `Terrain` sigue antes que todo.
- [ ] CA-C009-2: GIVEN un viaje de tres traspasos WHEN el segundo se rechaza THEN el tercero se descarta sin aplicarse ni cambiar el estado, y los traspasos de otro viaje se aplican.
- [ ] CA-C009-3 (tipo de valor): con `paso_mundo_s` = 60 inyectado, instante 0 y 59 999 se aceptan; −1 y 60 000 → `ArgumentOutOfRangeException` al emitir; un comando que no es `ITimedCommand` tiene siempre instante 0. (confirmado por el usuario, 2026-12-05: excepciones)
- [ ] Determinismo: el orden de emisión entre colonos no cambia la secuencia de aplicación.

## Notas de implementación
- `ITimedCommand` lleva además el identificador de viaje; la cola descarta los posteriores del viaje rechazado, para no repetirlo en cada dueño. ADR-0003 dice «para que el dueño lo reconozca» y sus interfaces solo declaran `InstantMs`. (confirmado por el usuario, 2026-12-05: el descarte lo hace la cola)
- El crédito de tiempo es estado del colono (épica de transporte); aquí solo la clave y el descarte.

## Fuera de alcance
- Medir la pérdida con logística real (CA-52, ADR-0003 «Criterios de validación»): épica de logística.

## Archivos
- src/Simulation/Commands/ITimedCommand.cs
- src/Simulation/Commands/CommandQueue.cs
- src/Simulation/Commands/CommandSink.cs
- tests/Simulation.Tests/Commands/TimedCommandTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
