# Revisión previa: sesion/r536-071 (historia 071, TD-493)

> **Revisor**: r540-previa-071 (solo lectura, Opus) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r536-071` (40c6ac30..d0d0397a): `RoadTerraformingRequest.cs`, `RoadPlanSurface.cs`, `BuildRoadTests.cs`, ficha 071

## Paso 1: filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r536-071`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r536-071`: EXACTA TD-493 (la de la historia) y 10 de CARPETA. Ninguna de CARPETA ve cumplido su disparador con este cambio (coincide con la ficha).
- Batería: no la paso (solo lectura). El último registro es `baterias/2026-12-19-bateria-b.md` (PASS, cc04f63f). Me fío del Verde final de la ficha (rápidas 8933 + 2039, lentas de `Roads` 3).

## Paso 2: lo comprobado sin defecto
- **TDD**: `4737913d` (solo test y ficha) va antes de `4541ee91` (implementación). El fallo inicial anota la aserción: 864 000 000 frente a 835 200 000 (480 frente a 464 m² × 1,8 M ms) y 720 000 000 frente a 705 600 000 (400 frente a 392). La aritmética cuadra: X = 320 + 160 − 16; T = 320 + 80 − 8.
- **CA-H071-1**: X y T con `Build(plan).Applied` y `OrderedWork`. **CA-H071-3**: tramo recto en ladera. **CA-H071-4**: punto del día 1 `b8dd4e089ab7259d` (ver M1 sobre cómo lo justifica la ficha).
- **Orden de cobro**: `RoadPlanEvaluator.Evaluate:34-43` llama a `WorkOf` una vez por sección, en orden, y solo si no es `NotBuildable`. Si terraformación la rechaza, `_priced` no se toca (`RoadTerraformingRequest.cs:125`). `BuildRoadHandler.Apply:51-70` recorre secciones y partes en el mismo orden. El área de superficie no va a los encargos, así que el orden solo dice qué sección carga la celda: es coherente.
- **Estado `_priced`** (`RoadTerraformingRequest.cs:70`): cada `Evaluate`, `SurfacesOf`, `PiersOf` y manejador crea su `RoadPlanChecks`, que nunca se comparte ni se reutiliza. El hilo de la vista previa (062) usa el suyo. Solo se hacen `Contains`, `Add` y `UnionWith`, sin recorrer el conjunto: el resultado es determinista.
- **`CellsUnder`** (`RoadPlanSurface.cs:62-68`): un `ShapeCells` por cuerda más un orden y una fusión por parte (`PathFootprint.Merge`). Es lineal en celdas y no cuadrático. Las celdas salen fusionadas, así que una parte con varias cuerdas no se descuenta a sí misma. Las partes contiguas no comparten celdas por la regla semiabierta de `GridResolve.ShapeCells:15-18`. Cabe en el presupuesto de 2 ms.
- **Archivos**: 2 de producción, los declarados y reclamados (`reclamos.ps1 -Accion listar`). `RoadPlanEvaluator.cs` está reclamado y no se toca.
- **CA-H071-2 / 071b**: está bien descrita (26 s, `WorkOrderValidation.OwnCells`). Los 5 archivos de otro módulo están dentro del tope y es el usuario quien decide. Es coherente.

## Hallazgos

### M1 (medio): la ficha dice que `WorkOf` solo afecta a la vista previa, y no es así
`historia-071-….md:68` («Solo lo usa la vista previa: `BuildRoadHandler` usa `PiecesOf`, no `WorkOf`, y los encargos y el estado no cambian») y `:35` («Solo cambia la vista previa»).
En realidad `BuildRoadHandler.Validate` (`BuildRoadHandler.cs:34-38`) y `MoveNodeHandler.Validate` (`EditRoadHandlers.cs:55-59`) ejecutan `RoadPlanEvaluator.Evaluate`, y `PlanEvaluation.Fingerprint` (`PlanEvaluation.cs:84-89`) incluye los costes (`WriteCosts`). Por tanto `road_work` decide si se acepta una orden `BuildRoad` o `MoveNode` (`ResultChanged`).
- Dentro de una misma versión, la vista previa y la validación coinciden, y el test lo cubre (`Build(plan).Applied`).
- Escenario: un registro de órdenes (`OrderLogReplay`) grabado con una versión anterior con un `BuildRoad` en X lleva la huella de 480 m². Al reproducirlo con esta rama se rechaza con `ResultChanged` y el estado diverge. El punto del día 1 no lo ve si su escenario no traza cruces.

**Arreglo**: corregir las líneas 35 y 68 de la ficha. El evaluador entra en la aceptación por la huella. El hash del día 1 no cambia porque la huella se calcula con la misma versión y el escenario no tiene cruces (o lo que la sesión compruebe). Hay que anotar que los registros de órdenes con cruces grabados antes de la 071 no se reproducen igual. No hace falta tocar código.

### m2 (menor): CA-H071-3 «un plano sin cruces no cambia» no se cumple con dos secciones encadenadas en ángulo
Ocurre en `RoadTerraformingRequest.cs:130-136`.
- Escenario: sección A de (60 000, 100 000) a (100 000, 100 000) y sección B de (100 000, 100 000) a (100 000, 140 000), las dos de 4 m. Comparten la celda de centro (99 000, 101 000), que está dentro de los dos rectángulos. El plano pasa de 320 a 316 m² (2 h menos), aunque no hay cruce.
- La misma L dibujada como una sola sección con dos cuerdas sigue en 320, porque `CellsUnder` fusiona sus celdas. El precio depende de cómo se parta el trazo.

El 316 se acerca más a la unión real, así que no pido revertirlo. Pido que no quede sin decir.

**Arreglo**: añadir a «Decisiones propias» que las secciones encadenadas en ángulo también descuentan su solape y la sección única no, y bien fijarlo con un caso en el test, bien acotar CA-H071-3 a «secciones que no comparten celdas».

### m3 (menor): con caminos estrechos, el descuento por celdas enteras no es el solape
Ocurre en `RoadTerraformingRequest.cs:132-136`. El tipo admite 1,5 m (`data/logistics/roads/types.jsonc:13`) y la celda mide 2 m.
- Senda de 1,5 m a lo largo de X en z = 101 000, cruzada por un camino de 4 m en x = 100 000: se descuentan 2 celdas, 8 m², cuando el solape real es de 6 m². El plano queda por debajo de la unión.
- La misma senda en z = 100 000 (sobre la frontera de celdas) no tiene ningún centro bajo su ancho: se descuentan 0 m² frente a 6 m², el doble conteo de antes.

La nota de la ficha (`:61`) solo habla del caso oblicuo.

**Arreglo**: ampliar esa decisión al caso estrecho, con el error máximo (hasta una celda por cada celda compartida) y por qué se acepta, o acotar el descuento.

## Observación (no cuenta como hallazgo)
`RoadTerraformingRequest.cs:134`: `Count` con un predicado que llama a `cells.Add` tiene un efecto lateral. Funciona por el cortocircuito, pero un bucle explícito se leería mejor. Queda a criterio de la sesión.

## Para la principal
No cerrar TD-493 hasta que exista la ficha 071b (o una TD nueva con archivos exactos), para que los 26 s de terraformación compartida no se pierdan.

## Repaso de los arreglos (5d7c6b45..78216a62, 2026-12-21)
Solo cambian la ficha y `BuildRoadTests.cs`; el código de producción no se toca.
- **M1 cerrado.** La ficha (`:35` y «Revisión de código») dice ahora que el precio entra en la huella de `BuildRoad` y `MoveNode` y anota la consecuencia para los registros antiguos. Lo he verificado con Grep: en `tests/` y `data/` no hay ningún `BuildRoad` ni `MoveNode` grabado (`OrderLogTests`, `CommandCodecTests`, `ProcessOrderGoldenTests`, `InlineRunnerHashTests` y `DeterminismAcrossSpeedsTests` no los contienen).
- **m2 cerrado.** CA-H071-3 queda acotado y la decisión está escrita. El test `Preview_OfAnLInTwoSections_PricesTheCellAtTheCornerOnce` tiene una aserción real, `Assert.Equal(316L, …)`: 160 + 160 − 4 = 316. También he comprobado la afirmación de la sesión: un vértice recto de 90° es `TooSharp` o `Kink` en `RoadPlanLimits.KinkReasonsOf:61-82`, así que la sección queda `NotBuildable` y no tiene precio.
- **m3 cerrado.** La decisión sobre los caminos estrechos lleva su error máximo y su justificación. La teoría tiene dos aserciones reales: 120 + 160 − 8 = 272 (eje sobre los centros 101 000: celdas 99 000 y 101 000) y 280 (eje sobre la frontera: ningún centro dentro de 99 250..100 750). `ShownAreaM2` comprueba también `Build(plan).Applied`.
- La ficha ya no contradice el código. No hay hallazgos nuevos.

Veredicto: APROBADA
Hallazgos abiertos: 0
