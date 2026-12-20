# Revisión previa: sesion/r505-caminos-066-067 (historias 066 y 067)

> **Revisor**: r506-previa-r505 (solo lectura, Opus) · **Fecha**: 2026-12-20
> **Diff**: `main...sesion/r505-caminos-066-067` (9 commits, `0ad3f968..65105fc3`; producción: `RoadPlanTopology.cs`, `RoadPlanPieces.cs`)

## Filtro sin modelo
- `comprobar-premisas.ps1 -Rama`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas.
- Último registro de baterías (`2026-12-19-bateria*.md`): anterior a la rama, no la cubre. No se compila (encargo).
- Orden TDD correcto: `test` (0ad3f968, 700a1fdf) → `feat` 066 (5f9abfa4); `test` (0a688a10, c75d982d) → `feat` 067 (d9b2a40b).

## Comprobado sin hallazgo
- **Determinismo**: `SelfCrossings` recorre `i < j` en orden fijo; `SameFromEitherSide` redondea igual desde las dos cuerdas; el `HashSet` de `WithoutRepeats` solo se consulta; el orden lo da el `OrderBy` (estable).
- **Planes existentes (066)**: sin cruce propio no aparece ningún `NewNode` nuevo; `ExistingNode`/`OnSection` se deduplican por identidad como antes; los cruces entre trazos en un vértice siguen siendo una parada (misma cuerda o vértice común, CA-H066-2). Trazo que vuelve sobre su línea (`C→A→B→A→D`): las cuerdas colineales no se cortan (`Crossing` → null) y el toque en vértice lo excluye `IsWithinBoth`: no hay nodo falso. Si la vuelta **cruza de verdad** su ida (aunque sea por milímetros, p. ej. `(100;110)→(110;110)→(80;80)→(110;120)`), ahora hace nodo y anillo y deja de ser construible: es el comportamiento pedido (un camino que se pisa), no una regresión.
- **Tests de 038/039 modificados**: ninguna aserción cambiada ni relajada (`git diff`: solo el `continue`); en la 039 las aserciones de radio siguen antes del salto. Pero ver M1.
- **`AssertNoEdgesMeet(pieces, mayOverlap)`** (`RoadPieceChecks.cs:44-59`): mismo `Meet` y mismo contorno simple y antihorario que `AssertPartition`; solo salta las parejas del predicado. En la α se eximen solo parejas con una pieza del lazo (`IsOfARing` excluye uniones y `Bend` de índice 0, cuyo `Id` podría coincidir); en el 3-4-5 con plataforma no se exime nada. Cuadrado y pajarita eximen todo, pero ahí todas las piezas son de anillo: equivale a la Decisión.
- **`IsUnderOnePlatform`** (`RoadPlanPieces.cs:277-279`) con `Pieces is not null`: coherente con `CutAt` (`null` sin piezas → escuadra) y con `AddJunction` (no dibuja nada sin piezas). El test a 0,6 falla sin el cambio (Evidencias: 9 esperadas, 6 reales; razonado: las 3 interiores caían por `IsUnderOnePlatform`).
- **`RoadPlanPieces` con anillos**: `CutAt` no encuentra rama con `ProvisionalId(set.Edges.Count + k)` → extremos en escuadra; ids sin choque con las tiras del plano (`ProvisionalId(0..n-1)`), ni con la red (por encima de `ProvisionalId(int.MaxValue)`); con uniones solo comparten número con otro `Kind` o índice 0. `RoadPlanRamps` no los ve (sin cortes). `OfNetwork` pasa `[]`. `Edges` no cambia → el evaluador y las uniones, iguales.
- **`PlanMarkModel`**: no cambió; llama al `Of` público (`PlanMarkModel.cs:276`) y recibe los anillos; `PartsOf` les da la clase de su tramo (NotBuildable). El aspecto del solape es CA-H067-6 (captura pendiente).

## Hallazgos
**M1 (medio) — los generadores de 038/039 dejan sin probar justo el camino nuevo.** `RoadPlanPiecesTests.cs:177-181` y `StraightStrokeTests.cs:208-212` hacen `continue` en todo trazo con más de 2 paradas **antes** de `Of(plan)`. Esos trazos (rejilla con empujones de 3 mm, vueltas casi colineales) son ahora los únicos que pasan por `SelfCrossings`, por una unión en X con ramas casi paralelas y por las tiras de anillo, y el test se llama «NeverThrow»: un fallo de `JunctionBuilder`/`AddStrip` con esas ramas ya no lo vería nadie. Tampoco se sabe cuántos de los 400 se saltan. Escenario: un trazo de la rejilla que se cruza por 2 mm lanza al cortar sus piezas en el hilo de vista previa → «Calculando…»/sin piezas en el juego, con los dos tests en verde. **Arreglo**: para los saltados, llamar igualmente a `Of(plan)` y al evaluador (sin excepción, `AssertNoEdgesMeet(pieces, (_, _) => true)` para contornos simples) y exigir un mínimo de ensayos que sí se comparan con la red (p. ej. `Assert.True(compared >= 300)`), test antes de cualquier arreglo que salga.

**m2 (menor) — CA-H067-3 no fija qué rama prueba cada caso.** `RoadPlanRingPiecesTests.cs:69-83`: `hasPlatform` se deduce del resultado. Si un cambio de la geometría de uniones diera plataforma a la de 0,6, el caso pasaría con 6 tiras y el cambio 3 quedaría sin guarda (y si la de 1,0 la perdiera, igual al revés). **Arreglo**: `[InlineData(1_000, true)]`, `[InlineData(600, false)]` y `Assert.Equal(expectedPlatform, hasPlatform)`.

**m3 (menor) — la ficha 067 dice lo que no se comprueba.** `historia-067-…md:28` (CA-H067-4: «el evaluador da `min_ring` 2 en S→X y X→S») y `:26` (CA-H067-2: «2 quiebros»). Comprobado: el evaluador deduplica por tramo (`RoadPlanEvaluator.cs:200`), así que da `[1, 2]` una vez; la autorrevisión (`:68`) lo explica pero deja el criterio sin corregir, y `/story-done` lo leería como no cumplido. **Arreglo**: reescribir los dos criterios con lo que comprueba el test (evaluador `[1, 2]` una vez por tramo y `RoadPlanGraph.Ring` `[2, 1, 2]` por pieza; «2 quiebros del lazo, índice ≥ 1»). Solo texto de la ficha.

## Descartado (con motivo)
- `WithoutRepeats` (`RoadPlanTopology.cs:173-175`) compara solo con la última parada guardada: un cruce entre trazos justo en un vértice con un `ExistingNode` pasado cuyo pie cae en ese vértice queda en medio y el `NewNode` sale dos veces (anillo espurio). Antes ese plano ya era NotBuildable por `node_spacing` (nodo nuevo a < 2 m de uno existente, `RoadPlanEvaluator.cs:291-304`) y exige un cruce al milímetro: sin consecuencia.

## Para el usuario (no son hallazgos)
- Decisión aplicada de la 066 (`RoadPlanTopology.cs:307-312`): un trazo que se cruza **justo por uno de sus vértices**, o que **acaba sobre su propia línea** (forma de «P»), no hace nodo. Alternativa si se quiere cerrar: vértice sobre el interior de otra cuerda = cruce cuando sus dos cuerdas quedan a lados opuestos (toque, si no). Con el imán al propio plano (043) deja de ser improbable.
- **Pendiente de repetir**: la batería rápida entera (`dotnet test TheGrass.sln --filter "Category!=Slow"`) tras `9dfaee8d`: solo se repasó `StraightStrokeTests`. Con los arreglos de M1 y m2 se pasa una vez al final.
- CA-H067-6 (captura de `complex_figure_eight`, `complex_loop_chords`, `complex_grid`): pendiente del usuario; la 067 sigue `Implementada`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
