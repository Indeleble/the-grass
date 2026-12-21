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

## Repaso de los arreglos (r512-previa-r505, 2026-12-21)
Commits `974987a1..06430b0a` (7, tras el merge `a159ee76`); producción: solo `RoadPlanPieces.cs` (`SplitsOf`). No se compila (verde declarado en `30b93b83`: Presentation 2025, Simulation 8886, lentas 27, hash 12:00/24:00 igual que `main`).
- **M1: cerrado.** Los dos generadores pasan los trazos que se cruzan por `Of` y el evaluador (`AssertDrawsAndEvaluates`, `RoadPlanPiecesTests.cs:637-645`) y acotan el número (`InRange` 60-160, medidos 123 y 121: 277 y 279 se siguen comparando con la red). Ninguna aserción previa cambia. La exigencia de contorno simple que añadía `974987a1` se quitó en `d0f0fa8b`: no es debilitar (antes no existía) y el motivo está medido (clase (b), 14 de 277 y 7 de 279 trazos **sin** cruce propio, defecto anterior de la 038). Los contornos simples de los anillos los exigen dos tests concretos con `AssertNoEdgesMeet(pieces, (_, _) => true)`, en commits antes de `defce73b` y con fallo por aserción anotado (aristas que se cortan en X y a 2,8 m).
- **Defecto real `defce73b`: correcto.** `SplitsOf` (`RoadPlanPieces.cs:276-290`) solo actúa con `isOfARing` (solo lo pasa la llamada de anillos, `:178-180`), sin quiebros y con vértice intermedio; corta en `axis.Length / 2`, puro y determinista; el `null` de quiebro da extremo en escuadra (`BranchOf`, `:371`). Las piezas sin anillo, `Edges` y el evaluador no cambian: ningún plan construible cambia, y el hash tampoco. Riesgo residual anotado en la ficha (lazo que se pisa dentro de una mitad): plano inconstruible, sin consecuencia; queda vigilado cuando la historia de (b) exija contorno simple a los generadores.
- **m2: cerrado** (`30b93b83`, `InlineData(1_000, true)`/`(600, false)` y `Assert.Equal(expectedPlatform, hasPlatform)`; fallo con valores invertidos anotado).
- **m3: cerrado** (CA-H067-2, CA-H067-4 reescritos; CA-H067-4b nuevo; autorrevisión al día).

**m4 (menor, nuevo) — las fichas 066 y 067 citan la 065, que ya está partida.** La rama trae `main` con la 065 partida en 065a/065b (r507), pero las fichas siguen con «065» y «CA-H065-4»: `historia-066-…md:4, 21, 29, 33, 61` (el solape de TD-468 y la U que pasa a 3 m son de la 065a) y `historia-067-…md:4, 15, 20, 21, 40, 44` (`:21` «CA-H065-4» → CA-H065a-4; `:15` el hueco con borde sin relleno → 065a, y su aviso 065b; `:4`/`:44` comparte `RoadPlanPieces.cs` con la 065a). `/story-done` y `/repartir` seguirían una historia que ya no existe. **Arreglo**: solo texto de las dos fichas.

## Para la principal
- Clase (b) (quiebros muy cerrados en tramo corto: tira invertida, `(100000,100000)→(120000,100000)→(106000,110000)→(126000,110000)`), anterior a la rama: entra en `hallazgos-abiertos.md` con historia `Lista` (regla 2b); al cerrarla, los generadores pueden volver a exigir contorno simple a todos.
- Siguen pendientes de usuario: CA-H067-6 (captura) y la decisión del cruce por vértice/«P».

**Repaso del último commit `7dfc32a9` (m4: cerrado).** Solo texto en las fichas 066 y 067: las citas a la 065 pasan a 065a (solape, U a 3 m, deuda TD-468, orden de la cadena, CA-H065a-4, que existe en la ficha 065a de main, `:54`) y a 065b (hueco con borde sin relleno, que es el corte incompleto de la triangulación de la 065b). Sin cambios de código. Queda 067 `:15` y siguientes sin cita residual a «065» sin letra ni a «CA-H065-4».

Veredicto: APROBADA
Hallazgos abiertos: 0
