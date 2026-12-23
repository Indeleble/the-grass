# Historia 093: El comando de terreno lleva la huella de lo que el jugador vio

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r728: escrita desde TD-462)

## Contexto
**Origen**: TD-462. `terraforming.confirm` no lleva huella, y ADR-0003 D7 y ADR-0016 D7 la piden: el dueño recalcula al aplicar y, si no coincide, rechaza entero con «el resultado ha cambiado».
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 4 (confirmar y revalidar); `mundo/terraformacion` (aprobada), regla 16 (jugador, mods y modo de validación mandan el mismo comando).
**Requisitos**: TR-trazado-002, TR-trazado-010.
**ADR**: ADR-0003 (aprobado), D7 y D11; ADR-0016 (aprobado), D7 («Confirmar») y D8.
**Resumen del ADR**: la herramienta revalida antes de enviar; el comando sale con la huella (hash de 64 bits con el escritor del estado) y el dueño la recalcula con la misma función sobre el estado real.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `3a6dfe3d`)
- `ConfirmWorkOrderCommand(Area, Walls, Batch)`, versión 5, sin huella (`ConfirmWorkOrder.cs:12-27`).
- `ConfirmWorkOrderHandler.Validate` solo comprueba que el encargo sea construible (`ConfirmWorkOrderHandler.cs:12-16`): si el terreno cambió entre la captura y la aplicación y sigue siendo construible, se aplica con otro trabajo u otra huella de celdas, sin avisar.
- La revalidación de la herramienta (088b) se hace sobre la publicación más reciente, que va por detrás del paso en que se aplica: no cubre esa ventana (ADR-0016, opción 1 de D7: «lo cubre la huella»).
- Caminos ya lo hace: `BuildRoadHandler.cs:34-39` y `BuildRoadCodecs.cs:32-50`.
- El dueño no puede usar `PlanEvaluation.Fingerprint()` del evaluador: el comando lleva celdas resueltas, no trazos. La huella se calcula sobre `WorkOrderEvaluation`, que dan igual el estado (`WorkOrderValidation`) y la captura (`CaptureEarthworksReader.cs:43-44`).

## Reglas que fija esta historia
- **Una sola función** `WorkOrderFingerprint.Of(evaluaciones)`, usada por `CommandOf` (sobre la captura) y por el manejador (sobre el estado). Escribe con `CanonicalWriter`, por cada parte y en orden: código de motivo, trabajo en ms y celdas de la huella (con su recuento) `[PREGUNTA: aplicada la recomendada: trabajo y celdas, sin volúmenes por sustrato; el dueño no necesita el catálogo y un cambio de material o de cota cambia el trabajo, y uno de taludes las celdas]`.
- **La huella es opcional en el comando** (`default` = no nace de una vista previa): entonces solo se valida el estado, como hoy `[PREGUNTA: aplicada la recomendada: mods, modo de validación y tests no tienen vista previa (regla 16); quien arma el comando desde la herramienta es `CommandOf`, que siempre la pone]`. Es distinto de caminos, que la exige.
- Una huella válida que no coincide se rechaza entera con `RejectionReasons.ResultChanged`, y manda sobre el motivo de no construible (mismo orden que en caminos).

## Criterios de aceptación
- [ ] Test antes que la implementación (aserción que falla: el comando se acepta): con el comando de `CommandOf`, si antes de aplicarlo cambia la cota de una celda de la zanja de modo que el encargo sigue siendo construible con otro trabajo, se rechaza con `ResultChanged` y no se crea ningún encargo.
- [ ] Cambia solo la huella de celdas (un talud más o menos) con el mismo trabajo: `WorkOrderFingerprint.Of` da otro valor (test directo con dos evaluaciones construidas a mano); y un motivo distinto, también.
- [ ] Sin cambios entre la evaluación y la aplicación: se acepta. Un cambio del terreno fuera de la huella del encargo no lo rechaza.
- [ ] `CommandOf` sobre una captura y el manejador sobre el estado del que sale dan la misma huella (con los lectores de captura que ya usa `CaptureTerraformingReaderTests`).
- [ ] Un comando sin huella (`default`) se comporta como hoy; los tests existentes de confirmación siguen en verde sin ponerla.
- [ ] Lote: con huella, se calcula sobre las evaluaciones de todas las partes en orden (`WorkOrderBatch.EvaluateAll`); un cambio en la segunda parte rechaza el lote entero.
- [ ] Códec versión 6: la huella va al final (validez y valor); ida y vuelta da el mismo comando; los bytes de las versiones 1 a 5 se siguen leyendo, sin huella.
- [ ] Un plano que no cava nada (`Area` vacía) sale de `CommandOf` sin huella y lo sigue rechazando la forma del comando, sin excepción.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/World/Terraforming/WorkOrderFingerprint.cs (nuevo)
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs (`Fingerprint` en el comando; versión 6)
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderHandler.cs
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (`CommandOf` pone la huella)

Tests: `tests/Simulation.Tests/World/Terraforming/ConfirmWorkOrderFingerprintTests.cs` (nuevo) y los que escriben a mano los bytes o la versión de `terraforming.confirm` (`ConfirmWorkOrderTests`, `WallTests`, `WorkOrderBatchTests`).

## Fuera de alcance
- La revalidación en la herramienta (088b) y el texto del rechazo: `RoadRejectionTexts.StatusOf` ya traduce `ResultChanged`.
- Exigir la huella a las órdenes de origen Jugador.
- Huella en los lotes, el muro libre o el relleno desde sus herramientas (089a, 088d): sus `CommandOf` la pondrán con la misma función.
- La demolición de muros y la cancelación.

## Deuda
- Paga **TD-462**. `comprobar-deuda.ps1` se pasa al empezar con estos 5 archivos.

## Qué cambia en el hash, la huella, el guardado y el soak
- **Guardado y registro de órdenes:** `terraforming.confirm` pasa a la versión 6 (un byte de validez y 8 de valor al final). Lo guardado con versiones anteriores se lee sin huella.
- **Hash:** el estado no gana campos. Cambian los bytes de un comando pendiente o registrado; `SimCli` no envía este comando hoy, así que el punto del día 1 12:00 debe quedar igual (comprobarlo).
- **Huella de confirmación:** nueva para terreno; la de `PlanEvaluation` (la que compara la vista) no cambia.
- **Soak:** toca la partida solo al confirmar; basta el punto del día 1 12:00 con hash igual (`sesiones.md`, «Soak más rápido»).

## Dependencias
- Depende de: 087 y 088d0 (integradas).
- No depende de la 088b ni toca sus archivos; la 088b la recibe sin cambios al enviar lo que da `CommandOf`. Conviene integrarla antes de la 088c.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
