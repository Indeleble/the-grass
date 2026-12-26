# Historia 050c: El muro guarda y publica la línea dibujada

> **Épica**: terraformacion · **Estado**: En curso · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: decisión del usuario del 2026-12-25 («el muro construido se dibuja igual que el alzado previo, pero sólido», siguiendo la línea; la del 2026-12-24: «Que siga la línea que se dibuja»)
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 9 y 9a · **ADR**: ADR-0016, ADR-0010, ADR-0012 (aprobados)

## Problema
El muro terminado solo publica celda, base, coronación y orientación (`StandingWall`). Con eso la vista no puede saber por dónde iba la línea dibujada.

## Diseño (técnico)
- `WallStretch(Mm2 From, Mm2 To)`: el tramo recto dibujado. `WallLine` gana `WallStretch? Line` como propiedad `init`, sin cambiar su deconstrucción; pasa a `PlannedWall` y se guarda con el muro (`Walls`).
- `StandingWalls.Finished` da a cada `StandingWall` **su trozo** de la línea: con `n` = celdas del muro y `k` = posición de la celda de la sección, del punto `k/n` al `(k+1)/n` de `From`–`To` (enteros en 64 bits; los trozos vecinos comparten punto). Cuentan las celdas sin sección y las demolidas: los demás trozos no se mueven.
- `EarthworksPublisher` no cambia: ya publica y compara los `StandingWall`.
- Sin línea (pedido sin ella o guardado anterior), `StandingWall.Line` es nulo.

## Criterios de aceptación
- [ ] CA-H050c-1: un muro en oblicuo terminado publica trozos que, seguidos, van de `From` a `To` sin huecos ni solapes, con una longitud que no divide exacto. Fallo inicial: la aserción del trozo publicado (hoy no hay línea; se dejan primero las firmas).
- [ ] CA-H050c-2: demoler una sección quita su trozo y no mueve los demás; una celda sin sección (D101) deja su hueco.
- [ ] CA-H050c-3: el comando ida y vuelta conserva `Line`, también en un lote; un pedido de la versión 7 se lee sin ella. `ConfirmWorkOrder.FaultOfWall` rechaza, con la forma del comando, una línea con `From` = `To`. `Register_DeclaresTerraformingConfirm` pasa a la versión 8.
- [ ] CA-H050c-4: guardar y cargar conserva la línea y el hash; un guardado de la versión 2 de la sección (bytes fijados en el test) se lee sin línea. La versión desconocida pasa a 4. El informe dice los dos valores de `The_hash_of_a_state_already_covered_has_not_changed`.

## Archivos
Producción: 5 (≤ 5), contados contra `63ec7d7e`; todos en `src/Simulation/World/Terraforming/`.
- `Walls.cs` (`WallStretch`, `WallLine`, `PlannedWall`, `Wall`, columna, escritura y lectura)
- `WallSupport.cs` (`StandingWall.Line` y el trozo de cada sección)
- `ConfirmWorkOrderCodec.cs` (versión 8 del comando)
- `ConfirmWorkOrder.cs` (versión declarada y `FaultOfWall`)
- `WorkOrders.Saving.cs` (versión 3 de la sección; la versión leída llega a `Walls.ReadRows`)

Un sexto archivo: parar y consultar.

## Guardado, hash y soak
La línea es estado: se guarda y entra en el hash (`WriteRows` sirve a los dos). Sin muros las filas no cambian, pero la versión de la sección puede mover el hash: la sesión comprueba el punto del día 1 12:00 y lo dice. SimCli no confirma encargos: sin soak propio si el punto no cambia.

## Fuera de alcance
Quien rellena `Line` desde el plano ([088d](../herramientas-de-trazado/historia-088d-muro-libre-para-embalsar.md)) y quien la dibuja ([088d4](../herramientas-de-trazado/historia-088d4-el-muro-levantado-se-ve.md), [088d4b](../herramientas-de-trazado/historia-088d4b-el-muro-levantado-se-dibuja.md)).

## Dependencias
[050b](historia-050b-el-muro-levantado-conserva-su-largo.md) (`Walls.cs`, `WorkOrders.Saving.cs`, versión 2 de la sección). Va antes de la 088d.
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `Walls.cs`: 030-2, 031, 032-2, 033, 034, 037, 038, 050 y 050b; `WallSupport.cs`: 035 y 039; `ConfirmWorkOrder.cs` y su códec: 014b-1, 034 y 050; `WorkOrders.Saving.cs`: 045b y 050b.

## Evidencias
**Fallo inicial** (firmas sin comportamiento; `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WallPublishedLineTests|FullyQualifiedName~WorkOrdersSavingTests|FullyQualifiedName~ConfirmWorkOrderTests" -m:1`): 12 fallan, 51 pasan. Aserciones:
- `WallPublishedLineTests.Finished_AnObliqueWall_…`, `…ACellWithoutASection…`, `…ADemolishedSection…`: `Assert.Equal() Failure: Collections differ` (se esperaban los trozos; salen `null`).
- `CheckShape_ALineWhoseEndsAreTheSamePoint_IsRejected`: `Assert.NotNull() Failure: Value is null`.
- `WorkOrdersSavingTests.A_wall_keeps_its_line_…`: `Expected: WallStretch {…} Actual: null`.
- `ConfirmWorkOrderTests.Register_DeclaresTerraformingConfirm`: `Expected: 8 Actual: 7`.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
