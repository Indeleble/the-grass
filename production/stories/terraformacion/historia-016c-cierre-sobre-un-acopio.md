# Historia 016c: Un cierre que pisa un acopio lo vacía antes

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Partida en 016c-1 ([el vaciado en un encargo](historia-016c-1-el-vaciado-en-un-encargo.md), Implementada) y 016c-2 ([el cierre usa el vaciado](historia-016c-2-el-cierre-usa-el-vaciado.md), Implementada); este archivo queda como índice (2026-12-15)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/terraformacion-016c-cierre-sobre-un-acopio
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016 (ver [índice](historia-016-cierres-y-escalon-abierto.md)); es el cableado del vaciado que dejó sin cablear la 026.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 5 y 12
**Pruebas**: `pruebas.md`: CA-94h
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation

## Criterios de aceptación
- [ ] CA-94h: un cierre que pisaría un acopio con contenido, sin agua, se encarga con su tramo de vaciado antes de los que lo tocan (`SegmentOrder`, `WorkOrderValidation.SegmentsOf`, `ClearingOfStores`); con 70 mm de agua en el acopio el borde queda como escalón abierto por agua.

## Archivos (a confirmar al empezar; mirar `historia-026`)
- src/Simulation/World/Terraforming/SegmentOrder.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/ClosingBatterTests.cs

## Partición propuesta (sesión r188-tierra, 2026-12-15)
Al empezar se ve que el tramo `SegmentTask.Emptying` no existe más que en el enum y en la tabla de transiciones: ningún código lo crea, lo ordena ni lo aplica (`IsPendingWork` de `ApplySegmentHandler` solo admite corte, relleno, muro y derribo; `UnderwaterProcess` solo evalúa cortes; `ClosingSurroundings.IsOccupied` cuenta un acopio seco como pisada y daría escalón abierto «Treads»). Un cierre con un tramo de vaciado que nadie aplica no terminaría nunca. Hacerlo entero son 8 o más archivos de `src` y toca `ApplySegmentHandler`, fuera de las rutas reclamadas. Se propone:
- **016c-1: el tramo de vaciado en un encargo.** `SegmentOrder`, `WorkOrderValidation.SegmentsOf`/`Definition`, `ValidationModeExecutor`, `ApplySegmentHandler` (rama `Emptying` que llama a `ClearingOfStores.Clear`, aplica sus ediciones y deja el tramo en Bajo agua si `UnderWater`; recibe `ClearingOfStores`), `UnderwaterProcess` (evalúa también los vaciados). CA-94d/e de la 026, ya cumplidos como cálculo.
- **016c-2: el cierre lo usa (CA-94h).** `CancelWorkOrderHandler` (añade el vaciado antes de los tramos del cierre que pisan el acopio), `ClosingSurroundings` (un acopio seco con contenido no es pisada; con agua, escalón abierto), `WorkOrders.AddClosingSegment` si hace falta. Depende de 016c-1.
Rutas nuevas a reclamar para la 016c-1: `src/Simulation/World/Terraforming/ApplySegmentHandler.cs` y sus tests.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 016b y 026.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
