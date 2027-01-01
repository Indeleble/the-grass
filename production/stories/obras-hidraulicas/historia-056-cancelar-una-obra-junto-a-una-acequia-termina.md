# Historia 056: Cancelar una obra junto a una acequia termina

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M1 (serio)
> **Estado**: Hecha (2027-01-01)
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
- [x] Un cierre por corte cuyo talud alcanza una celda de acequia acaba en Cancelado; ese borde queda como escalón abierto y la acequia no cambia. Test antes, en rojo (el encargo sigue en Cerrando). — `CancelClosingTests.Cancel_AClosingCutThatReachesADitch_LeavesThatBorderOpenAndEnds`
- [x] Lo mismo con un cierre por relleno. — `CancelClosingTests.Cancel_AClosingFillThatReachesADitch_LeavesThatBorderOpenAndEnds`
- [x] Lo mismo con el encargo de un camino, que usa el mismo cierre. — `SessionClosingBesideDitchTests.Cancel_ARoadOrderBesideADitch_Ends` (partida montada desde la raíz; el encargo se crea con grupo de camino y se cancela por `RoadWorkOrders`, sin trazar el camino)

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/World/Terraforming/ClosingSurroundings.cs
- src/Simulation/Session/SessionTerraforming.cs
- src/Simulation/World/Terraforming/ClosingBatters.cs (solo el comentario de `IsOccupied`; reclamado durante la sesión)
Tests: `World/Terraforming/CancelClosingTests.cs`, `World/Terraforming/ClosingSurroundingsTests.cs` (constructor) y `Session/SessionClosingBesideDitchTests.cs` (nuevo).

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
**Verde final** (`057a6ee9d`): `dotnet format --verify-no-changes` limpio y build sin avisos.
- Rápidas: 12.415 de simulación (1 omitido) y 4.158 de presentación pasan, 0 fallan.
- Lentas de `Session` y `World.Terraforming` en Release: 43 pasan, 0 fallan.
- SimCli con río, `--seed 1 --days 1` (Release, 8 hilos): 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, los mismos de antes; sin rechazos ni violaciones. El hash no cambia: no hace falta soak.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA.

**Decisiones propias:**
- La causa del escalón es `Treads` (pisar), sin un valor nuevo en el guardado. `[PREGUNTA: aplicada la recomendada, reutilizar Treads]`
- Si un talud alcanza la acequia, queda abierto ese borde entero; no se recorta el talud. Es lo que ya pasa con un camino o un edificio.

**Propuesta para la regla 12 de terraformación** (aprobada, no se ha tocado): en «cuando el talud pisaría un edificio, un camino o la huella de otro encargo…», añadir «o una celda junto a una acequia, que no se puede cavar ni rellenar».

## Revisión de código
Revisión independiente r1319 (2027-01-01): `production/informes/revisiones/previa-r1314-056.md`, aprobada. La frase propuesta para la regla 12 ya está en `main` (r1313): no se aplica otra vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
