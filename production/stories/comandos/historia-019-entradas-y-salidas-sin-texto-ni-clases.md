# Historia 019: Las entradas y salidas de recursos sin texto ni clases

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-recursos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 12; especificación de recursos y materiales (aprobada), regla 6
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e2
**Requisitos**: TR-trazado-006
**ADR**: ADR-0003 (aprobado), D1, D6 y D10
**Resumen del ADR**: un comando es un valor sin texto ni referencias; cada tipo de entrada o salida tiene un dueño declarado al arrancar.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los IDs de texto se convierten a enteros al arrancar, en orden estable.
- Prohibido: que el orden de registro decida un número.
- Límite: sin presupuesto propio.

## Origen
Tercera de tres correcciones de los seis comandos que incumplen CA-C006-1 (historia 006). Decisión del usuario del 2026-12-11: «historia de corrección para los seis».

## Criterios de aceptación
- [ ] CA-C019-1: `EnterResourceCommand` y `LeaveResourceCommand` no incumplen ninguna regla y `KnownViolations` queda vacía.
- [ ] CA-C019-2: el tipo de entrada o salida viaja como un entero estable, que no depende del orden en que se declaran los dueños; el valor por defecto sigue siendo «sin tipo» y se rechaza.
- [ ] CA-C019-3: la entrada de un lote conserva cantidad y sumas de los atributos continuos exactamente.
- [ ] CA-C019-4: las razones de rechazo y los registros de entradas y salidas no cambian; los diagnósticos siguen nombrando el tipo por su ID de texto.
- [ ] CA-006: la historia 006 puede marcar CA-C006-1 como cumplido.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` El entero se asigna al cerrar las declaraciones, en orden ordinal del ID de texto, como el resto de contenidos.
- El comando de entrada lleva variante, cantidad y sumas; el manejador reconstruye el lote con las mismas comprobaciones.

## Fuera de alcance
- Los códecs de estos comandos para el guardado de la cola.

## Archivos
- src/Simulation/Commands/StockFlowId.cs
- src/Simulation/Commands/StockFlowOwners.cs
- src/Simulation/Resources/ResourceOwnership.cs
- src/Simulation/Resources/ResourceCommands.cs
- src/Simulation/Resources/Lot.cs
- tests/Simulation.Tests/Architecture/CommandRulesTests.cs
- tests/Simulation.Tests/Resources/ y los de comandos que declaren dueños

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation_Commands_BreakNoRule|FullyQualifiedName~StockFlowOwnersTests"`: Con error 5, Superado 29: `Simulation_Commands_BreakNoRuleBeyondTheKnownOnes` (lista vacía) y los cuatro `KeyOf_…` (`NotImplementedException`).
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Resources|FullyQualifiedName~CommandRules|FullyQualifiedName~StockFlow"`: 235 correctas, 0 errores; build sin warnings. Segundo ciclo (lote imposible): rojo `Apply_EntryOfALotThatCannotBe_IsRejected` 4 de 4, verde después.

Criterios: CA-C019-1 `Simulation_Commands_BreakNoRuleBeyondTheKnownOnes` · CA-C019-2 `KeyOf_…` · CA-C019-3 `Apply_EntryOfALotWithContinuousAttributes_KeepsItsAmountAndSums` · CA-C019-4 `EntryAndExitTests` y `StockFlowOwnersTests` · CA-006 anotado en la historia 006. Soak aplazado. Archivos reales: los cinco de la lista más `ResourceState.cs` (6).

**Desviaciones y decisiones:**
- `[PREGUNTA: aplicada la recomendada]` Razón de rechazo nueva `ResourceFlowRejections.MalformedLot` (12): como el comando ya no lleva un `Lot`, puede describir uno imposible. Las razones anteriores no cambian.
- `ResourceCommands.Handle` recibe `ResourceState` en lugar de `ResourceSites` (el manejador necesita el catálogo); `ResourceCommands.Entry` construye el comando desde un `Lot`.
- Quien monte la partida tiene que llamar a `StockFlowOwners.Close()` antes de pedir `KeyOf`.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: StockFlowId, StockFlowOwners, ResourceOwnership, ResourceCommands, Lot, ResourceState
1. El manejador de entrada construye el lote dos veces (validar y aplicar), con asignaciones — Consecuencia: coste por entrada cuando haya producción continua — Propuesta: deuda (disparador: primera medición de rendimiento con producción por paso).

## Dependencias
- Depende de: historia 018
- Desbloquea: cierre de la 006; códecs de los comandos de recursos

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
