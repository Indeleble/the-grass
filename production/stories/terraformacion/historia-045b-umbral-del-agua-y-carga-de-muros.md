# Historia 045b: Una sola fuente para el umbral del agua y carga de muros validada

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-26) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores M2 y M3 de la revisión r353 (`2026-12-19-terraformacion-revision-independiente.md`), que la 045 no pudo hacer: con el código actual tocaban 6 archivos de producción (regla de parar en más de 5). Recuento de la sesión r382.
> **Especificación**: `mundo/terraformacion` (aprobada) · **ADR**: ADR-0001 (aprobado)
> **Rama**: sesion/r867-terra-045b · **Última actualización**: 2026-12-26

## Criterios de aceptación
- [x] CA-H045b-1 (M2): la fórmula del umbral de entrada al agua vive en un solo sitio, una función estática de `Stockpiles` (milímetros visibles + histéresis en milímetros). La usan `Stockpiles` (`:61`), `UnderwaterProcess.EntersAtMm` (`:34-35`, que conserva su firma; `ClosingSurroundings` sigue llamándola y no cambia) y `CellExtractionQuery` (`:26-27`, que hoy redondea la suma). Unifica el redondeo (cada sumando por separado, como `Stockpiles`): con los valores de `data/` no cambia nada, pero con fracciones de milímetro el umbral de `CellExtractionQuery` cambia 1 mm (con `visible_min_depth_m` = 0,0504 y `underwater_hysteresis_m` = 0,0204, hoy 71 mm y después 70 mm). Test antes con esos valores: con 70 mm de agua la extracción debe rechazarse y hoy se acepta. Los de `Underwater`, `CellExtraction` y `CancelClosing` siguen en verde. No se cambian constructores: quitar `parameters` de esos dos obligaría a tocar `SessionTerraforming.cs` (6.º archivo).
- [x] CA-H045b-2 (M3): la carga de muros comprueba que el tramo de cada sección exista y sea de muro; un guardado corrupto da «guardado dañado» y no cambia nada. `Walls.ReadRows` no ve los segmentos, así que la comprobación va en `WorkOrders.Saving.cs:58-64`, antes de `Restore` (los ids y las tareas están en `Segments.SavedRows`; los tramos de obra nunca se borran y demoler quita la sección del muro, así que un guardado sano la pasa), para que una carga fallida no deje el estado a medias (test: carga con un tramo inexistente y otra con un tramo que no es de muro; el estado queda igual que antes). El tramo, además, es del mismo encargo que el muro (tercer caso del test: tramo de muro de otro encargo). «Guardado dañado» es `InvalidDataException`; «el estado queda igual» se comprueba con el hash del destino antes y después, como `A_truncated_section_is_rejected_wherever_it_is_cut_and_changes_nothing`.
- [x] CA-H045b-3: `The_hash_of_a_state_already_covered_has_not_changed` (`WorkOrdersSavingTests`) pasa sin que esta historia toque su valor fijado, y el punto del día 1 12:00 no cambia. M2 y M3, con su test antes.

## Archivos
Producción: 4, contados contra `af97825f` (r789): `Stockpiles.cs`, `UnderwaterProcess.cs`, `CellExtractionQuery.cs`, `WorkOrders.Saving.cs`. Tests no cuentan.

## Dependencias
Después de la 045 (mismos archivos de reservas) integrada, y después de la 050b (mismo `WorkOrders.Saving.cs`). Registro: `hallazgos-abiertos.md` (r353, M2 y M3).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors en commits aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WorkOrdersSavingTests|FullyQualifiedName~CellExtractionTests"`: 4 con error, 53 superadas):
```
CellExtractionTests.Ask_WithFractionsOfAMillimetreInTheData_EntersTheWaterWhereTheStockpilesDo(depthMm: 70, accepted: False)
  Assert.Equal() Failure: Values differ. Expected: False, Actual: True
WorkOrdersSavingTests.A_wall_section_whose_segment_is_not_a_wall_of_its_order_is_rejected_and_changes_nothing(segment: 99 | 2 | 3)
  Assert.Throws() Failure: No exception was thrown. Expected: typeof(System.IO.InvalidDataException)
```
**Verde final**: Terraformación rápida (952) antes de seguir; al final, para las dos historias de la rama: `dotnet build TheGrass.sln` con 0 advertencias; rápidas `Category!=Slow`, 12 687 superadas, 0 con error y 5 omitidas (Simulation.Tests 3266 + 6894, Presentation.Tests 2527); lenta de `World.Terraforming` (1) en verde; `dotnet format --verify-no-changes` sobre las carpetas tocadas, sin cambios; `comprobar-premisas.ps1`, sin hallazgos. SimCli `--seed 1 --days 1`: día 1 12:00 = `1622e6deff71784a`, igual que `baseline-s1-d10.json`. `The_hash_of_a_state_already_covered_has_not_changed` pasa sin tocar su valor.

Tests: CA-1, `Ask_WithFractionsOfAMillimetreInTheData_EntersTheWaterWhereTheStockpilesDo` (69 mm se acepta, 70 mm se rechaza); CA-2, `A_wall_section_whose_segment_is_not_a_wall_of_its_order_is_rejected_and_changes_nothing` (tramo inexistente, de corte y de muro de otro encargo) y `A_wall_section_with_its_own_segment_is_loaded` (el mismo guardado con su tramo carga).

Decisión propia: la función recibe la profundidad visible ya en milímetros (`Stockpiles.EntersWaterAtMm(int, TerraformingParameters)`), porque `UnderwaterProcess` solo tiene ese valor; `Stockpiles.Millimetres` pasa a `internal` para que `CellExtractionQuery` convierta igual.

**Arreglo H1 de la previa r869** (CA-H045b-2): la carga exige además que cada tramo sea de una sola sección y de la celda de esta. **Fallo inicial** (`--filter "FullyQualifiedName~WorkOrdersSavingTests|FullyQualifiedName~RockStoneTests"`: 4 con error, 2 de ellos de H1, 35 superadas):
```
WorkOrdersSavingTests.A_segment_of_two_wall_sections_is_rejected_and_changes_nothing
WorkOrdersSavingTests.A_wall_section_whose_segment_is_of_another_cell_is_rejected_and_changes_nothing
  Assert.Throws() Failure: No exception was thrown. Expected: typeof(System.IO.InvalidDataException)
```
**Verde final** (vale también para H2): `World.Terraforming` entera, 961 superadas; rápidas de la solución, 12 691 superadas, 0 con error y 5 omitidas; `dotnet format --verify-no-changes` sin cambios; día 1 12:00 = `1622e6deff71784a`.

## Revisión de código
Fecha: 2026-12-26 · Autorrevisión, falta el repaso de la independiente · Veredicto: APPROVED · Archivos: los 4 previstos
Sin hallazgos. La conversión a milímetros queda en un solo sitio; la comprobación va antes de `Restore` y usa búsqueda binaria sobre identificadores que `TableImport` exige ascendentes. Deuda: ninguna EXACTA; TD-503 y TD-511 (CARPETA), disparador no cumplido por esta rama.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
