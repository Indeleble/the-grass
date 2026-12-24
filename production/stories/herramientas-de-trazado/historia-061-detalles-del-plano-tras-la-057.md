# Historia 061: Detalles del plano que dejó la 057

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Rama**: sesion/r527-061
> **Capa**: Simulación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21 (r527: arreglos de la previa r528, M1, m1, m2 y m3; antes, r527: implementada; antes, 2026-12-20, r507: CA-H061-3 pasa a no regresión por premisa falsa; entradas concretas. Tras la previa r508: CA-H061-1 con una unión real en E; TD-468 se cierra con la 065; tras la r509 la 065 se parte y TD-468 se cierra con la 065a)

## Contexto
**Origen**: previa de la 057 (`production/informes/revisiones/previa-r459-caminos-057.md`, «Fuera de la rama», líneas 51-54), deuda TD-478 (`production/informes/deuda-tecnica.md:484`) y TD-468 (`:474`).
1. **Rampa (latente)**: `RoadPlanRamps.Over` (`RoadPlanRamps.cs:50-56`) sitúa cada pieza con `ClosestOn`, que se queda con la primera pasada. Una pieza que acaba donde su tramo ya pasó recibe un `To` ≤ `From` y se queda sin rampa.
2. **Separación**: `NodeSpacing` (`RoadPlanEvaluator.cs:291-305`) compara con `_newStops` (`:162`, `:299`), que incluye paradas en las que la construcción no pone nodo (`BuiltStops`, `RoadPlanJunctions.cs:145-151`). El plano puede rechazar lo que la construcción aceptaría.
3. **Rama en arco (TD-478)**: **premisa falsa, comprobada por r507.** TD-478 decía que el ángulo «puede decidirse distinto que en la malla». Desde la 040, la malla de la unión sale de las mismas `JunctionBranch` que el límite: `BranchesAt` (`RoadPlanJunctions.cs:243-258`) pasa la primera cuerda muestreada, sin flecha (`SagittaMm = 0`, `JunctionPieces.cs:7`), y `JunctionBuilder.HeadingOf` (`JunctionBuilder.cs:733-750`) usa esa misma dirección. Límite y malla ya coinciden. Lo que queda es otra pregunta: si la rama debería salir por la tangente del arco (pasando la flecha a `JunctionBranch`, que `HeadingOf` ya admite). Eso cambia a la vez el límite, la plataforma y su borde con la tira, que sigue las cuerdas, así que no es un arreglo S. `[PREGUNTA: aplicada la recomendada: no se cambia aquí; CA-H061-3 fija que límite y malla usan la misma dirección (no regresión) y TD-478 se cierra como «no se da». Si el usuario quiere salida por tangente, es otra historia (M)]`
4. **Cruces y solapes en el mismo plano (TD-468)**: según el código, ya está cubierto entre tramos. `PlanCrossings` (`RoadPlanTopology.cs:264-280`, de la 057) pone nodo donde se cruzan dos tramos del plano, y `PlanOverlaps` (`RoadPlanEvaluator.cs:333-344`) rechaza dos piezas del plano que se tocan. CA-H061-5 pasa a no regresión. La parte de un trazo consigo mismo es de la 065a, así que TD-468 se cierra con las dos.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada) y `logistica/caminos`. **Ensamblado**: Simulation.

## Criterios de aceptación
Unidades en metros; `min_node_spacing_m` = 2 (`data/logistics/roads/limits.jsonc:7`).
- [x] CA-H061-1 (`RoadPlanRampsTests.Over_APieceEndingWhereItsSectionPassedBefore_LaysThePlatformAtItsEnd`, `BuildRoadTests.Preview_OfAGradeEndingOnARoadWhereItPassedBefore_LaysItsEndOnThePlatform` y, tras la previa r528 (m1), `BuildRoadTests.Preview_OfAGradeCrossingItselfAtANewNode_LaysThePieceArrivingOnTheSecondPassOnThePlatform`): la plataforma de una unión en un punto que el tramo ya recorrió se pone al final de la pieza, no en su primera pasada. Trazo del plano C(80;100)→A(120;100)→B(120;120)→E(100;100), en rasante fija con desnivel; eje de 88,28 m (40 + 20 + 28,28). E está sobre C→A, a 20 m de C.
  - **Corregido tras la previa r508 (M1)**: la versión anterior no tenía plataforma en E. E era un extremo nuevo (`ResolveEnd` devuelve `NewNode`, `RoadPlanTopology.cs:181`), la 066 no pone nodo donde el trazo se toca en un vértice suyo, y `RoadPlanRamps` solo da rampa hacia una `JunctionCut` (`RoadPlanRamps.cs:28-44`). La aserción pasaba hoy y no probaba nada. Ahora la unión la da un camino existente.
  - Red: un camino existente X (100;80)→(100;120), que C→A cruza en E. El trazo acaba exactamente sobre el eje de X, así que E se une a X sin imán (`ResolveEnd`, `:172-178`). La unión en E tiene plataforma.
  - Test (a), obligatorio, sobre `RoadPlanRamps.Over` (`:50-77`): el eje del tramo y una `RampedPiece` con su eje entero y `To` = `PlatformEnd` en E, con un `CutMm` y un `PlatformPlane` que no coincida con el perfil cerca del final.
    - Aserción: un punto a `CutMm`/2 antes del final (largo 88,28 m − `CutMm`/2) tiene la altura del plano (`PlatformPlane.HeightAt`), y uno a `CutMm` + `junction_ramp_m`/2 antes queda estrictamente entre el plano y el perfil.
    - Hoy falla: `ClosestOn` da `To` = 20 m (la primera pasada por E, `:55`), así que a 88 m `along > to` y sale el perfil (`:63`).
    - Guarda en el test: el plano y el perfil difieren al menos un paso de la rejilla en esos puntos. Si no, el test no prueba nada: se cambian el plano o el desnivel.
  - Test (b), de punta a punta, con la red X: el evaluador da una `JunctionCut` para la pieza del plano en E, y el nivel de la pieza en sus últimos `CutMm` es el del plano. Primero el test comprueba que hay esa `JunctionCut`. Si no la hay (por ejemplo, porque el filtro `IsTheEnd`, `:147`, quita el cruce de la primera pasada y el evaluador rechaza el plano), se anota en la ficha y basta el test (a).
- [x] CA-H061-2 (`BuildRoadTests.Preview_OfAPlanReusingARoadFromItsMagnet_KeepsTheSpacingOnlyFromTheNodesItBuilds` y `Build_OfAPlanReusingARoadFromItsMagnet_SplitsItOnlyAtTheNodeWhereItLeaves`; P→Q en un tramo propio, ver Evidencias): red con un camino S (0;0)→(100;0). Plano que empieza con imán en P (40;0) sobre S, sigue S hasta Q (41,5;0) y sale por (41,5;20). P solo lo alcanza la pieza que reutiliza S, así que la construcción no pone nodo en P (`BuiltStops`).
  - Aserción: el evaluador no da `node_spacing` para Q. Hoy lo da con 1500 mm (P está en `_newStops` a 1,5 m < 2 m).
  - Además, la construcción del mismo plano (`BuildRoadHandler`) pone un solo nodo nuevo, en Q.
- [x] CA-H061-3 (`RoadPlanJunctionsTests.ArcBranchAtATee_IsCheckedAndDrawnAlongItsFirstChord` y `ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_Overlaps`; no regresión, ver Contexto 3): para una rama en arco que llega a una T, la dirección con la que `CompoundJunction.Merge` comprueba el ángulo es la misma con la que se dibuja la plataforma: el mismo `JunctionBranch.End`. Hoy pasa. Se escribe para que un cambio futuro no los separe.
  - **Corregido tras la previa r528 (M1)**: con 2 m sobre 10 m las dos uniones daban `overlap` y se comparaba `null` con `null`. Ahora el caso es una T construible (flecha de 0,1 m sobre 40 m: primera cuerda de 10 m), con guardas de que la unión tiene `Pieces` y de que una rama hacia el final del arco da otra plataforma, así que el test falla si cambia la dirección de la rama. El hallazgo nuevo (2 m sobre 10 m da `overlap` y recta es construible) lo fija aparte `ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_Overlaps`.
- [x] CA-H061-5 (`BuildRoadTests.Build_OfTwoSectionsOfAPlanThatCross_SharesANodeWhereTheyCross` y `Preview_OfTwoSectionsOfAPlanInLine_IsNotBuildable`; TD-468, no regresión): dos tramos del mismo plano, (0;10)→(20;10) y (10;0)→(10;20), se cruzan sin unión. El plano pone un nodo en (10;10) y es confirmable, y la construcción hace lo mismo. Dos tramos solapados en línea, (0;10)→(20;10) y (5;10)→(30;10), no son construibles: dan `min_ring` (hasta la 069 daban `overlap`).
  - **Cambio de la 069** (unión de extremos, regla 11; previa r567, m2): cada extremo que cae sobre el otro tramo se une a él, en (5;10) y en (20;10). El tramo común une dos veces los mismos dos nodos: un anillo de dos, `min_ring`. `overlap` ya no describe el caso: su texto («Toca otro camino sin compartir un nodo») sería falso, porque los dos tramos comparten esos nodos. CU-20 se sigue cumpliendo. Lo que ve el jugador está en el informe de la 069 como propuesta.
  - Si pasa, `RoadPlanTopology.cs` no se toca. TD-468 se cierra solo con la 065a integrada y este criterio en verde: la 066 deja para la 065a los solapes de un trazo consigo mismo (previa r508, m4).
  - Si falla, se arregla en `RoadPlanTopology.cs` y el informe dice cuál de los dos casos fue.
- [x] CA-H061-4 (SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`; `Build_AcrossStrokesInLineOrTurningBack_KeepsTheStrokeAsThePlanReadIt` en verde; no regresión: el hash no cambia porque la partida base no da órdenes de camino): el punto del día 1 12:00 no cambia en la partida base (`b8dd4e089ab7259d` el 2026-12-20). El test de propiedad de la 057 (`BuildRoadTests`, `Random(457)`) sigue en verde.

## Archivos
Producción: 3 de 4 previstos (r527). `RoadPlanTopology.cs` no se toca: CA-H061-5 pasa.
- src/Simulation/Roads/RoadPlanRamps.cs (`Over` y `SpanOf`: cada pieza es un trozo del eje de su tramo, y su sitio en él da sus largos)
- src/Simulation/Roads/RoadPlanEvaluator.cs (`NodeSpacing` e `IsBuiltNew`: solo las paradas que se construyen)
- src/Simulation/Roads/RoadPlanJunctions.cs (`BuiltStops` pasa a pública, para que evaluador y uniones usen la misma regla)
Tests: `tests/Simulation.Tests/Roads/RoadPlanRampsTests.cs` (nuevo), `BuildRoadTests.cs`, `RoadPlanJunctionsTests.cs`.

## Fuera de alcance
El largo en rasante fija y la partición por índice (057); el encargo al partir (060, descartada); el área contada dos veces (TD-493); la salida de una rama en arco por la tangente (ver Contexto 3).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla (práctica 7) en CA-H061-1 y CA-H061-2, y **Verde final**. CA-H061-3, CA-H061-4 y CA-H061-5 son de no regresión: se anota que pasan desde el primer momento.

**Premisas comprobadas contra el código (2026-12-21, r527)**
- CA-H061-1: se da en `Over`. Test (b): el evaluador sí da la `JunctionCut` de la pieza en E (la red X une E sin imán), pero **el plano del test (b) lo rechaza `self_overlap`** (previa r528, m1): E, el último vértice, cae sobre la cuerda C→A, que no es vecina suya (`AxisSelfOverlap.Find` da (3, 0); CA-H065a-2). El test (b) prueba la superficie de un plano rechazado.
  - **Caso real, tras la previa r528 (m1)**: `Preview_OfAGradeCrossingItselfAtANewNode_LaysThePieceArrivingOnTheSecondPassOnThePlatform`. Una rasante fija (60;100)→(140;100)→semicírculo→(140;140)→(100;140)→cuarto de círculo→(80;120)→(80;60) se cruza a sí misma en E (80;100), un nodo nuevo que el eje recorre dos veces (066). Dos caminos existentes, R1 (120;80)→(120;110) y R2 (120;130)→(120;150), ponen N1 y N2 en el lazo: anillo de tres nodos, y las vueltas en arco evitan `min_radius`. El plano es confirmable. La pieza N2→E llega a E en la segunda pasada, y su último corte queda en el plano de la plataforma.
  - Fallo con el `RoadPlanRamps.cs` de `main` (comprobado poniéndolo en su sitio un momento y devolviéndolo): `Assert.All() Failure: 2 out of 2 items … Expected: 2026667 Actual: 2025566`, porque `ClosestOn` sitúa E en la primera pasada y la pieza se queda sin rampa. Con el arreglo de `34bae59d`, en verde. Es un test añadido después del arreglo, por eso el fallo se comprueba así.
- CA-H061-2: se da si P→Q es un tramo propio del plano y el trazo sigue desde Q en otro (la forma del test de la 057, `BuildRoadTests:311`). En un solo trazo P→Q→(41,5;20) el cruce en Q está a menos de la separación del extremo P en el mismo camino y `IsTheEnd` (`RoadPlanTopology.cs:179-182`) lo quita: no hay parada en Q, no hay reutilización y el caso no existe. El test usa los dos tramos.
- CA-H061-3: pasa (no regresión; tras la previa r528, M1, con una T construible). Al comprobarlo sale un defecto que la ficha no veía: con la rama en arco de 2 m sobre 10 m (y también sobre 40 m) la T se rechaza entera por `overlap`, porque la rama acaba en la primera cuerda muestreada (0,69 m; 2,5 m) y no cabe el núcleo; con la rama recta la misma T es construible. Fuera de alcance (es la salida por la tangente, M): va al informe.
- CA-H061-5: pasa (no regresión): cruce en (10;10) en el plano y en la construcción, y `overlap` en línea. `RoadPlanTopology.cs` no se toca.

**Fallo inicial** (commit `test(herramientas-de-trazado-061)`):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanRampsTests|FullyQualifiedName~BuildRoadTests|FullyQualifiedName~RoadPlanJunctionsTests" -m:1`
- CA-H061-1 (a) `RoadPlanRampsTests.Over_APieceEndingWhereItsSectionPassedBefore_LaysThePlatformAtItsEnd`: `Assert.Equal() Failure: Expected: 0 Actual: 186784` (`RoadPlanRampsTests.cs:39`): a 86,8 m sale el perfil, no el plano; `To` = 20 m.
- CA-H061-1 (b) `BuildRoadTests.Preview_OfAGradeEndingOnARoadWhereItPassedBefore_LaysItsEndOnThePlatform`: `Assert.All() Failure: 6 out of 6 items … Expected: 2000000 Actual: 2000641` (y 2001281 … 2003204): las celdas del último corte siguen la rasante.
- CA-H061-2 `BuildRoadTests.Preview_OfAPlanReusingARoadFromItsMagnet_KeepsTheSpacingOnlyFromTheNodesItBuilds`: `Assert.DoesNotContain() Failure: Filter matched in collection` (`node_spacing` 1500 en los dos tramos).
- Pasan desde el primer momento: `Build_OfAPlanReusingARoadFromItsMagnet_SplitsItOnlyAtTheNodeWhereItLeaves` (CA-H061-2, construcción), `ArcBranchAtATee_IsCheckedAndDrawnAlongItsFirstChord` (CA-H061-3), `Build_OfTwoSectionsOfAPlanThatCross_SharesANodeWhereTheyCross` y `Preview_OfTwoSectionsOfAPlanInLine_GivesAnOverlap` (CA-H061-5).
- Resumen: `Con error: 3, Superado: 66, Total: 69`.

**Verde final** (commit `feat(herramientas-de-trazado-061)` `34bae59d`):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Roads" -m:1`: `Con error: 0, Superado: 721`.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation `Superado: 2039`, Simulation `Superado: 8924`, 0 con error.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Roads" -m:1`: `Superado: 3`, 0 con error. `data/` no cambia.
- Build sin warnings; `dotnet format --verify-no-changes` sobre lo tocado: limpio. `tools/comprobar-premisas.ps1 -Rama`: sin hallazgos.
- SimCli Release `--seed 1 --days 1`: `hash day=1 time=12:00 step=360 total=b8dd4e089ab7259d` (sin cambios). El evaluador sí cuenta para la partida: decide qué órdenes `BuildRoad` se aceptan (`BuildRoadHandler.cs:35-43`) y sus superficies dan las alturas que se encargan (`:178`), y los dos cambios pueden cambiar ambas cosas (`node_spacing` quitado, rampa en E). El hash del día 1 no cambia porque la partida base no da órdenes de camino. Según «un soak por tanda… solo si toca el hash o la composición de la partida», no hace falta soak (previa r528, m2).
- Sin refactor aparte: el cambio es mínimo y no deja duplicación.

**Decisiones propias**
- `Over` no recibe los largos de fuera: los saca de dónde está la pieza dentro del eje del tramo (`ReadOnlySpan.Overlaps`, `RoadPlanRamps.cs` `SpanOf`), porque `RampedPiece.Axis` ya es un trozo de ese eje (`RoadPlanGraph.Piece`). Así no cambian `PlanEdge` ni `RoadPlanTopology.cs`. Una pieza que no sea un trozo del eje lanza `ArgumentException` (contrato interno, documentado en `RampedPiece`).
- Los largos se miden con `AxisWalk.LengthOf`, la misma suma en doble y redondeo que `ClosestOn`, así que donde el eje no vuelve sobre sí mismo `From` y `To` no cambian (los 721 tests de `Roads` siguen en verde).
- Las paradas que se construyen son las de `PlanJunctionSet.BuiltStops` sobre `_graph.Edges` (la misma regla que las uniones). Una parada que solo alcanza una pieza de anillo no se mira: ese plano ya es `min_ring`.

**Deuda (comprobar-deuda)**
- TD-493 (EXACTA, M, `RoadPlanEvaluator.cs`): **el disparador se cumple.** «La primera pantalla que muestre el coste del camino» existe desde la 017b (`9100b2af`, 2026-12-19): `ToolPanel.cs:70` muestra `road_work`. No se paga aquí (M); va al informe para que la principal la pase a `Lista`.
- TD-494 (EXACTA, S, `RoadPlanRamps.cs`, «Espera», disparador «la primera vez que se vea en la partida»): **descartada en esta rama** (previa r528, m3). La regla 2 de «Deuda técnica» pide pagar aquí una EXACTA S si cabe, o pasarla a historia `Lista` en el mismo turno. No cabe: necesita un motivo de rechazo nuevo, con su texto en `data/locale/` en y es y su marca en Presentation, más de 5 archivos con los tests y los de idioma. Motivo del descarte en la rama: **la principal la convierte en historia `Lista`** al integrar (escribir historias es suyo).
- TD-478: premisa original falsa (r507), pero sale otra consecuencia (ver Premisas, CA-H061-3): no se cierra como «no se da»; propuesta en el informe.
- TD-467 (EXACTA de `RoadPlanTopology.cs`, que no se toca) y las CARPETA (TD-481, 495, 498, 499, 501, 502, 526, 529): ninguna toca lo cambiado ni ha cumplido su disparador con esta historia.

## Revisión de código
Autorrevisión de la sesión r527 (2026-12-21), tras el filtro sin modelo (`comprobar-premisas.ps1`: sin hallazgos; batería rápida en verde). Falta la revisión independiente previa a la integración.
- Arquitectura y determinismo: todo en `src/Simulation`, sin Godot; aritmética entera o la misma suma en doble y redondeo que ya usaba `ClosestOn`; sin colecciones sin orden que afecten al resultado. Sin valores de diseño nuevos.
- `RoadPlanRamps.SpanOf`: correcto para piezas que son trozos del eje (siempre, por `RoadPlanGraph.Piece`). Las piezas son trozos contiguos y disjuntos salvo en sus extremos, así que el primer `span` que contiene `along` sigue siendo el suyo.
- `RoadPlanChecks.IsBuiltNew`: `Any` lineal sobre las paradas del plano; el plano tiene pocas, no es un bucle caliente.
- **Menor, previo y fuera de alcance:** `RoadPlanSurface.Strip` (`RoadPlanSurface.cs:56`) sigue midiendo el `along` de cada celda por la primera pasada. Las celdas de la primera pasada por E reciben 20 m y no la rampa hacia E; quedan bajo la plataforma, y la previa r459 ya lo dio por no defecto. Se anota; no se cambia.
- **Hallazgo nuevo (fuera de alcance, para la principal):** una rama en arco en una T se rechaza por `overlap` (ver Premisas, CA-H061-3).
- Veredicto de la autorrevisión: sin defectos abiertos en lo cambiado.

**Revisión independiente previa r528 (`previa-r527-061.md`, CON DEFECTOS, 4 hallazgos), arreglada en la rama (r527, 2026-12-21)**
- M1: CA-H061-3 con una T en arco construible y guardas de dirección, y un test aparte para el `overlap` de 2 m sobre 10 m (commit `test(...)` `50482ab9`).
- m1: Premisas dicen que el plano del test (b) lo rechaza `self_overlap`; caso real construible con un nodo que el eje pasa dos veces, con test (`1fdf2a7c`).
- m2: corregido el porqué del hash en CA-H061-4, Verde final y Definición de hecho.
- m3: TD-494 descartada en la rama; la principal la convierte en historia `Lista`.
- Sin cambios de producción: los tres arreglos de código son tests sobre el arreglo de `34bae59d`.
- Verde tras los arreglos: `Roads` `Superado: 723`; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation `Superado: 2039`, Simulation `Superado: 8926`, 0 con error; SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`.

## Dependencias
- Depende de: 057 (Implementada, en `main`) y **066 integrada**: la 066 cambia `PlanCrossings` y el filtro de `RoadPlanTopology.cs:146`, que es lo que comprueba CA-H061-5.
- **En serie con la 065a**, porque las dos tocan `RoadPlanEvaluator.cs`. `[PREGUNTA: aplicada la recomendada: la 065 primero, porque es el defecto que ve el usuario (caminosmal4); la 061 después, sobre main con la 065 integrada]`. Tras partir la 065 (previa r509, M3), «la 065» es la 065a: la 061 sale de `main` con la 065a integrada y puede ir en paralelo con la 065b, que no comparte archivos con ella. Orden completo: 066 → 067 → 065a → {065b, 061}; 065b → 063.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Basta el punto del día 1 12:00: la partida base no da órdenes de camino, así que el hash no cambia.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
