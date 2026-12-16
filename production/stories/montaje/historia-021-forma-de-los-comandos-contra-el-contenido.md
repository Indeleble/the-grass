# Historia 021: La comprobación de forma de los comandos de recursos valida el contenido

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r30-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada)
**Requisitos**: TR-mods-005, TR-guardado-002
**ADR**: ADR-0029 (aprobado), D3; ADR-0003 (aprobado), D2; ADR-0012 (aprobado)
**Resumen del ADR**: la forma se comprueba al emitir, sin leer el estado; lo que no está bien montado falla en su sitio y no horas después. El contenido no es estado, así que la comprobación puede mirarlo.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: hallazgo I-1 de `production/informes/revisiones/codigo-montaje-2026-12-12.md`
**Comprobado en el código (2026-12-12)**: `ReservationCommands.CheckAmount` (`ReservationCommands.cs:101`) solo mira `Discrete.IsDefault`, la cantidad y el grupo. `LotVariantCodec.Write`, `StockFlowCodec.Write` y la forma de retorno de `ResourceCommandCodecs` lanzan `InvalidOperationException` al escribir lo que no nombra nada. `RejectingUnsetArrays` (`CommandTypeRegistry.cs:140`) no mira dentro de `LotVariant`. Un fallo de forma lanza `ArgumentException` **al emitir** (`CommandQueue.Route`, `ModCommandScope`): no hay resultado rechazado; lo que lanza un mod dentro de su suscriptor lo aísla `ModHost`. `CellIndex` no admite negativos, así que las celdas no tienen este hueco.

## Criterios de aceptación
- [x] CA-MON021-1: GIVEN cualquiera de los nueve comandos con variante (`enter`, `enter_loose`, `leave`, `reserve`, `cancel_reservation`, `release_commitment`, `pick_up`, `deliver`, `enter_transit`) WHEN la variante trae un recurso que no está en la tabla, discretos de más, de menos o fuera de rango, `Continuous` sin asignar, o continuos desordenados, repetidos o no continuos THEN emitirlo lanza `ArgumentException` con el ID del comando y no entra en la cola. — `ResourceCommandShapeTests.Emit_AVariantThatNamesNothing_…`, `…_AVariantOfTheContent_IsQueued`
- [x] CA-MON021-2: GIVEN `enter`, `enter_loose`, `leave` o `enter_transit` con un `StockFlowKey` que no nombra ningún flujo declarado THEN lanza al emitir. El valor `default` («sin tipo») sigue pasando la forma y lo rechaza el dueño con `MissingType`. — `ResourceCommandShapeTests.Emit_AStockFlowKeyThatNamesNoFlow_…`, `…_NoStockFlow_PassesTheShape`
- [x] CA-MON021-3: GIVEN `leave` con una forma de retorno que no está en su tabla THEN lanza al emitir; sin forma sigue pasando. — `ResourceCommandShapeTests.Emit_AReturnFormOutsideItsTable_…`, `…_AnExitWithoutReturnForm_PassesTheShape`
- [x] CA-MON021-4: GIVEN una cola con los comandos válidos de la historia 002 WHEN se intentan emitir además, por `ModCommandScope`, los inválidos de CA-1 a CA-3 THEN el hash y el guardado de la frontera no lanzan y son iguales a los de la cola sin esos intentos. — `ResourceCommandShapeTests.QueueState_AfterRefusedCommandsOfAMod_…`
- [x] CA-MON021-5: los tests de `EntryAndExitTests` que hoy esperan `UnknownType` por una clave no declarada, `WrongReturnForm` por una forma inexistente o `MalformedLot` por recurso o discreto inexistentes pasan a esperar la excepción al emitir. `MalformedLot` por sumas de más o de menos no cambia. — `EntryAndExitTests.Emit_AnUnknownFlowOrReturnForm_Throws`, `…Apply_EntryOfALotThatCannotBe_…`

## Notas de implementación
- La misma comprobación la usan el códec y la forma: un método en `LotVariantCodec` y otro en `StockFlowCodec` que dicen el defecto (o nada), y `Write` los usa antes de lanzar. Sin lista duplicada de reglas.
- `Register` de las tres familias recibe lo que necesita: los códecs de variante y flujo y la tabla de formas de retorno. La raíz (010a) se los pasa.
- `[PREGUNTA: aplicada la recomendada: forma inválida = excepción al emitir, como el resto de comprobaciones de forma (ADR-0003 D2), en vez de rechazo en la fase de aplicación. `UnknownType` queda para lo que declara el dueño del flujo, que la forma no mira]`.

## Fuera de alcance
- Registrar en la raíz (010a). La forma del guardado por ordinales y alias (TD de ADR-0012 D1 y D11).

## Archivos
- src/Simulation/Resources/LotVariantCodec.cs (`FlawOf`)
- src/Simulation/Resources/StockFlowCodec.cs (`FlawOf`)
- src/Simulation/Resources/ReservationCommands.cs
- src/Simulation/Resources/ResourceCommands.cs
- src/Simulation/Resources/TransferCommands.cs
- tests/Simulation.Tests/Resources/ResourceCommandShapeTests.cs (nuevo); ajustes en EntryAndExitTests, LoosePileTests, RandomResourceGame, RemovedStorageTests, ReservationTests, ResourceCommandCodecsTests y TransferTests

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~ResourceCommandShapeTests|FullyQualifiedName~EntryAndExitTests"`, con `Register` recibiendo ya los códecs y la tabla sin usarlos:
- `ResourceCommandShapeTests.Emit_AVariantThatNamesNothing_…` (12 defectos), `Emit_AStockFlowKeyThatNamesNoFlow_…`, `Emit_AReturnFormOutsideItsTable_…`, `QueueState_AfterRefusedCommandsOfAMod_…` y `EntryAndExitTests.Emit_AnUnknownFlowOrReturnForm_Throws`
- En todos: `Assert.Throws() Failure: No exception was thrown`
**Verde final** (lo rellena /dev-story):
`dotnet build` sin warnings · `dotnet format --verify-no-changes` OK · `dotnet test TheGrass.sln` sobre el código final (cecb31a2):
- Presentation: 1119 pasan, 0 fallan. Simulation: 6802 pasan, **14 fallan**, 1 omitido.
- Los 14 son de `GameDayClockTests` y no son de esta historia: la rama sale de 9ac39391, que tiene el test e19123c1 (D7) sin su implementación; esta (4ad1b89c) entró en `main` después. Repetir la batería al integrar.
## Decisiones y desviaciones
- `CheckShape` de cada comando conserva su firma; la comprobación contra el contenido se compone en `Register` (`CommandRulesScanner` enlaza `CheckShape` con un solo parámetro).
- La forma de retorno se comprueba con `returnForms.Contains` en `Register`, sin método en un códec.
- Sin soak (no hay línea base hasta 017).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los cinco de `src` de arriba
1. El diagnóstico de una variante con un vector sin asignar culpaba a un recurso existente — Consecuencia: quien escribe un mod busca el error donde no está — Propuesta: arreglado en cecb31a2
2. La forma reserva memoria en cada emisión (`LotVariantCodec.DiscreteOf`, antes solo al escribir) — Consecuencia: posible presión de memoria con muchos colonos — Propuesta: medir con SimCli (soak de 017)

## Dependencias
- Depende de: 002.
- Desbloquea: 010a.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
