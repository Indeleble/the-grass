# Historia 088e: Cancelar el último encargo de terreno, la lógica (que no se quede sin salida)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r921-088e
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (implementada; antes, 2026-12-24: el botón y los costes pasan a la 088e2)

## Decisión tomada (usuario, 2026-12-24)
En H3 (modo de validación, sin colonos) **sí se puede cancelar una zanja confirmada**. Se cancela solo el último encargo de la herramienta y solo mientras siga sin terminar, aunque haya empezado; se cancela al pulsar, sin diálogo; lo hecho se queda (no se rellena solo); un encargo terminado no se cancela. Acequias y edificios no cambian, y con obras y colonos no cambia nada. Motivo: una zanja que se mete en el agua se quedaba a medias para siempre y no dejaba volver a excavar en ese sitio.

## Contexto
**Origen**: hallazgo 2 de la previa r684. Una zanja que pisa el cauce es Construible sin nota (CA-71c y CA-77b) y sus cortes bajo agua «no se aplican nunca solos» en H3 (terraformación 018 fuera de H3). El encargo queda abierto y bloquea `overlaps_work_order` en sus celdas. Esta historia es lo mínimo para que el jugador no quede sin salida: **cancelar el último encargo de terreno pedido por la herramienta**, con el comando que ya existe (`CancelWorkOrderCommand`, `terraforming.cancel`, terraformación 015). No avisa de nada antes (no se predice: CA-71c/77b siguen) ni cambia lo que se puede confirmar. El botón en pantalla es la 088e2.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6 y 8 (con la excepción de terreno del cambio admin 2026-12-24); `mundo/terraformacion` (aprobada), regla de cancelación.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D9 (comando por el buzón); ADR-0011 (aprobado), `Presentation` sin Godot.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `a39f5a14`)
- La herramienta no manda lotes: `TerraformingPlanEvaluator.CommandOf` arma un solo `ConfirmWorkOrderCommand` sin `Batch`, con todos los trazos del plano en un único encargo (087; la 089b igual para el relleno).
- El resultado de `terraforming.confirm` es el id del encargo (`ConfirmWorkOrderHandler.cs:32-42`), y llega en `TrackedOrder.ResultValue`. `OrderTracker.TakeSettled` entrega cada orden una sola vez por id de herramienta: la de confirmar la recoge `TerrainConfirmation` (`TerrainPlanController.cs:375-397`).
- `PublishedEarthworks.Orders` publica id e `IsUnfinished`, **no** el estado.
- Cancelar solo vale sin empezar o empezado (`CancelWorkOrderHandler.cs:43-55`).
- `TerrainPlanController.cs` tiene 424 líneas: la lógica nueva va a `TerrainOrderCancel.cs`; en el controlador solo se enlaza.

## Criterios de aceptación
- [x] `TerrainOrderCancel` recuerda el último encargo confirmado y aceptado: solo su `ResultValue`. Test antes que la implementación (aserción que falla: tras una confirmación aceptada, `CanCancel` sigue en `false`). — `AnAcceptedConfirmation_CanBeCancelled`, `TheLastAcceptedConfirmation_IsTheOneCancelled`, `ARejectedConfirmation_LeavesTheOneAcceptedBefore`
- [x] `CanCancel` es `true` mientras ese encargo salga como sin terminar en la publicación más reciente, y `false` si ya no sale así, no hay encargo, ya se pidió cancelar o hay otra confirmación revalidándose o en cola (regla 6: ese ya no es el último; si se rechaza, vuelve a `true`). — `WithAnotherOrderQueued_…`, `WhileAConfirmationIsRevalidated_…` La publicación no distingue el cierre: en ese paso el dueño rechaza. — `AnOrderThatIsNoLongerUnfinished_CannotBeCancelled`, `WithNothingConfirmed_ThereIsNothingToCancel`, `Cancel_SendsOneCommandWithAToolIdOfItsOwn`
- [x] `Cancel()` envía exactamente un `CancelWorkOrderCommand` por `OrderTracker` con un id de herramienta propio (`terrain_cancel`), nombrando ese encargo, y deja `CanCancel` en `false`; si no se puede cancelar, no envía nada. — `Cancel_SendsOneCommandWithAToolIdOfItsOwn`
- [x] Un rechazo del dueño deja en el estado de `TerrainToolFeed` la clave `tools.cancel.rejected` (en `en` y `es`) hasta la siguiente confirmación o el siguiente cambio del plano. — `ARejectedCancel_IsSaidInTheStatus`, `TheRejectionOfACancel_GoesWithTheNext…` (2), `TheTextOfARejectedCancel_IsInEachLanguage`
- [x] `TerrainToolFeed` expone `CanCancel` y `Cancel` con la herramienta abierta (`false` y nada con ella cerrada), y `Frame` devuelve `true` cuando cambia `CanCancel` o el rechazo aunque el plano no cambie. — `WithTheToolClosed_NothingIsCancelled`, `ARejectedCancel_IsSaidInTheStatus`
- [x] `CancelWorkOrderCommand` y `WorkOrderId` se añaden a la lista de `ArchitectureTests.cs` en el commit del test que los nombra. — `Presentation_ReadsNoWorkingStateOfTheSimulation`
- [x] Cruce (práctica 5; test de caracterización en `Simulation.Tests`, con agua real): una zanja con un corte Bajo agua se cancela, pasan los pasos del cierre y las mismas celdas vuelven a ser construibles (sin `overlaps_work_order`). Incluye un plano de dos trazos en un solo encargo, con los tramos de uno terminados y los del otro no, cancelado con ese único id. — `CancelTrenchFromTheRiverTests` (lento)

## Archivos
Producción: 5 (contados contra `a39f5a14`).
- src/Presentation/Tools/TerrainOrderCancel.cs (nuevo: encargo recordado, `CanCancel`, `Cancel`, rechazo)
- src/Presentation/Tools/TerrainPlanController.cs (lo crea, le pasa la orden aceptada, la publicación y el sondeo; unas pocas líneas)
- src/Presentation/Tools/TerrainToolFeed.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

Tests: `tests/Presentation.Tests/Tools/TerrainOrderCancelTests.cs` (nuevo), `tests/Simulation.Tests/Architecture/ArchitectureTests.cs` y el de cruce en `tests/Simulation.Tests/World/Terraforming/`.

## Fuera de alcance
- El botón del panel y los textos de coste: 088e2.
- La ficha del encargo, la selección con Ctrl+clic, Supr y el diálogo de cancelar de la regla 26 y de CA-27: después de H3.
- Cancelar encargos de otras herramientas (caminos) o cualquier encargo anterior al último.
- Abrir los cortes bajo agua (terraformación 018).

## Deuda
- `comprobar-deuda.ps1`: con estos archivos, ninguna.

## Qué cambia en el hash, la huella y el soak
Nada en la simulación: el comando de cancelar ya existe. Sin soak.

## Dependencias
- Depende de: 088b (controlador), 088c (herramienta en el valle).
- Desbloquea: 088e2. Sin las dos, H3 se puede jugar pero un encargo bajo agua no tiene salida: la épica no cierra H3 sin ellas.
- En serie con: cualquier historia que toque `TerrainPlanController.cs`, `TerrainToolFeed.cs` o `data/locale/*/tools.po`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainOrderCancel" -m:1` — 12 de 12 fallan, con las firmas vacías:
- `AnAcceptedConfirmation_CanBeCancelled`: `Assert.True() Failure · Expected: True · Actual: False`.
- Los que cancelan: `System.NotImplementedException` en `TerrainToolFeed.Cancel()`.
- `TheTextOfARejectedCancel_IsInEachLanguage(en, es)`: `'tools.cancel.rejected' has no text`.

El de cruce (`CancelTrenchFromTheRiverTests`) es de caracterización: no tiene fallo inicial.
**Verde final** (2026-12-27):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: presentación 2785 de 2785; simulación 10694 superados, 1 omitido, 0 fallos (este proyecto, en una segunda llamada: la primera no pudo compilarlo porque el `testhost` del hook tenía la carpeta bloqueada).
- `-c Release`: `Category=Slow&FullyQualifiedName~Tools` (presentación) 4 de 4; `CancelTrenchFromTheRiverTests` y las de arquitectura, en verde.
- `dotnet format --verify-no-changes`: sin cambios. `comprobar-premisas`: sin hallazgos. Sin cambios en `src/Simulation` ni en datos que entren en el hash: sin soak.
- Tras el último commit de tests (usings y un comentario): los 12 de `TerrainOrderCancel` y el de cruce, en verde.

**Arreglos de la previa (M1 y m1)**, 2026-12-27:
- Fallo inicial: 3 de 15 en `TerrainOrderCancelTests`. Los dos de M1, `Assert.DoesNotContain() Failure` (se enviaba `CancelWorkOrderCommand`); el de m1, `Expected: tools.terrain_reason.overlaps_work_order · Actual: tools.cancel.rejected`.
- Verde final: `FullyQualifiedName~Presentation.Tests.Tools`, 924 de 924.

**Decisiones propias**:
- El rechazo de una cancelación pedida antes de la última confirmación no se muestra nunca.
- Con la cancelación ya pedida, `CanCancel` sigue en `false` aunque el dueño la rechace (no hay reintento; el único motivo de rechazo es que ya no se puede).
- El rechazo de la cancelación tiene preferencia en `Status` sobre lo que diga la última confirmación, y se quita al pulsar «Confirmar» aunque no se envíe nada.
- Textos: «Not cancelled: that work can no longer be cancelled» / «No cancelado: esa obra ya no se puede cancelar».

**Deuda**: `comprobar-deuda -Rama` solo señala TD-479 (CARPETA, `tests/Simulation.Tests/Architecture`); su disparador no se cumple: no se toca la regla de los lectores ni se añade ninguno.

## Revisión de código
Pendiente de la revisión independiente (`previa-r921-088e.md`), obligatoria antes de integrar. Esta sesión solo ha pasado los filtros sin modelo de «Verde final».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible va en la 088e2)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
