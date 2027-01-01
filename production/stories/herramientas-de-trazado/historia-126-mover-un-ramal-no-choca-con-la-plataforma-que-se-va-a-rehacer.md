# Historia 126: Mover un ramal no choca con la plataforma que se va a rehacer

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: encontrado por el barrido de la [125](historia-125-quitar-un-ramal-deja-a-los-demas-con-sus-cotas.md); hallazgo m2 de `production/informes/revisiones/previa-r847-herr-114.md`, cuarta ronda
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D4 y D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Al mover un ramal, los vecinos sin empezar renuncian a su encargo y piden otro. La vista previa no contaba con ello: rechazaba movimientos que cabían y aceptaba otros que el comando rechazaba después.

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/JunctionBranchesTests.cs`.
- [x] CA-H126-1: el barrido `EditAnyRoadsOfANode_…` (705 combinaciones) no admite ningún rechazo.
- [x] CA-H126-2: con ramales, laderas y destinos al azar, lo que acepta la vista previa del movimiento se aplica, lo que rechaza no, y se acepta todo lo que cabría dibujado de nuevo. — `Move_ARoadOfAJunctionAnywhere_…` (400 intentos, lento)
- [x] CA-H126-4: la vista previa de mover da el motivo de la terraformación que rechaza, no siempre «solape». — `PreviewMove_WhereItsBattersDoNotLand_…` (en `CutUnfinishedRoadTests.cs`)
- [x] CA-H126-3: un ramal que se une a otro vecino o lo pisa fuera del nudo sigue rechazado, también en la vista previa. — `Move_ARoadOntoTheStripOfAnotherNotBegun_IsRejected` (2 casos)

## Notas y decisiones
- `Validate` ya no hace comprobaciones propias: usa el resultado de `Preview`, que planea juntos los tramos que se mueven y los vecinos y ensaya sus encargos.
- Los 24 rechazos de CA-H126-1 los quitó la [128](historia-128-los-taludes-de-la-plataforma-son-del-nudo.md); los de CA-H126-2, esta historia y la [130](historia-130-un-ramal-corto-sigue-siendo-un-camino.md).
- `[PREGUNTA: aplicada la recomendada]` Un movimiento que uniría, cortaría o reutilizaría otro camino se rechaza con el motivo «solape», que ya tiene texto.

## Archivos (3 de producción)
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs

## Dependencias
- [128](historia-128-los-taludes-de-la-plataforma-son-del-nudo.md)

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26):
```
Move_ARoadOfAJunctionAnywhere_IsAppliedWhereverItCouldBeDrawnAfresh
  27 of 136 (cabe, vista previa, aplicado): 20 aceptados sin caber y 7 que cabían, ninguno aplicado
Move_ARoadOntoTheStripOfAnotherNotBegun_IsRejected(x: 12000, z: 35000)
  Assert.False() Failure (Expected: False, Actual: True)
```
**Verde final**: sobre `51a6a95e`, rápidas de `TheGrass.sln`: 12.585 pasan (10.095 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas. Lentas de `Roads`, `Terraforming`, `Session` y `Geometry`: 101 pasan, 0 fallan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos, formato limpio y ningún `using` sin uso en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

**Fallo inicial** de CA-H126-4 (2026-12-26, hallazgo m1 de la quinta ronda):
```
PreviewMove_WhereItsBattersDoNotLand_SaysSoAndNotThatAnOrderIsInTheWay
  Assert.Equal() Failure: Values differ
  Expected: 5   (batter_does_not_land)
  Actual:   4   (overlaps_work_order)
```
**Verde final** tras la quinta ronda: rápidas de `TheGrass.sln`: 12.586 pasan (10.096 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas. Lentas de `Roads` y `World.Terraforming`: 25 pasan, 0 fallan. `comprobar-premisas.ps1` sin hallazgos y formato limpio. SimCli (Release), semilla 1, día 1: mismos hashes que arriba. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); falta el repaso independiente de `previa-r847-herr-114.md`.
- La vista previa y el comando comparten el cálculo entero; no queda una segunda regla.
- Quinta ronda: la vista previa pregunta el motivo al ensayo (`RejectionToReplace`) solo si todas las partes se pueden construir; si no, cada una dice el suyo.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
