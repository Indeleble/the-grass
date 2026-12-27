# Historia 088d: El plano de la presa (muro libre evaluado desde la línea)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r998-088d
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r998: desarrollo) · 2026-12-25 (r776: la 088d tocaba 8 archivos; partida en 088d, 088d2 y 088d3)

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
- [ ] CA-H088d-1 (altura inicial y hasta el suelo): hay una sola coronación para todo el muro del plano. Todos los tramos de todos los trazos dan muros con `FlatCrown` = suelo de la celda del **primer punto del primer trazo** + `WallHeight`; cada segmento va desde su suelo hasta esa cota. Donde el suelo la alcanza no hay segmento (D101) y donde coronación − suelo pasa del máximo del material el plano es No construible con `wall_too_high` (la zona se marca en el alzado, [088d3](historia-088d3-muro-libre-en-el-valle.md)). Tests: una línea que baja a una vaguada y sube por encima de la coronación; y dos trazos, el segundo empezado en una vaguada más baja, con la misma coronación que el primero.
- [ ] CA-H088d-2: cambiar solo `WallHeight` mueve la coronación de todo el muro lo mismo.
- [ ] CA-H088d-3: `WallHeight` ≤ 0 da No construible con `wall_too_low`.
- [ ] CA-100 (evaluador): un `TerraformingPlan(FreeWall, Line, …, material, 2 m)` en llano es un solo encargo con el muro, sin cortes ni rellenos, con su material y trabajo en el coste. Test antes que la implementación (aserción que falla: hoy lanza `NotSupportedException`; se deja primero una firma que devuelva un plano vacío para que falle `Assert.Single(command.Walls)`).
- [ ] **Material del muro en el coste** (añadido por r796: hoy `AddCosts` solo da trabajo, tierra cortada y roca; el evaluador no tiene los parámetros de los materiales y CA-100 pide el material). La validación, que sí los tiene, deja en `WorkOrderEvaluation` el volumen de material de los muros planeados (suma por segmento, con su largo y altura, `WallMaterial.MaterialFor`), y el evaluador lo añade como `terraforming_wall:<id del recurso>` en cm³. Test antes (hoy no hay esa línea de coste). `[PREGUNTA: aplicada la recomendada: así no cambia el constructor del evaluador ni la composición]`
- [ ] Línea con quiebros: cada tramo recto es una `WallLine` con la cara perpendicular, redondeada a la más cercana de las ocho; la celda de un quiebro, y la que comparten dos trazos, van solo al primero y el comando pasa `CheckWalls`. `[PREGUNTA: aplicada la recomendada]` Test con una L y con un tramo a 30°.
- [ ] Muro oblicuo: cada `WallLine` lleva `LengthMm` de su tramo dibujado y `Line` con sus extremos ([050c](../terraformacion/historia-050c-el-muro-publica-la-linea-dibujada.md)), con las celdas ordenadas de `From` a `To`; el coste a 30° es el de la línea.
- [ ] `CommandOf` da el mismo muro que se evaluó; aplicado en modo de validación, sale con las celdas, la cara y la coronación evaluadas.
- [ ] **Test de cruce** (práctica 5): en la partida de prueba de la 087, un muro de piedra de 2 m que cruza el cauce aguas abajo de un tramo con agua, tras 1 día de juego `[PREGUNTA: aplicada la recomendada]`, deja aguas arriba más nivel que sin muro y no pasa de la coronación sin rebosar por ella (tolerancia de `pruebas.md` de hidrología). Con una línea en diagonal, que el agua no se cuele entre celdas. `[Trait("Category", "Slow")]`. Si no se estabiliza, la sesión para y lo dice.

- [ ] (previa r946-089a) El prefijo `terraforming_wall:` es una constante del evaluador y `CostTexts` usa esa constante, no un literal.

## Archivos
Producción: 3 (≤ 5), recontados contra `63ec7d7e` (r796).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (rama del muro libre y línea de coste)
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (material de los muros planeados)
- src/Simulation/World/Terraforming/FreeWallLines.cs (nuevo: de cada polilínea a `WallLine`)

Tests: `tests/Simulation.Tests/World/Terraforming/FreeWallLinesTests.cs`, `TerraformingPlanEvaluatorTests.cs`, `DamAcrossTheGullyTests.cs` (nuevo, el de cruce).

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: ver «hash»)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado.
