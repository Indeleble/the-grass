# Historia 013: La ocupación que no se deriva entra en el hash y en el guardado

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha (2026-12-25)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S (Opus: toca hash y guardado)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20
> **Origen**: hallazgo S1 (serio) de `production/informes/revisiones/retro-nucleo-2026-12-20.md`; cierra TD-390, cuyo disparador se cumplió con terraformación 010a (2026-12-13).

> El título es el del hallazgo. Con la opción B (CA-H013-4) el bit `NoWalking` de un montón **no** entra en el hash ni en el guardado como dato propio: se reconstruye al cargar.

## Contexto
El bit que cierra una celda al paso (`NoWalking`) lo escribe `TerrainGrid.SetNoWalking` (`TerrainGrid.cs:171-183`) desde los montones de tierra (`Stockpiles.OccupancyOf`, `StockpileCommands.cs:180-183`, `ApplySegmentHandler.cs:143,248`). No entra en `TerrainGridHashing.LiveState` (`:21-29`) ni en `TerrainGridSaving` (`:37-55`; `RebuildDerived` `:58-66` solo rehace el bit de acequia), y `StockpilesSaving.RebuildDerived` (`:36-38`) estaba vacío. Tras guardar y cargar, las celdas de un montón lleno quedaban abiertas y `RouteGrid.cs:291` y `StepPassability.cs:111` dejaban pasar por ellas. El hash no cambiaba, así que ni el soak ni «carga y compara» lo veían.

## Criterios de aceptación
- [x] CA-H013-1: dado un montón con tierra que cierra las celdas C, guardar y cargar deja `Occupancy(C)` con `NoWalking` (test que fallaba por aserción: la celda quedaba abierta).
- [x] CA-H013-2: vaciar el montón cambia el hash: la ocupación derivada del contenido se refleja en el hash a través de lo guardado (el contenido del montón, en recursos), sin ser dato propio. Además, «reconstruido = incremental» (ADR-0008:396): la ocupación de todas las celdas de la partida cargada es la de la jugada.
- [x] CA-H013-3: el formato no cambia: la rejilla sigue en la versión 2 y los montones en la 1; cerrar una celda al cargar no cambia la exportación ni el hash de la rejilla ni anota cambios (test que lo fija; se cumple solo).
- [x] CA-H013-4: decidido **B** (2026-12-20, la principal aplica la recomendada, sin tocar ADR). `[PREGUNTA: aplicada la recomendada B, ADR sin cambios]` El bit `NoWalking` de un montón es derivado de lo que ya se guarda (celdas del montón y su contenido); no se guarda ni entra en el hash como dato propio (ADR-0008 D10 y D11, ADR-0012 D4). Quien posee los montones vuelve a poner el bit al cargar, en `RebuildDerived`, sin anotar cambios, igual que el bit de acequia.
- [ ] CA-H013-5: el hash de la partida de SimCli del día 1 se mide antes y después y se anota. **Queda para la principal.** Se espera sin cambio: el formato no cambia y la ocupación no entra en el hash.

## Decisión de CA-H013-4 (histórico del bloqueo, r448, 2026-12-20)
La sesión se paró antes de la fase de TDD porque la opción A (la de la ficha y TD-390: guardar y hashear el bit en la rejilla) contradecía ADR-0008 D10 (`adr-0008-rejilla-del-terreno.md:225`, la ocupación derivada de entidades no se guarda), D11 (`:228`, los derivables no entran en el hash) y ADR-0012 D4 (`adr-0012-guardado-y-carga.md:91`), y guardaría dos veces lo mismo. La principal eligió B, que cumple los ADR tal como están.

## Implementación (B)
- `TerrainGridSaving.cs`: interfaz `ILoadedWalkingClosures` (cerrar celdas al cargar, sin anotar cambios), implementada de forma explícita por `TerrainGrid`. Rechaza con `InvalidDataException` una celda fuera del mapa. Va en este archivo y no en `TerrainGrid.cs`, que ya pasa de 300 líneas (TD-348).
- `Stockpiles.cs`: el constructor recibe `ILoadedWalkingClosures`, no la rejilla concreta. Así `Stockpiles` no puede cavar ni rellenar (TD-344).
- `StockpilesSaving.cs`: `RebuildDerived` comprueba que cada montón tenga su sitio en recursos (si no, `InvalidDataException`: guardado dañado) y cierra `ClosedCells()`.
- `SessionTerraforming.cs`: pasa `_terrain`.
- Producción: 4 archivos. Tests: 12 ajustados a la firma (2 de `Presentation.Tests`, con un doble sin efecto) y 4 con tests nuevos.

## Archivos
Producción: `src/Simulation/World/Terrain/TerrainGridSaving.cs`, `src/Simulation/World/Terraforming/Stockpiles.cs`, `src/Simulation/World/Terraforming/StockpilesSaving.cs`, `src/Simulation/Session/SessionTerraforming.cs`.

## Dependencias
Ninguna. Cierra TD-390 (con B).

## Evidencias
**Fallo inicial**
- CA-H013-1 (`f7e1a2be`), `SessionTerraformingTests.AFullStockpile_SavedAndLoaded_KeepsItsCellsClosedToWalking`: `Assert.All() Failure: 1 out of 1 items … CellIndex { Value = 496 } … Assert.True() Failure Expected: True Actual: False` en la línea 144 (la partida cargada); la aserción de la jugada (línea 143) pasa.
- CA-H013-2, `TheOccupancyOfALoadedGame_IsThatOfThePlayedOne`: con `RebuildDerived` sin cerrar celdas (cambio temporal, deshecho antes del commit `1da8c23d`), `Assert.Equal() Failure: Collections differ … (pos 496) Expected: […, NoWalking, …] Actual: […, None, …]`. `EmptyingAFullStockpile_ChangesTheHash` pasa desde el principio: fija que el contenido entra en el hash.
- CA-H013-3 (`6f8fc309`): tests que fijan el formato; pasan desde el principio (el criterio se cumple solo).
- Revisión (`dca72674`): `ACellOffTheMapClosedOnALoad_IsRejectedAsDamaged` → `Expected: typeof(System.IO.InvalidDataException) Actual: typeof(System.IndexOutOfRangeException)`; `A_load_of_a_stockpile_whose_site_is_not_there_is_rejected_as_damaged` → `Expected: typeof(System.IO.InvalidDataException) Actual: typeof(System.Collections.Generic.KeyNotFoundException)`.

**Verde final** (sobre `89ea47aa`)
- Rápidas de la solución (`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`): Presentation.Tests 1881/1881; Simulation.Tests 8759/8759; 0 fallos.
- Lentas de lo tocado: `Category=Slow&FullyQualifiedName~Simulation.Tests.Session` 30/30; `~Simulation.Tests.World` no tiene lentas.
- `dotnet format --verify-no-changes` limpio; `tools/comprobar-premisas.ps1`: sin hallazgos; `HashBeforeSaving` de los montones sin cambio.
- Soak: no se pasa en la sesión. CA-H013-5 (hash de SimCli del día 1) queda para la principal.

## Revisión de código
Autorrevisión (filtro sin modelo pasado antes: premisas y batería rápida). Falta la revisión independiente previa a integrar.
- **Arquitectura y determinismo:** sin Godot; sin azar ni reloj. `ClosedCells()` va en orden de celda; `ILoadedWalkingClosures` solo pone el bit, así que el orden no afecta al resultado. No se anotan cambios: las versiones de los trozos, que se guardan, no se mueven (CA-H013-3 lo fija).
- **ADR:** cumple ADR-0008 D10/D11 y ADR-0012 D4 (lo derivable no se guarda y se reconstruye en `RebuildDerived`, con su test «reconstruido = incremental»).
- **Arreglado en la rama (medio):** un guardado dañado (celda de montón fuera del mapa, o montón sin sitio en recursos) hacía saltar `IndexOutOfRangeException` o `KeyNotFoundException` en `RebuildDerived`. `WorldLoader.cs:49` solo captura `InvalidDataException`, así que la carga reventaba en vez de decir «guardado dañado». Ahora se lanza `InvalidDataException` (`dca72674` test, `89ea47aa` fix).
- **Superficie pública (menor, aceptada):** `ILoadedWalkingClosures` es pública porque `Presentation.Tests` construye `Stockpiles` y no ve lo interno de `Simulation`. La implementación explícita evita que se llame sin convertir el tipo a propósito. Fuera de una carga, las celdas se cierran con comandos a través del editor.
- **Riesgo latente (para la principal, no es un defecto de hoy):** `StateSectionSet.Restore` llama a `RebuildDerived` en orden ordinal de `SystemId` (`SimulationWorld.cs:55-59`), y `roads.passability` va antes que `world.terraforming.stockpiles`. `Passability.RebuildDerived` (`Passability.cs:88-104`) lee `NoWalking` de la rejilla para reconstruir `RouteGrid` (`RouteGrid.cs:291`). Hoy `Passability` no está montada en la partida (nadie fuera de `Roads/` la construye), pero cuando se monte, la rejilla de rutas cargada dejará pasar por los montones. Hace falta orden entre las reconstrucciones o una segunda pasada; ADR-0012 no fija ese orden.
- Umbrales: métodos cortos; `TerrainGrid.cs` no crece (313 líneas, TD-348).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (la principal mide el hash del día 1, CA-H013-5)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
