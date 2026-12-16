# Historia 018: La variante de lote es un valor en los comandos de reservas

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-recursos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 12; especificación de recursos y materiales (aprobada), regla 4
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e2
**Requisitos**: TR-trazado-006
**ADR**: ADR-0003 (aprobado), D1 y D6
**Resumen del ADR**: un comando es un valor: sin campos mutables, `float`, referencias ni texto.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comandos sin referencias; igualdad y orden estables.
- Prohibido: `System.HashCode` y `string.GetHashCode()` en la simulación.
- Límite: sin presupuesto propio; las reservas no deben pasar a asignar memoria por llamada.

## Origen
Segunda de tres correcciones de los seis comandos que incumplen CA-C006-1 (historia 006). Decisión del usuario del 2026-12-11: «historia de corrección para los seis».

## Criterios de aceptación
- [ ] CA-C018-1: `LotVariant` es un valor inmutable y `ReserveCommand`, `CancelReservationCommand` y `ReleaseCommitmentCommand` no incumplen ninguna regla: sus tres entradas salen de `KnownViolations`.
- [ ] CA-C018-2: dos variantes iguales siguen siendo iguales, con el mismo orden y el mismo código de dispersión que antes.
- [ ] CA-C018-3: un comando sin variante (valor por defecto) se rechaza en la comprobación de forma.
- [ ] CA-C018-4: las reservas, los compromisos, el hash del estado de recursos y lo que se guarda de él no cambian.

## Notas de implementación
- El valor por defecto de la variante tiene los vectores sin inicializar: la comparación no puede fallar con él.
- `LeaveResourceCommand.Variant` queda resuelto por el mismo cambio: quita también su entrada.

## Fuera de alcance
- El lote y el tipo de entrada o salida (019).

## Archivos
- src/Simulation/Resources/Lot.cs
- src/Simulation/Resources/ReservationCommands.cs
- src/Simulation/Resources/ResourceSites.cs
- src/Simulation/Resources/Stock.cs
- src/Simulation/Resources/ResourceState.cs
- src/Simulation/Resources/StockQueries.cs
- tests/Simulation.Tests/Architecture/CommandRulesTests.cs
- tests/Simulation.Tests/Resources/

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation_Commands_BreakNoRule|FullyQualifiedName~ReservationTests"`: Con error 3, Superado 16: `Actual: "CancelReservationCommand.Variant: reference"`; `Variant_Default_ComparesWithoutFailing` → NullReferenceException; `Variant_OfTwoLotsAlike_…` → `IsValueType` falso.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Resources|FullyQualifiedName~CommandRules"`: 199 correctas, 0 errores; build sin warnings.

Criterios: CA-C018-1 `Simulation_Commands_BreakNoRuleBeyondTheKnownOnes` · CA-C018-2 `Variant_OfTwoLotsAlike_…` · CA-C018-3 `Emit_AMalformedCommand_Throws` · CA-C018-4 `ResourceStateRoundTripTests`, `ReservationTests` (sin cambios en la escritura). Archivos reales: `Lot.cs` y `ReservationCommands.cs`; los demás de la lista no necesitaron cambios. Soak aplazado.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED · Archivos: Lot.cs, ReservationCommands.cs

## Dependencias
- Depende de: historia 006
- Desbloquea: historia 019; cierre de la 006

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
