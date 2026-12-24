# Historia 018b-2b-1: Planos en cola y motivo del rechazo, en la herramienta

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Capa**: Presentación
> **Tipo**: Lógica (Presentation, con test)
> **Estimación**: S
> **Rama**: sesion/r638-2b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 1 de 3 de la [018b-2b](historia-018b-2b-marca-en-cola-y-rechazo.md). Deja en `Presentation`, con tests, lo que el panel (2b-2) y la marca del mundo (2b-3) leen: qué planos están en cola y qué texto lleva el motivo de un plano que vuelve.

**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 8
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0016 (aprobado) D2 y D7; ADR-0003 (aprobado) D5 y D8; ADR-0027 (aprobado: el texto va en archivos de idioma, la presentación pone el texto del motivo)
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0027 2026-12-08
**Ensamblado**: Presentation

## Criterios de aceptación
- [x] CA-H018b2b1-1: `PlanConfirmation.Queued` da los trazos de cada orden enviada y aún sin resultado, en el orden en que se dieron, y `QueuedVersion` cambia solo cuando se añade o sale una. Test: confirmar dos planos → dos entradas en orden; aplicarse la primera → una (la segunda); rechazarse → ninguna y el plano ha vuelto. Aserción que falla con la firma vacía: «entradas = 2» frente a 0.
- [x] CA-H018b2b1-2: `RoadToolFeed` expone `Queued` (con la herramienta abierta o cerrada: la marca es de la obra) y `Outcome` (solo con la herramienta abierta, como `Summary`), y `Frame` devuelve verdadero cuando cambia `QueuedVersion` o el `Outcome`, aunque el plano no cambie. Test con la publicación que aplica la orden y con la que la rechaza.
- [x] CA-H018b2b1-3: `RoadRejectionTexts.Of(ReasonCode)` da `tools.rejected.not_buildable`, `tools.rejected.unknown_type` y `tools.rejected.result_changed` para los tres motivos de `roads.build`, `tools.rejected.withdrawn` para un plano que vuelve sin motivo (orden retirada) y `tools.rejected.other` para un código que no conoce (un mod). Test por motivo.
- [x] CA-H018b2b1-4: un fotograma sin cambios no reserva memoria: `AFrameWithNothingNew_ChangesNothing_AndAllocatesNothing` sigue en verde, con una orden en cola.

## Notas de implementación
- La lista de `Queued` se rehace solo al cambiar (al enviar y al salir una orden), no por fotograma.
- `ConfirmationOutcome` no distingue rechazada de retirada; con `Reason == ReasonCode.None` se lee como retirada `[PREGUNTA: aplicada la recomendada: sin campo nuevo en el resultado mientras la interfaz no pueda retirar]`.

## Fuera de alcance
- Mostrar nada (2b-2 y 2b-3). Retirar una orden desde la interfaz. Marca «confirmado, sin empezar».

## Archivos
- src/Presentation/Tools/PlanConfirmation.cs
- src/Presentation/Tools/RoadPlanController.cs
- src/Presentation/Tools/RoadToolFeed.cs
- src/Presentation/Tools/RoadRejectionTexts.cs (nuevo)

4 archivos de producción. Tests: `tests/Presentation.Tests/Tools/PlanConfirmationTests.cs`, `RoadToolFeedTests.cs`, `RoadRejectionTextsTests.cs` (nuevo).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (commit `7a7417a9`, firmas que compilan: `Queued` vacía, `QueuedVersion` = número en cola, `Outcome` del feed delegado, `RoadRejectionTexts.Of` vacío):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanConfirmationTests|FullyQualifiedName~RoadToolFeedTests|FullyQualifiedName~RoadRejectionTextsTests" -m:1`
```
PlanConfirmationTests.TheQueue_HoldsTheStrokesOfEachOrderSent_InOrder_UntilEachLeaves
   Assert.Equal() Failure: Values differ  Expected: 2  Actual: 0
PlanConfirmationTests.TheQueueVersion_ChangesWhenAnOrderJoinsOrLeaves_AndOnlyThen
   Assert.NotEqual() Failure: Values are equal  Expected: Not 0  Actual: 0
PlanConfirmationTests.TheQueueVersion_DoesNotRepeat_WhenTheQueueHasTheSameCountAgain
   Assert.Single() Failure: The collection was empty
RoadToolFeedTests.TheQueue_IsShownWithTheToolOpenOrClosed_AndTheOutcomeOnlyWithItOpen
   Assert.Single() Failure: The collection was empty
RoadToolFeedTests.AnOrderApplied_LeavesTheQueue_AndTheFrameSaysItChanged
   Assert.True() Failure  Expected: True  Actual: False
RoadToolFeedTests.AnOutcomeWithoutAChangeOfThePlan_IsAChangeOfTheFrame
   Assert.True() Failure  Expected: True  Actual: False
RoadToolFeedTests.AFrameWithNothingNew_AndAnOrderQueued_ChangesNothing_AndAllocatesNothing
   Assert.Single() Failure: The collection was empty
RoadRejectionTextsTests (5 casos)
   Assert.Equal() Failure: Strings differ  Expected: "tools.rejected.not_buildable" (…)  Actual: ""
Con error: 12, Superado: 42, Total: 54
```
`AnOrderRejected_LeavesTheQueue_AndTheOutcomeSaysWhy` pasa ya con la firma vacía (el plano vuelve y cambia la versión; la cola vacía lo es trivialmente): protege la implementación.

**Verde final** (commit `b8c6fc10`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tools" -m:1` → Con error: 0, Superado: 493, Total: 493. Batería rápida de la solución (`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`, con la 2b-2 ya hecha): Presentation 2248 en verde; Simulation 9126 en verde y 1 fallo, `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation` («`TheGrass.Simulation.Roads.BuildRoadRejections`»): `RoadRejectionTexts` lee los códigos de motivo, valores puros. Se añade a la lista `ConfirmsARoadsPlan` de esa prueba (commit `9ba62554`) y `--filter "FullyQualifiedName~Architecture"` → 494 en verde.

## Revisión de código
Autorrevisión (`/revisar-codigo`, sin subagente) tras el filtro sin modelo (`comprobar-premisas.ps1 -Rama sesion/r638-2b`: sin hallazgos; tests de `Tools` en verde). **Aprobada**; la revisión independiente previa a integrar la reparte la principal.
- Arquitectura: todo en `Presentation`, sin Godot; nada escribe la simulación.
- La cola deja el `Dictionary` por dos listas paralelas (trazos y billete), en el orden dado: el orden de `Queued` es el de envío sin depender del orden de un diccionario. `IndexOf` sobre `CommandTicket` (record struct) no reserva.
- `Queued` es la propia lista (no una copia): solo cambia junto a `QueuedVersion`; documentado en el `summary`. Sin reservas por fotograma (CA-4 con una orden en cola, en verde).
- `RoadToolFeed.Frame` compara también el `Outcome` (por referencia: `PlanConfirmation` guarda la misma instancia mientras no cambia) y `QueuedVersion`.
- `RoadRejectionTexts.Of`: los `ReasonCode` de `BuildRoadRejections` son propiedades, no constantes, así que no caben en un `switch`; cadena de `if`, complejidad 5.
- Menor (sin arreglo): una orden retirada y una rechazada sin motivo se leen igual (`withdrawn`); es la recomendada aplicada de las notas.

## Dependencias
- Depende de: [018b-2a](historia-018b-2a-cablear-confirmar.md) integrada.
- Desbloquea: [018b-2b-2](historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md) y [018b-2b-3](historia-018b-2b-3-marca-en-cola-en-el-mundo.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
