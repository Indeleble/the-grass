---
titulo: Revisión previa de sesion/r562-043 (herramientas-de-trazado 043, imán)
sistema: produccion
estado: borrador
fecha: 2026-12-21
relacionados: [production/stories/herramientas-de-trazado/historia-043-iman-punto-resuelto-y-anclas.md]
---
# Revisión previa: sesion/r562-043

Revisor: r563-previa-043 (solo lectura, Opus). Diff `main...sesion/r562-043`, 5 commits (`5bdca44c..4cb97912`).

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-deuda.ps1 -Rama sesion/r562-043`: sin deuda.
- Último registro de batería: `2026-12-19-bateria-b.md` (PASS, anterior a la rama). La batería rápida de la sesión está en la ficha (Presentation 2108, Simulation 8986). No se ha compilado aquí.
- En el código nuevo, ningún `float`, `DateTime`, `Random` ni `Dictionary` iterado (el `Dictionary<Mm2, Anchor>` del ensamblador solo se consulta). Ninguna referencia a Godot ni a `Content` (`System.Numerics.Vector3`).

## Comprobado sin defecto
- **Archivos:** 3 de producción, los previstos.
- **TDD:** `5bdca44c` (tests y firmas que lanzan `NotImplementedException`) va antes que `b5b5557f`; `6363c55f` va antes que `dbf1016d`. El fallo inicial es por aserción en las tres pruebas del ensamblador (`Expected: 2 Actual: 1`). Las 30 restantes fallan con `NotImplementedException`, como admite la norma 7 con firmas que compilan.
- **Criterios:** CA-1 a CA-7 y CA-5b tienen sus tests. La frontera de 2,00 m exactos se prueba en `NodeCloserThanTheSpacing` (11,999 → Node, 12,000 → None) y en `FootNearANodeOfItsSection`. Los umbrales en píxeles y en metros se prueban a cada lado.
- **Regla 11:** umbral en píxeles y metros, o por debajo de `min_node_spacing_m` (`<` estricto). El pie a menos de la separación engancha al nodo de **su** tramo, como `RoadPlanTopology.OnSectionOrNode` (`:209-221`). Orden: nodo > pantalla > red > orden. Ni el último punto ni el último nodo de la red del trazo en curso son candidatos. «Acércate para unir» solo se marca si algo engancharía. Con la opción apagada no hay ancla.
- **Determinismo:** toda distancia en el suelo se mide en milímetros enteros (`long` al cuadrado). El orden es total (nodos de la red por `SortedSet`, el plano por `ordinal<<32 + i`). El único `double` es el píxel que pide ADR-0016 D10; viene del puerto y nunca llega al comando. Es determinista con la misma proyección. El metro → mm → metro de `RoadToolInput.Place` es una identidad al redondear.
- **Parámetros:** `RoadMagnetParameters` no lleva valores por defecto, así que no duplica números de diseño. Los valores viven en `data/game/tools/drawing.jsonc` (042) y la 045 los copia. Las únicas constantes en código son `MillimetresPerMetre`, universal y comentada.
- **`IMagnetScreen`:** puerto mínimo y adecuado para la 045. Da los metros por píxel en el cursor y los píxeles hasta un punto a su cota, o a la del terreno con `null`. La 045 debe muestrear el terreno cuando reciba `null`.
- **CA-5b, una sección por lado:** es correcto.
  - Todos los consumidores de `AssembledRoadPlan` indexan por sección, no por trazo: `PlanConfirmation.StartOf`, `PlanMarkModel.CutOrThrow` y `RoadPlanController.Ask`.
  - Deshacer no cambia, porque el ensamblador es una función pura de los trazos.
  - Coste y huella: dos secciones que se unen en el nodo, que es lo que pide la regla «Quiebro enganchado».
  - `StraightStroke.Round` solo da `null` con menos de 2 puntos distintos, y la separación del plano lo impide, así que no se pierde un lado en silencio.
  - Es compatible con los nodos de curva generada, que no llevan ancla y no parten nada.
- **Decisiones propias 1-6:** razonables. La 6 (no partir trazos con arcos) es segura: `AsPlaced` conserva los puntos, y `PassedNodes` (`RoadPlanTopology.cs:239-252`) une el nodo por el que pasa el eje.

## Hallazgos
### m1 (menor): tras un clic enganchado a un **tramo**, el imán vuelve al mismo punto
`src/Presentation/Tools/RoadMagnet.cs:148`, `:166-170`, `:172-183`.
- **Causa:** `LastNodeOfTheStroke` solo excluye el último punto si su ancla es `Node`. Si el último clic enganchó un tramo (`AnchorKind.Segment`, unión en T), el pie sobre ese tramo junto al punto P sigue siendo un candidato `Section`, y a 0 mm de P es P mismo. Por debajo de `min_node_spacing_m` engancha diga lo que diga la pantalla.
- **Escenario:** red A (0,0)→(20,0) m. Clic en (10; 0,3) → ancla `Segment` en (10; 0). Con el cursor en (10,5; 0,5), el punto resuelto es (10,5; 0), a 0,5 m de P, y el clic lo rechaza la separación.
- **Por qué es un defecto:** es el mismo caso que arregló `dbf1016d` para el nodo (decisión 5). La regla 11 dice que el último nodo del trazo no es candidato, y la parada en T es ese nodo.
- **Arreglo:** con el último punto anclado a `Segment`, un pie a menos de la separación de ese punto no es candidato. Test antes.

### m2 (menor): «acércate para unir» sin prueba en la frontera exacta
`tests/Presentation.Tests/Tools/RoadMagnetTests.cs:232-241`.
- Solo se prueba 1,001 m/px. CA-H043-2 pide tests en la frontera de cada umbral, y `max_layout_m_per_px` usa `>` (`RoadMagnet.cs:111`).
- **Arreglo:** añadir el caso de 1,000 m/px, que debe enganchar. Es solo un test.

## Lo que la sesión «para y cuenta» (no son hallazgos de esta rama)
1. **Pie sobre un tramo propio oblicuo que no se une.** Lo he verificado en el código: `ResolveEnd` (`RoadPlanTopology.cs:195-203`) solo compara un extremo sin ancla con la red (`_near`). `PlanCrossings` (`:288-305`) solo detecta cruces exactos y excluye los extremos propios (`at != _axis[0]`). Un pie redondeado a ≤ 1 mm de la cuerda solo la toca, no la cruza, y no se une.
   - **Es un defecto previo de Simulation, no de la 043.** El imán da el pie exacto, que es lo que le toca.
   - **La 069 lo cubre, no lo empeora.** CA-H069-2 (dos trazos del plano; el extremo cuya superficie toca el otro se une en el pie, con `4·d² ≤ (w₁+w₂)²`) abarca d ≤ 1 mm.
   - No hace falta una historia nueva. **Para la principal:** añadir a la 069 un caso oblicuo (el tramo de la ficha, (1000,1000)→(31000,8000)) con el pie de `ClosestPointOnAxis`.
2. **Un punto sin ancla sobre un punto de otro trazo del plano, con quiebro, no parte el redondeo.** No es un hueco de CA-5b: la regla «Quiebro enganchado» dice «nodo (o tramo) **existente**», y lo propio del plano no tiene `Anchor`. Es una **decisión del usuario**: ampliar la regla a los nodos del propio plano. Queda como `[PREGUNTA]` para la principal.

## Repaso tras los arreglos (`e6ff72f7..02309efa`)
Solo lo cambiado. Sin compilar: me fío del Verde final de la ficha (`a4c7a796`).
- **TDD:** `e6ff72f7` solo trae tests y va antes que `a4c7a796`, que solo cambia el código. Los tres tests nuevos fallan por aserción: `Expected: None Actual: Section`, y dos `Expected: 3 Actual: 2`. Los de frontera y contraste pasan desde el principio, como debe ser.
- **m1, cerrado.** `IsTheTee` (`RoadMagnet.cs:174-178`) descarta solo el pie del **mismo** tramo de la parada en T, con `long` al cuadrado y `<`. A 2,00 m exactos vuelve a enganchar. Es entero y determinista.
  - Los demás tramos siguen siendo candidatos. Los nodos del tramo también, porque salen del bucle de nodos y no pasan por `IsTheTee`.
  - Una parada en T está siempre a 2 m o más de los nodos de su tramo: si estuviera más cerca, el clic habría dado `Node`.
  - Tests: 0,5 m da `None` (`TeeTheStrokeInProgressEndsOn_IsNoCandidate`); 2,000 m da `Section` (22; 10) (`SameSectionBeyondTheSpacingFromTheTee_EngagesAgain`).
- **m2, cerrado.** La spec (`herramientas-de-trazado/especificacion.md:247`) dice «más de `metros_por_pixel_max_trazado`». El código usa `>` (`RoadMagnet.cs:111`), que es la frontera correcta. Se prueban los dos lados: 1,000 m/px engancha al nodo sin «acércate para unir»; 1,001 m/px lo pide. 1,0 es exacto en `double`.
- **CA-H043-5c, razonable.** `StrokesThroughEachPoint` cuenta cada punto una vez por trazo (`Distinct`), y solo entre los trazos con camino (2 puntos o más). El `Dictionary<Mm2, int>` solo se consulta, nunca se itera. Es O(puntos), no cuadrático. Al probar dónde puede cortar:
  - **Un mismo trazo** que repite un punto no se parte (`KinkOnlyOnItsOwnStroke_IsStillRounded`). **Extremos y anillos:** el índice 0 no se examina y el último ya cortaba. Un anillo no se cuenta a sí mismo.
  - **Un trazo con arcos** no se parte, pero sus puntos sí cuentan para los demás. Los lados del trazo recto acaban en el vértice del trazo con arcos, y la unión se hace igual: `PlanCrossings` (`RoadPlanTopology.cs:288-305`) acepta el contacto (`Crossing` admite orientación 0) y pone en ese punto un `NewNode` interior del trazo con arcos.
  - **Partir sin quiebro** solo añade la unión, que es justo lo que se busca. **Tipos mezclados:** no se dan, porque el ensamblador lleva un solo `typeId` por plano (no hay riesgo de unir una pasarela con un camino).
  - **Deshacer** no cambia: el ensamblador es una función pura de los trazos. **La confirmación, el coste y la huella** se cuentan por sección, como en CA-5b: el resultado son dos secciones unidas en un nodo.
  - Observación, no hallazgo: `KinkOnAPointOfAnotherStroke_AllThreeJoinThere` usa un extremo del otro trazo. Que el otro trazo también se parta por un punto intermedio queda cubierto por la propia simetría del código, pero no tiene un test propio.
- **Para la principal:** CA-5c va más allá de la redacción aprobada de la regla 11, «Quiebro enganchado», que solo habla de un nodo o tramo **existente**. Hay que ampliarla en modo admin a «o un punto de otro trazo del plano», por decisión del usuario del 2026-12-21. La ficha lo anota en su nota.

## Veredicto
m1 y m2 están arreglados en la rama, con su test antes. CA-H043-5c es correcto y no rompe nada de lo repasado.

Veredicto: APROBADA
Hallazgos abiertos: 0
