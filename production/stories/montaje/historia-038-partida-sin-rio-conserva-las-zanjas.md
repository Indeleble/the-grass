# Historia 038: La partida sin río no pierde las zanjas

> **Épica**: montaje · **Estado**: Descartada (2026-12-25: ya resuelta por la [hidrología 032a](../hidrologia/historia-032a-humedad-subpaso-normal.md); `RiverlessWaterSolver` usa `WaterStepInput.WithoutRiver()`, un `this with { RiverInflows = [] }` que conserva `ChannelEdits` y cualquier campo nuevo. TD-492 cerrada. No se ejecuta) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A20 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-492
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada) · **ADR**: ADR-0029 (aprobado) D7, ADR-0020 (aprobado) D1
> **Cambia la simulación**: solo en partidas sin río (tests y SimCli, D104) con zanjas.

## Defecto comprobado en el código
`Session/SessionWater.cs`, `RiverlessWaterSolver.BeginStep` copia la entrada campo a campo (`ElevationEdits`, `Withdrawals`, `Transfers`, `Deposits`, `Rain`, `Outlets`) y **olvida `ChannelEdits`** (`WaterStepInput.cs:45`): en una partida sin río las zanjas no llegan al solver.

## Criterios de aceptación
- [ ] CA-H038-1: con un `ChannelEdit` en la entrada, el solver envuelto por `WithoutRiver` lo recibe. Hoy falla: recibe cero.
- [ ] CA-H038-2: un test recorre por reflexión las propiedades de `WaterStepInput` y todas salvo `RiverInflows` llegan al solver envuelto (así un campo nuevo no se pierde sin avisar). Hoy falla por `ChannelEdits`.
- [ ] CA-H038-3: `RiverInflows` sigue sin llegar.

## Puntos de la tanda que NO se sostienen (se quitan)
- **TD-439**: `SubstepsPerNaturalDay` de la cabecera no se lee, pero nadie en producción crea un `SaveHeader` ni un `SoilSubstepPlanner`: no es observable. Ficha [hidrología 055](../hidrologia/historia-055-la-carga-respeta-los-subpasos-guardados.md).
- **TD-486**: la carga recibe un `SessionRequest` con sus puertos, donde el anfitrión puede dar el solver de GPU, y `Game` no carga partidas todavía. Ficha [039](historia-039-la-carga-en-game-usa-el-solver-de-gpu.md).
- **TD-517**: que la partida no reciba el mapa entero no es un error observable sin consumidor. Ficha [040](historia-040-la-partida-recibe-el-mapa-generado.md).

## Archivos (2)
`Water/WaterStepInput.cs` (copia sin río junto a los campos), `Session/SessionWater.cs`. El doble `DryRiverSolver` de `tests/Simulation.Tests/Session/SessionFixture.cs` usa la misma copia.

## Dependencias
Ninguna: la 037 no toca estos archivos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
