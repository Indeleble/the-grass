# Historia 089a: Evaluador del relleno por área

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r946-089a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r723, previa r724: tierra del relleno sin sustrato, marcada)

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
- [ ] CA-57 (rellenar): un área con celdas a 99, 100 y 101 m y objetivo 100 m solo cambia la de 99; la de 100 nunca. Test antes que la implementación (aserción que falla: las celdas del comando armado no son las esperadas).
- [ ] CA-18 (rellenar): un relleno de 10 × 10 m con objetivo 85,00 o 90,00 sobre llano a 90,00 da una sola parte No construible con `plan_changes_nothing`; con 90,01, Construible con coste: `terraforming_work` y un coste nuevo `terraforming_fill` (tierra que necesita, en cm³, total y sin sustrato). La zanja no lo añade. `[PREGUNTA: aplicada la recomendada: la regla 5 pide el balance por sustrato, pero al trazar un relleno no se sabe qué tierra llegará (terraformación, regla 8), así que la tierra necesaria va en una sola cifra; lo excavado sí va por sustrato]`
- [ ] Contorno degenerado: menos de 3 vértices, un área que no cubre ninguna celda o un área entera fuera del mapa da `plan_changes_nothing`, nunca una excepción (invariante I1).
- [ ] Mismos valores al confirmar: `CommandOf` da las celdas y la cota evaluadas, y aplicado en modo validación el encargo sale con la misma huella y trabajo.
- [ ] CA-77b: un relleno que cruza una rambla seca es Construible, sin motivo ni nota por el agua.
- [ ] Varios polígonos: una parte por polígono, en su orden; una celda compartida entra una sola vez; un polígono que no cambia nada es su propia parte `plan_changes_nothing` sin anular a los demás. El ancho del plano no se lee.
- [ ] Determinismo: el mismo plano sobre la misma captura da las mismas celdas, en orden ascendente, y los mismos costes.
- [ ] Con los vértices del área separados 0,1 m (el mínimo del rango de `min_terrain_point_spacing_m`, historia 091), el área se evalúa sin excepción. Si falla por la separación, la sesión para y avisa: habría que subir el mínimo del esquema de la 091.
- [ ] La rama de la zanja no cambia: sus tests de la 087 siguen en verde. Excavar por área y rellenar en línea siguen sin admitirse.

## Archivos
Producción: 1 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (rama `Fill` + `Area`)
Tests: `tests/Simulation.Tests/World/Terraforming/TerraformingPlanEvaluatorTests.cs` (casos nuevos).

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
