# Historia 047: La piedra de un muro parado se libera

> **Épica**: terraformacion · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A2 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-505, TD-510
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 4 · **ADR**: ADR-0016 (aprobado), D8
> **Cambia la simulación**: solo al emitir el comando, que hoy nadie emite (latente).

## Defecto comprobado en el código
`CommittedEarth.cs:~414-452`, `ReleaseStalledEarthHandler.Validate` exige `IsAwaitingEarth`: un muro parado se rechaza con `SegmentRejections.NotPending`, y `Apply` solo libera tierra. La regla 4 dice que la piedra se compromete y se libera «de la misma forma».

## Criterios de aceptación
- [x] CA-H047-1: con todos los muros **de piedra** del grupo (regla 4 de la especificación) parados `dias_atasco_aviso` y ningún corte pendiente, `release_stalled_earth` sobre un muro libera su piedra reservada. Hoy falla: se rechaza `NotPending` (`CommittedEarth.cs:~414-452`).
- [x] CA-H047-2: con un corte pendiente o algún muro de piedra del grupo sin parar, la piedra no se libera. Debe quedar en verde.
- [x] CA-H047-4 (revisión previa): la piedra comprometida queda libre en cuanto ningún muro **de piedra** del grupo está sin material, también al reservar, aplicar o cancelar, aunque quede uno de madera pendiente.
- [x] CA-H047-3: el comportamiento con rellenos no cambia (tests de hoy en verde).

## Puntos de la tanda que NO se sostienen (se quitan)
- **TD-511**: la regla 5 dice que «vaciar» del jugador solo acarrea lo libre (`StockpileCommands.cs:201-225`); el tramo de vaciado de un acopio pisado ya lo mueve todo.
- **TD-509**: `CancelWorkOrderHandler.cs:82` ya llama a `CommittedEarth.ReleaseIfUnwanted` (la cancelación de caminos pasa por ahí); la tierra solo se queda si otros rellenos la esperan, como pide la especificación. Obsoleta.

## Archivos (6)
1. `World/Terraforming/ReleaseStalledEarth.cs` (nuevo): primero, en un commit `refactor(...)`, se mueven comando, codec y manejador (TD-510).
2. `World/Terraforming/CommittedEarth.cs`.
3. `Session/SessionTerraforming.cs`: el manejador recibe `TerraformingParameters` para saber qué muros son de piedra (arreglo de la revisión previa).
4. `World/Terraforming/ApplySegmentHandler.cs`, `CancelWorkOrderHandler.cs` y `ReserveEarth.cs`: pasan los parámetros a `CommittedEarth.ReleaseIfUnwanted` (segundo arreglo de la revisión previa, aprobado en esta rama).

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (`521d6204`; 3 rojos de 13 en `WallMaterialReservationTests`):
- CA-1, `Release_AWallStalledMoreThanTheDays_FreesTheCommittedStone` (dos filas): `Assert.True(outcome.Applied)` falla, porque un muro se rechaza con `NotPending`.
- CA-1, `Release_EveryWallOfTheOrderStalled_FreesTheCommittedStone`: la piedra sigue comprometida.
- CA-2 (`Release_WithAWallOfTheOrderThatIsNotStalled_KeepsTheStone`, `Release_AWallWhileACutOfTheOrderIsPending_KeepsTheStone`) ya en verde, como pide la ficha. CA-3: los tests de rellenos de `CommittedEarthTests` y `RoadWorkOrderTests`.

**Verde final** (`140be88a`): rápidas de la solución 9735 + 2492 en verde (1 omitido); lentas de `Terraforming` 13/13. SimCli `--seed 1 --days 1` (Release): 12:00 `85950f9b58720786`, 24:00 `6a4b46b6f363a794`, sin infracciones de conservación.

**Arreglo de la revisión previa** (un muro de madera sin parar retenía la piedra):
- Fallo inicial (`802bd999`; 1 rojo de 15 en `WallMaterialReservationTests`): `Release_WithStoneAndWoodWalls_OnlyTheStoneWallsHoldTheStone(stalledWall: 0)`, `Assert.Equal` esperaba 0 y había 10 000 000 cm³ comprometidos. La otra fila (solo para la madera) ya estaba en verde.
- Verde final (`cf18744d`): rápidas de la solución 9737 + 2492 en verde (1 omitido). Sin repetir SimCli: el comando sigue sin emitirse.

**Segundo arreglo de la revisión previa** (CA-H047-4: un muro de madera pendiente retenía la piedra en `ReleaseIfUnwanted`):
- Fallo inicial (`a74ac4f1`; 3 rojos de 19 en `WallMaterialReservationTests`): `Reserve_TheLastStoneWall_…` y `Apply_AWallOfStoneAndWoodWalls_…(built: 0)`, `Assert.Equal` esperaba (0, 12 000 000) y había (10 000 000, 2 000 000) cm³ comprometidos y libres; `Cancel_TheOrderOfTheStoneWallOfABatch_…` esperaba 12 000 000 libres y había 2 000 000.
- Verde final (`ea6c2787`): `World.Terraforming` y `Session` 1151 en verde, lentas incluidas; rápidas de la solución 9741 + 2492 en verde (1 omitido). SimCli `--seed 1 --days 1` (Release): 12:00 `85950f9b58720786`, 24:00 `6a4b46b6f363a794`, iguales que antes y sin infracciones de conservación.

El comando y su bytes no cambian. `StalledFill` pasa a `StalledSegment` y `Fills` a `Stalled` en un commit aparte (`1ceae816`), porque ya nombra también muros.

## Revisión de código
Autorrevisión de la sesión (2026-12-26), tras `comprobar-premisas.ps1` (sin hallazgos). No sustituye a la revisión independiente previa.
- La tierra y la piedra se liberan cada una solo si todos los que la esperan están parados; con un corte pendiente, ninguna.
- La piedra solo mira los muros de piedra (regla 4): un muro de madera sin parar no la retiene. Cierra el hallazgo menor de la revisión previa.
- `CommittedEarth.ReleaseIfUnwanted` mira también solo los muros de piedra. Repasados todos los recuentos de muros de `CommittedEarth.cs`: `WantedStone`, `ReleaseIfUnwanted` y la liberación por atasco usan ahora el mismo `AwaitingStoneWalls`; `AwaitingWalls`, que ignoraba el material, ya no existe. `IsAwaitingMaterial` no distingue material a propósito: dice si un tramo espera el suyo, no cuenta piedra.
- `WantedStone` deja de contar los encargos cancelados, como ya hacía `WantedEarth`; al cancelar, sus tramos pasan a cancelados, así que el resultado no cambia.
- Sin hallazgos serios ni medios.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
