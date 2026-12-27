# Historia 089a: Evaluador del relleno por área

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-27)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r946-089a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r946-089a, implementada)

## Contexto
**Origen**: plan del MVP, H3, y decisión del usuario del 2026-12-23: la zanja va primero y en modo lineal; **rellenar por área** viene después. Es la rama `Fill` + `Area` del evaluador de la 087: un polígono por clics y una cota objetivo absoluta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 5, 17, 18 (modo área por polígono, borde con talud) y 19 (cota única); `mundo/terraformacion` (aprobada), reglas 1, 8, 11 y 14.
**Pruebas**: CA-57 (la parte de rellenar), CA-18 (con rellenar), CA-77b.
**Requisitos**: TR-terra-011 (resto), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D5, D8 y D9; ADR-0003 (aprobado), D2 y D7.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `052469a5`)
- `GridResolve.ShapeCells(polygon, cellsX, cellsZ)` (`src/Simulation/Geometry/GridResolve.cs:26`) resuelve un polígono a filas de celdas; `TerraformingPlanEvaluator` (087) ya tiene `Evaluate` y `CommandOf` para la zanja. Cualquier otra acción o forma lanza `NotSupportedException` (`TerraformingPlanEvaluator.cs:171-176`).
- Los costes son `terraforming_work`, `terraforming_cut:<sustrato>` y `terraforming_stone` (`:106-117`): **no hay coste de tierra de relleno**, aunque `SegmentVolumes.Fill` ya da el volumen (sin sustrato).

## Criterios de aceptación
- [x] CA-57 (rellenar): un área con celdas a 99, 100 y 101 m y objetivo 100 m solo cambia la de 99; la de 100 nunca. Test antes que la implementación (aserción que falla: las celdas del comando armado no son las esperadas). — `CommandOf_AnAreaAt99And100And101FilledTo100_ChangesOnlyTheOneAt99`
- [x] CA-18 (rellenar): un relleno de 10 × 10 m con objetivo 85,00 o 90,00 sobre llano a 90,00 da una sola parte No construible con `plan_changes_nothing`; con 90,01, Construible con coste: `terraforming_work` y un coste nuevo `terraforming_fill` (tierra que necesita, en cm³, total y sin sustrato). La zanja no lo añade. `[PREGUNTA: aplicada la recomendada: la regla 5 pide el balance por sustrato, pero al trazar un relleno no se sabe qué tierra llegará (terraformación, regla 8), así que la tierra necesaria va en una sola cifra; lo excavado sí va por sustrato]` — `Evaluate_AFillAtOrUnderTheGround_ChangesNothing, Evaluate_AFillACentimetreOverTheGround_CostsTheWorkAndTheEarthItNeeds, Evaluate_ATrench_HasNoEarthToBring`
- [x] Contorno degenerado: menos de 3 vértices, un área que no cubre ninguna celda o un área entera fuera del mapa da `plan_changes_nothing`, nunca una excepción (invariante I1). — `Evaluate_ADegenerateArea_GivesOneNotBuildablePartThatSaysSo`
- [x] Mismos valores al confirmar: `CommandOf` da las celdas y la cota evaluadas, y aplicado en modo validación el encargo sale con la misma huella y trabajo. — `CommandOf_AFillConfirmed_GivesAnOrderWithTheFingerprintFootprintAndWorkOfTheEvaluation`
- [x] CA-77b: un relleno que cruza una rambla seca es Construible, sin motivo ni nota por el agua. — `Evaluate_AFillAcrossADryWadi_IsBuildableWithoutAnyNote`
- [x] Varios polígonos: una parte por polígono, en su orden; una celda compartida entra una sola vez; un polígono que no cambia nada es su propia parte `plan_changes_nothing` sin anular a los demás. El ancho del plano no se lee. — `CommandOf_SeveralAreas_GivesAPartEachAndTheSharedCellsOnceAtTheHighestLevel, CommandOf_AFill_DoesNotReadTheWidth`
- [x] Determinismo: el mismo plano sobre la misma captura da las mismas celdas, en orden ascendente, y los mismos costes. — `Evaluate_TheSameFillTwice_GivesTheSameCellsInAscendingOrderAndTheSameCosts`
- [x] Con los vértices del área separados 0,1 m (el mínimo del rango de `min_terrain_point_spacing_m`, historia 091), el área se evalúa sin excepción. Si falla por la separación, la sesión para y avisa: habría que subir el mínimo del esquema de la 091. — `CommandOf_AnAreaWithItsVerticesATenthOfAMetreApart_GivesItsCells`
- [x] La rama de la zanja no cambia: sus tests de la 087 siguen en verde. Excavar por área y rellenar en línea siguen sin admitirse. — `los tests de la 087 en verde; Evaluate_AnActionOrFormWithoutItsStory_IsNotSupported`

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (rama `Fill` + `Area`)
- src/Presentation/Tools/CostTexts.cs (usa la constante `FillCost` en vez del literal)
Tests: `tests/Simulation.Tests/World/Terraforming/TerraformingPlanEvaluatorTests.Area.cs` (casos nuevos); `TerraformingPlanEvaluatorTests.cs` pasa a `partial`.

## Fuera de alcance
- Excavar y nivelar por área, rectángulo, borde con muro, plano inclinado, terraza, respetar caminos (fuera de H3 `[PREGUNTA: aplicada la recomendada]`). Rellenar en modo lineal (un terraplén como un camino): no lo pide H3.

## Deuda
- `comprobar-deuda.ps1`: CARPETA en `World/Terraforming/` (la lista de la 087); ningún disparador se cumple aquí.

## Qué cambia en el hash, la huella y el soak
Nada en el estado. Sin soak.

## Dependencias
- Depende de: 087.
- Desbloquea: 089b.
- En paralelo con: 088b, 088b2, 088b3, 088c (otros archivos). En serie con 088d (mismo evaluador).

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerraformingPlanEvaluatorTests" -m:1`, con la rama `Fill` + `Area` devolviendo un área vacía: 10 fallan, 56 pasan. Entre ellos:
- `CommandOf_AnAreaAt99And100And101FilledTo100_ChangesOnlyTheOneAt99`: `Assert.Equal() Failure: Collections differ … Expected: [CellIndex { Value = 1162 }, …] Actual: []`.
- `Evaluate_AFillACentimetreOverTheGround_CostsTheWorkAndTheEarthItNeeds`: `Expected: Buildable Actual: NotBuildable`.
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` 0 avisos; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"`: 2972 de Presentation y 10725 de Simulation pasan (1 omitido); `dotnet test tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Terraforming"`: 14 pasan. Sin SimCli ni hash: la partida sin ventana no evalúa planes y no cambia el estado.

**Decisiones propias**
- `[PREGUNTA: aplicada la recomendada: donde dos polígonos comparten una celda con cotas distintas, gana la más alta (como en la zanja gana el fondo más bajo)]`
- `[PREGUNTA: aplicada la recomendada: rellenar no avisa de las celdas que ya están a la cota o por encima; el glosario solo tiene `segment_not_excavated`, de la zanja]`

## Revisión de código
Autorrevisión de la sesión que implementa (2026-12-27); la revisión independiente antes de integrar sigue pendiente.
- Arquitectura y determinismo: solo `Simulation` pura; celdas en `SortedDictionary`; sin valores de diseño nuevos. `tools/comprobar-premisas.ps1` (dentro de `comprobar-antes-de-revisar.ps1`): sin hallazgos.
- Arreglado en la sesión: un `using` sin uso en los tests nuevos; el literal `terraforming_fill` de `CostTexts`; los nombres `TrenchPlan`/`TrenchStroke`, que ya no describían lo que son.
- Apuntado, no solucionable aquí: `CostTexts` tiene el literal `terraforming_wall:` porque ningún evaluador da aún ese coste; destino: historia 088d (mismo evaluador, muro).
- Deuda de carpeta: TD-503 y TD-511, disparador no cumplido (no se tocan muros demolidos ni acopios).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
