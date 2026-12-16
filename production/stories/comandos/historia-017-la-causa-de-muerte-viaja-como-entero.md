# Historia 017: La causa de muerte viaja como entero en `lifecycle.die`

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r3-recursos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 12
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e2
**Requisitos**: TR-trazado-006, TR-mods-002 (parcial)
**ADR**: ADR-0003 (aprobado), D1 y D6
**Resumen del ADR**: un comando es un valor: sin campos mutables, `float`, referencias ni texto.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comandos sin referencias ni `string`; los contenidos se citan por entero.
- Prohibido: renumerar un valor que ya entra en el estado.
- Límite: sin presupuesto propio.

## Origen
Primera de tres correcciones de los seis comandos que incumplen CA-C006-1 (historia 006, bloqueada). Decisión del usuario del 2026-12-11: «historia de corrección para los seis». Se parte en 017, 018 y 019 por el límite de seis archivos.

## Criterios de aceptación
- [ ] CA-C017-1: `DieCommand` no tiene campos de referencia: lleva la causa como el entero de `DeathCauses.CodeOf`, y su entrada sale de `KnownViolations`.
- [ ] CA-C017-2: un `DieCommand` con una causa que no existe se rechaza en la comprobación de forma, como hoy.
- [ ] CA-C017-3: la muerte natural y la muerte por privación dejan en la ficha el mismo código que antes del cambio.

## Notas de implementación
- Los códigos ya existen y no se renumeran.
- `[PREGUNTA: aplicada la recomendada]` Las causas que añada un mod quedan fuera: hoy son las cuatro fijas del juego.

## Fuera de alcance
- Los demás comandos (018 y 019) y las causas definidas en datos.

## Archivos
- src/Simulation/Settlers/Lifecycle/DieCommand.cs
- src/Simulation/Settlers/Lifecycle/DieHandler.cs
- src/Simulation/Settlers/Lifecycle/LifecycleDailyProcess.cs
- src/Simulation/Settlers/Needs/DeprivationDeath.cs
- tests/Simulation.Tests/Architecture/CommandRulesTests.cs
- tests de ciclo de vida y necesidades que construyan el comando

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation_Commands_BreakNoRule"`: Con error 1, `Actual: "DieCommand.CauseId: reference"` (la entrada ya no está en `KnownViolations`).
**Verde final** (lo rellena /dev-story): mismo `dotnet test` con `--filter "FullyQualifiedName~Settlers|FullyQualifiedName~CommandRules"`: 794 correctas, 0 errores; build sin warnings.

Criterios: CA-C017-1 `Simulation_Commands_BreakNoRuleBeyondTheKnownOnes` · CA-C017-2 `CheckShape_WithACodeThatIsNotKnown_Rejects`, `Emit_WithACauseThatIsNotKnown_Throws` · CA-C017-3 `Die_WithACauseOfTheBaseGame_StoresItsStableCode` y `DeprivationDeathTests`. Los tres cumplidos. Soak: aplazado (no hay línea base).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DieCommand, DieHandler, LifecycleDailyProcess, DeprivationDeath
1. `DeathCauses.IsKnown` repite el rango 1-4 de `CodeOf`/`IdOf` — Consecuencia: una quinta causa habría que añadirla en tres sitios — Propuesta: deuda (disparador: causas definidas en datos o de mods).

## Dependencias
- Depende de: historia 006
- Desbloquea: cierre de la 006; códecs de la cola

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
