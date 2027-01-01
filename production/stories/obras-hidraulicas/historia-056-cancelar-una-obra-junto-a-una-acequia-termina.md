# Historia 056: Cancelar una obra junto a una acequia termina

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M1 (serio)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1314-056
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Cancelar una obra empezada junto a una acequia puede dejar el encargo en «Cerrando» para siempre: el talud de cierre alcanza una celda bloqueada, el tramo se rechaza con `CellBlocked` y se vuelve a mandar en cada paso. Detalle y escenario: [revisión](../../informes/revisiones/modulo-obras-hidraulicas-2027-01-01.md), M1.
**Especificación**: `mundo/terraformacion` (aprobada), regla 12 («Cerrando siempre termina»).
**ADR**: ADR-0020 (aprobado).
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] Un cierre por corte cuyo talud alcanza una celda de acequia acaba en Cancelado; ese borde queda como escalón abierto y la acequia no cambia. Test antes, en rojo (el encargo sigue en Cerrando).
- [ ] Lo mismo con un cierre por relleno.
- [ ] Lo mismo con el encargo de un camino, que usa el mismo cierre.

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/World/Terraforming/ClosingSurroundings.cs
- src/Simulation/Session/SessionTerraforming.cs
Tests: junto a los de cierre y `SessionRoadOverDitch*`.

## Fuera de alcance
- Quitar acequias (053). El texto de la regla 12 (se propone aparte).

## Qué cambia en el hash, la huella y el soak
Puede cambiar el hash: hash con río; soak si cambia.

## Dependencias
- Depende de: —.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~ADitch"` (3 fallan):
- `CancelClosingTests.Cancel_AClosingCutThatReachesADitch_LeavesThatBorderOpenAndEnds`: `Assert.Equal() Failure: Expected: Cancelled, Actual: Closing`
- `CancelClosingTests.Cancel_AClosingFillThatReachesADitch_LeavesThatBorderOpenAndEnds`: ídem
- `SessionClosingBesideDitchTests.Cancel_ARoadOrderBesideADitch_Ends`: ídem
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
