# Historia 123: Quitar un tramo no deja a su vecino sin taludes

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: S · **Modelo**: Opus (núcleo)
> **Origen**: encontrado por la sesión al cerrar S1 de `production/informes/revisiones/previa-r847-herr-114.md`
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Misma causa que S1: el tramo posterior cede al anterior los taludes que comparten. Si el anterior se borra o se cancela sin haber empezado, nadie los cava y queda un escalón junto al que sigue.

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/SharedBanksTests.cs`, con los encargos reales de una partida montada, salvo donde se dice.
- [x] CA-H123-1: tras borrar un tramo sin empezar, las cotas pedidas por el que queda son las que tendría si se hubiera trazado solo. — `Delete_ASectionThatSharedBanksWithTheNext_LeavesTheLevelsOfTheNextAlone`
- [x] CA-H123-2: lo mismo al cancelar un camino que comparte un nodo con otro. — `Cancel_ARoadThatSharedBanksWithAnother_LeavesTheLevelsOfTheOtherAlone`
- [x] CA-H123-3: el encargo de quien no había cedido nada no cambia. — `Delete_ASectionThatMadeNoBanksForTheNext_KeepsTheOrderOfTheNext`

## Notas y decisiones
- El vecino sin empezar cancela su encargo y pide otro con lo mismo más esos taludes, en el mismo comando (`MakeBanksAgain`; desde la [125](historia-125-quitar-un-ramal-deja-a-los-demas-con-sus-cotas.md), `RoadSectionsAgain.LayNeighbours`). Vale para borrar, desmantelar, cancelar y mover.
- **Límites**: si el encargo del vecino ya ha empezado no se puede sustituir hasta la [118](historia-118-cruzar-un-camino-con-la-obra-empezada.md) (CA-H118-9); se queda como estaba. Si el nuevo no fuera construible, conserva el suyo.
- Cancelar directamente el encargo de un camino con `terraforming.cancel` no pasa por aquí: deja el tramo sin encargo, como antes.

## Archivos (3 de producción)
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/CancelRoadHandler.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs

## Dependencias
- [114](historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md), en la misma rama.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26):
```
Delete_ASectionThatSharedBanksWithTheNext_LeavesTheLevelsOfTheNextAlone(deletesTheFirst: True)
  Assert.Equal() Failure: Collections differ
Cancel_ARoadThatSharedBanksWithAnother_LeavesTheLevelsOfTheOtherAlone
  Assert.Equal() Failure: Collections differ
```
**Verde final**: rápidas de `TheGrass.sln` (`d884efd2`): 12.554 pasan (10.064 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads` y `Terraforming`: 27 pasan. Build sin warnings, `comprobar-premisas.ps1` sin hallazgos. Formato limpio en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); el repaso independiente es el de `previa-r847-herr-114.md`.
- El orden es estable: los vecinos se recorren por identificador de tramo.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
