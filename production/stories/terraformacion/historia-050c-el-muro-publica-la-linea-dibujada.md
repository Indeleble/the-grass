# Historia 050c: El muro guarda y publica la línea dibujada

> **Épica**: terraformacion · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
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
- [x] CA-H050c-1: un muro en oblicuo terminado publica trozos que, seguidos, van de `From` a `To` sin huecos ni solapes, con una longitud que no divide exacto. Fallo inicial: la aserción del trozo publicado (hoy no hay línea; se dejan primero las firmas). — `Finished_AnObliqueWall_…`, `Finished_AVeryLongLine_…`
- [x] CA-H050c-2: demoler una sección quita su trozo y no mueve los demás; una celda sin sección (D101) deja su hueco. — `Finished_ADemolishedSection_…`, `Finished_ACellWithoutASection_…`
- [x] CA-H050c-3: el comando ida y vuelta conserva `Line`, también en un lote; un pedido de la versión 7 se lee sin ella. `ConfirmWorkOrder.FaultOfWall` rechaza, con la forma del comando, una línea que en su eje mayor mide menos de 1 mm por celda (incluye `From` = `To`), y la carga aplica la misma regla: ningún trozo publicado queda sin longitud. `Register_DeclaresTerraformingConfirm` pasa a la versión 8. — `Codec_*`, `CheckShape_*`, `WallPlan_CarriesTheLineOfTheOrder`
- [x] CA-H050c-4: guardar y cargar conserva la línea y el hash; un guardado de la versión 2 de la sección (bytes fijados en el test) se lee sin línea. La versión desconocida pasa a 4. El informe dice los dos valores de `The_hash_of_a_state_already_covered_has_not_changed`. — `WorkOrdersSavingTests`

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

**Verde final** (`ea2c53ff`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`, 12.331 pasan (2.492 de presentación y 9.839 de simulación), 0 fallan, 1 omitido. Lentas de `Terraforming`: 13 pasan. Build sin warnings y `dotnet format --verify-no-changes` limpio.
- SimCli `--seed 1`, día 1 12:00: `85950f9b58720786`, sin cambios (la ejecución se paró después de ese punto).
- `The_hash_of_a_state_already_covered_has_not_changed`: de `8304791397642363678` a `12938589065813515063`.
- `The_saved_bytes_have_not_changed` (CA-T040-7): de `8F39FCC6…11FF5C03B1E8AA` a `D9A20E76…CA6456F3499DB9`. Los dos cambios son por la marca de línea de cada muro y la versión 3.

**Fallo inicial del arreglo de la carga** (`e1aff7fa`): `A_wall_whose_sections_do_not_follow_its_cells_is_rejected`, dos casos: `Assert.Throws() Failure: No exception was thrown`.

**Deuda** (`tools/comprobar-deuda.ps1 -Rama`): ninguna EXACTA. De las de carpeta, TD-503 (previsión de horas de acopios) y TD-511 (vaciar un acopio) no cumplen su disparador: la historia no toca acopios. Las demás están cerradas u obsoletas.

**Fallo inicial del arreglo H1** (`7c3286d0`): 5 fallan, 39 pasan. `CheckShape_ALineShorterThanAMillimetrePerCell_IsRejected` (tres casos): `Assert.NotNull() Failure: Value is null`. `A_line_shorter_than_a_millimetre_per_cell_is_rejected_and_changes_nothing` ((1, 1) y (0, −1)): `Assert.Throws() Failure: No exception was thrown`.

**Verde final tras H1**: rápidas de la solución, 12.339 pasan (2.492 de presentación y 9.847 de simulación), 0 fallan, 1 omitido; lentas de `Terraforming`, 13 pasan; `dotnet format --verify-no-changes` limpio. El hash no cambia: el arreglo solo rechaza.

## Desviaciones
- Un sexto archivo de test, `WorkOrdersStableHashTests.cs`, reclamado durante la sesión por el valor fijado del guardado.
- La carga rechaza además un muro cuyas secciones no siguen el orden de sus celdas: el trozo de línea sale de esa posición.

## Revisión de código
Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos; batería en verde. Revisión propia (la independiente queda pendiente):
- Determinismo: enteros en 64 bits, sin colecciones sin orden. La línea se escribe igual en el comando y en el guardado.
- Compatibilidad: el comando v7 y la sección v2 se leen sin línea.
- Defecto encontrado y corregido: la carga no comprobaba el orden de las secciones (`ea2c53ff`).
- H1 de la previa (`r835`), corregido: una línea de menos milímetros que celdas publicaba trozos con `From` = `To`. `WallStretch.HasAPieceForEach` se comprueba al confirmar (`wall_too_low`) y al cargar.
- Los muros previstos (`WorkOrderValidation`) no llevan línea: la historia solo publica los terminados.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
