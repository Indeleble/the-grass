# Historia 088d: El plano de la presa (muro libre evaluado desde la línea)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r998-088d
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r998: desarrollo y arreglos de la previa) · 2026-12-25 (r776: la 088d tocaba 8 archivos; partida en 088d, 088d2 y 088d3)

## Contexto
**Origen**: plan del MVP, H3: «levanto un muro y se embalsa». La presa del MVP es un muro de terraformación sin compuerta (`obras-hidraulicas`, regla 12). Parte mínima de la 002: solo coronación plana y una altura; «sigue el terreno» y la pipeta siguen en la 002 y la 003.

**Decisiones del usuario (2026-12-24):**
- «Es importante que la herramienta para la presa mantenga la altura inicial y siempre bajar hasta el suelo. Que sea sencillo al jugador y entender a primera vista como va a funcionar la presa.»
- Un muro en oblicuo «sigue la línea que se dibuja» (terraformación [050](../terraformacion/historia-050-cara-de-un-muro-oblicuo.md) y [050b](../terraformacion/historia-050b-el-muro-levantado-conserva-su-largo.md)).

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 (muro solo lineal) y 23 (D87, D93, D95, D97); `mundo/terraformacion` (aprobada), reglas 9 y 9a. **Pruebas**: CA-100; terraformación CA-117.
**Requisitos**: TR-terra-011 (resto), TR-trazado-010. **ADR**: ADR-0016 (aprobado), D5, D8 y D9; ADR-0003 (aprobado), D7.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (`82291af3`)
- `TrenchPlan.Of` (`TerraformingPlanEvaluator.cs:181`) lanza `NotSupportedException` si el plano no es una zanja lineal.
- `TerraformingPlan` ya lleva `WallMaterial` y `WallHeight`; `ITerraformingReader.Evaluate(area, walls)` ya admite muros en la vista previa: no hace falta tocar los lectores.
- `WallLine` admite `FlatCrown` y `WallPlan.Of` no pone segmento donde el suelo alcanza la coronación. `CheckWalls` rechaza un muro con altura **y** coronación a la vez: la línea de la presa lleva solo `FlatCrown`.
- Por eso `wall_too_low` (088d0), que mira `HeightUnits`, no salta con `FlatCrown`: el evaluador lo comprueba.

## Criterios de aceptación
- [x] CA-H088d-1 (altura inicial y hasta el suelo): hay una sola coronación para todo el muro del plano. Todos los tramos de todos los trazos dan muros con `FlatCrown` = suelo de la celda del **primer punto del primer trazo** + `WallHeight`; cada segmento va desde su suelo hasta esa cota. Donde el suelo la alcanza no hay segmento (D101) y donde coronación − suelo pasa del máximo del material el plano es No construible con `wall_too_high` (la zona se marca en el alzado, [088d3](historia-088d3-muro-libre-en-el-valle.md)). Tests: una línea que baja a una vaguada y sube por encima de la coronación; y dos trazos, el segundo empezado en una vaguada más baja, con la misma coronación que el primero. — `Evaluate_AFreeWallAcrossAHollow_…`, `CommandOf_TwoStrokes_ShareTheCrown…`, `Evaluate_AFreeWallOverADeepHollow_…` (3 m justos y 1 cm más)
- [x] CA-H088d-2: cambiar solo `WallHeight` mueve la coronación de todo el muro lo mismo. — `CommandOf_AnotherHeight_MovesTheWholeCrownByTheSame`
- [x] CA-H088d-3: `WallHeight` ≤ 0 da No construible con `wall_too_low`. — `Evaluate_AFreeWallNoOneCanBuild_SaysWhyInEveryStroke`
- [x] CA-100 (evaluador): un `TerraformingPlan(FreeWall, Line, …, material, 2 m)` en llano es un solo encargo con el muro, sin cortes ni rellenos, con su material y trabajo en el coste. Test antes que la implementación (aserción que falla: hoy lanza `NotSupportedException`; se deja primero una firma que devuelva un plano vacío para que falle `Assert.Single(command.Walls)`). — `Evaluate_AFreeWallOnFlatGround_…` (20 m por 2 m: 20 m³ y 160 h)
- [x] **Material del muro en el coste** (añadido por r796: hoy `AddCosts` solo da trabajo, tierra cortada y roca; el evaluador no tiene los parámetros de los materiales y CA-100 pide el material). La validación, que sí los tiene, deja en `WorkOrderEvaluation` el volumen de material de los muros planeados (suma por segmento, con su largo y altura, `WallMaterial.MaterialFor`), y el evaluador lo añade como `terraforming_wall:<id del recurso>` en cm³. Test antes (hoy no hay esa línea de coste). `[PREGUNTA: aplicada la recomendada: así no cambia el constructor del evaluador ni la composición]` — `Evaluate_AFreeWallOnFlatGround_…`; `CommandOf_AFreeWallConfirmed_…` lo compara con lo que reserva el encargo
- [x] Línea con quiebros: cada tramo recto es una `WallLine` con la cara perpendicular, redondeada a la más cercana de las ocho; la celda de un quiebro, y la que comparten dos trazos, van solo al primero y el comando pasa `CheckWalls`; si al tramo le quedan dos partes, hay una `WallLine` por parte. `[PREGUNTA: aplicada la recomendada]` Test con una L y con un tramo a 30°. — `Of_AnL_…`, `Of_TwoStrokesThatCross_…`, `Of_AStretch_FacesTheNearestOfTheEight…`, `Of_AnObliqueStretch_…`
- [x] Muro oblicuo: cada `WallLine` lleva `LengthMm` y `Line` de la parte de su tramo que ocupa celdas propias (el tramo entero si no comparte celdas o solo la de sus extremos, como en una L) ([050c](../terraformacion/historia-050c-el-muro-publica-la-linea-dibujada.md)), con las celdas ordenadas de `From` a `To`; el coste a 30° es el de la línea. Repasar un muro no lo cobra otra vez: 20 m y encima 22 m cuesta como 22 m, con un margen de una celda. — `Of_AStraightStretch_…`, `Of_AnObliqueStretch_…`, `Evaluate_AFreeWallAtThirtyDegrees_…`, `Evaluate_AFreeWallDrawnOverItself_…`, `Of_AStrokeOverAnother_…`, `Of_AnyStrokes_…`
- [x] `CommandOf` da el mismo muro que se evaluó; aplicado en modo de validación, sale con las celdas, la cara y la coronación evaluadas. — `CommandOf_AFreeWallConfirmed_…`; en modo de validación, el test de cruce
- [x] **Test de cruce** (práctica 5): en la partida de prueba de la 087, un muro de piedra de 2 m que cruza el cauce aguas abajo de un tramo con agua, al estabilizarse el agua, deja aguas arriba más nivel que sin muro y no pasa de la coronación sin rebosar por ella (tolerancia de `pruebas.md` de hidrología). Con una línea en diagonal, que el agua no se cuele entre celdas. `[Trait("Category", "Slow")]`. `[PREGUNTA: aplicada la recomendada: en vez de 1 día fijo, para cuando ningún nivel cambia más de 1 mm en 4 láminas seguidas (120 pasos), con un mínimo de 360 pasos y un día de tope; si no se estabiliza, falla]` — `DamAcrossTheGullyTests` (medidas en Evidencias). La coronación y el rebose, en un valle artificial estrecho que el agua no puede rodear: `AFreeWallAcrossANarrowValley_…`, recto y en diagonal

- [x] (previa r946-089a) El prefijo `terraforming_wall:` es una constante del evaluador y `CostTexts` usa esa constante, no un literal. — `TerraformingPlanEvaluator.WallCostPrefix`; `CostTextsTests`

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (rama del muro libre y línea de coste)
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (material de los muros planeados)
- src/Simulation/World/Terraforming/FreeWallLines.cs (nuevo: de cada polilínea a `WallLine`)
- src/Presentation/Tools/CostTexts.cs (la constante del prefijo, criterio de la previa r946)

Tests: `tests/Simulation.Tests/World/Terraforming/FreeWallLinesTests.cs`, `TerraformingPlanEvaluatorTests.FreeWall.cs` y `.FreeWallWater.cs` (nuevos), `TerraformingPlanEvaluatorTests.cs` y `.Area.cs`, `DamAcrossTheGullyTests.cs` (nuevo, el de cruce).

## Fuera de alcance
La herramienta ([088d2](historia-088d2-muro-libre-en-la-herramienta.md)), el valle ([088d3](historia-088d3-muro-libre-en-el-valle.md)), dibujar el muro ya construido ([088d4](historia-088d4-el-muro-levantado-se-ve.md) y [088d4b](historia-088d4b-el-muro-levantado-se-dibuja.md)), «sigue el terreno» y pipeta (002, 003), desnivel, elegir material en pantalla, esquinas con otro muro (D98), editar, apilar, demoler y compuertas.

## Deuda
`comprobar-deuda.ps1` al empezar. CARPETA `World/Terraforming/`: TD-483 y TD-504 (segundo muro sobre uno terminado: hoy `CellAlreadyWalled`); la sesión dice si su disparador se cumple. TD-482 la pagan la 050 y la 050b.

## Qué cambia en el hash, la huella y el soak
Nada en el estado. Punto del día 1 12:00 sin cambio; sin soak.

## Dependencias
- Depende de: terraformación **050** (`WallLine.LengthMm`), **050c** (`WallLine.Line`) y **099** (la forma de los trazos del plano; mismo evaluador), que va tras la 098. 087 y 088d0, Hechas.
- En serie con 089a (mismo evaluador).
- Desbloquea: 088d2.
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `TerraformingPlanEvaluator.cs`: 037, 089a, 099 y terraformación 021; `WorkOrderValidation.cs`: terraformación 014b-1 a 014b-4, 034, 037, 039 y 046.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~TerraformingPlanEvaluatorTests|FullyQualifiedName~FreeWallLinesTests"`, con firmas que devuelven un plano y unas líneas vacíos. 41 fallan, 73 pasan. Aserciones:
```
Evaluate_AFreeWallOnFlatGround_IsOneOrderWithTheWallItsMaterialAndItsWork: Assert.Single() Failure: The collection was empty
Of_AnL_LeavesTheCornerToItsFirstStretch: Assert.Equal() Failure   Expected: 2   Actual: 0
Evaluate_AFreeWallNoOneCanBuild_SaysWhyInEveryStroke(0, 0, "wall_too_low"): Expected: "wall_too_low"   Actual: "plan_changes_nothing"
Evaluate_AFreeWallOverADeepHollow_…(100, "wall_too_high"): Expected: "wall_too_high"   Actual: "plan_changes_nothing"
```
Arreglos de la previa, 5 fallan antes del arreglo (`d7ca80acf`):
```
Evaluate_AFreeWallDrawnOverItself_CostsWhatItMeasuresOnce("10 20, 10 21"): Assert.InRange() Failure   Range: (20000000 - 24000000)   Actual: 42000000
Of_AStrokeOverAnother_IsOnlyThePartOfItsOwnCells(10, 21): Assert.Equal() Failure   Expected: 1000   Actual: 22000
Of_TwoStrokesThatCross_LeavesTheSharedCellToTheFirstAndPartsTheSecond: Expected: 2   Actual: 1
```
El de rebose nace en verde: solo faltaba la prueba. Con el muro 5 cm más bajo falla (el agua pasa a 1009566, por debajo de 1010000).
**Verde final**: sobre `c3fe902c4`. `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 14.122 pasan (3.157 de presentación y 10.965 de simulación), 0 fallan, 1 omitido. Lentas en Release, `Category=Slow&FullyQualifiedName~Terraforming`: 15 pasan en 3 min 14 s (el test de cruce, 3 min 7 s; antes, 10 min 58 s). Build sin warnings y `dotnet format --verify-no-changes` limpio en las carpetas tocadas.

**Hash con río** (`SimCli --seed 1`, Release): día 1 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, iguales que la referencia (repetido tras los arreglos).

**Medida del cruce** (semilla `1`; un día entero, 1.440 pasos, antes de acortarlo. Ahora para en el paso 390 con los mismos niveles, 1 mm menos en la diagonal; tres partidas iguales: sin muro, con muro recto y con muro en diagonal, de unos 80 m). Cotas en mm:

| Muro | Coronación | Aguas arriba, 60 pasos | Aguas arriba, 1 día | Sin muro, 1 día | Agua dentro del muro |
|---|---|---|---|---|---|
| Recto | 6685 | 4193 (aguas abajo 3929) | 4301 | 4250 | 0 |
| Diagonal | 6664 | 4232 (aguas abajo 4109) | 4337 | 4283 | 0 |

- El muro retiene y nada lo atraviesa, tampoco en diagonal. Se estabiliza hacia el paso 270 y no se mueve más de 1 mm después.
- **Aviso de juego:** en esos dos sitios la orilla está a medio metro del lecho y la llanura es casi plana: al llenarse el cauce, el agua rodea los extremos y la subida se queda en unos 5 cm. Para embalsar 2 m hay que apoyar el muro en terreno alto a los dos lados.

**Decisiones propias**:
- `[PREGUNTA: aplicada la recomendada]` Un trazo con algún punto fuera del mapa da `not_on_map` (no se recorta). Si el que está fuera es el primer punto del primer trazo, no hay coronación y lo dan todos.
- `[PREGUNTA: aplicada la recomendada]` Las celdas son todas las que toca la línea (`GridResolve.PolylineCells`, ADR-0016 D5): contiguas por un lado, sin saltos en diagonal. Una línea justo sobre el borde entre dos filas ocupa las dos; el coste no cambia, sale del largo dibujado.
- Un tramo entero por encima de la coronación, o cuyas celdas ya son de otro, no entra en el comando; un trazo sin ningún tramo da `plan_changes_nothing`.
- Un tramo con menos de 1 mm por celda se omite: el comando lo rechazaría y, si es un tramo intermedio, sus celdas ya las tocan los vecinos. Si es el primero o el último puede quedar fuera una celda que la línea solo toca en su extremo; en el juego no tiene consecuencia.
- La celda compartida por dos muros mide solo en el primero. Al continuar un muro repasándolo, el total queda hasta 1 m corto (del centro de la última celda a su borde): está dentro del margen de una celda.
- El motivo de todo el plano (`wall_too_low`, `unknown_wall_material`) sale en cada trazo.

**Deuda** (`comprobar-deuda.ps1`): ninguna EXACTA. TD-483 y TD-504 ya están cerradas; TD-503 y TD-511 (acopios) no cumplen su disparador.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión de la sesión r998; la rama necesita además su previa independiente) · Archivos: los 4 de producción y sus tests.
1. El coste sumaba como relleno la coronación de los segmentos de muro. Arreglado: `AddCosts` los deja fuera de los volúmenes de tierra.
2. Una altura enorme desbordaba la cota. Arreglado: se queda en el máximo y sale `wall_too_high`, con test.
3. Los demás métodos de validación, el guardado y el hash no cambian: `WallMaterials` solo lo lee el evaluador y no entra en `WorkOrderFingerprint`.

Previa independiente (`previa-r998-088d.md`, un medio y tres menores): los cuatro arreglados en la rama; falta el repaso del revisor.

Sin deuda nueva.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: ver «hash»)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
