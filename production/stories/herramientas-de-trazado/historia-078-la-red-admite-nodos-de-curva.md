# Historia 078: La red, las piezas y la edición admiten nodos de curva (tests de cruce)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada (r610, 2026-12-22; CA-H078-5 `a + 1°` pendiente, ver «Desviaciones»; diseñada por r588; P4 decidida por el usuario el 2026-12-22; huecos de `qa-tester` cerrados por r600 el 2026-12-22)
> **Rama**: sesion/r610-078
> **Capa**: Núcleo (`Simulation.Roads`, sin Godot)
> **Tipo**: Integración (tests de cruce, con un arreglo previsto en las piezas: CA-H078-2)
> **Estimación**: M (Opus)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: C1 del informe de impacto del 2026-12-21, puntos 1, 6 y 9 de su revisión técnica. Un nodo de curva es un nodo de **dos ramas tangentes** entre dos tramos del mismo plano. El formato del comando no cambia: el plano trae un `RoadPlanSection` por tramo y `BuildRoadHandler` ya crea un nodo en cada extremo de tramo (`BuildRoadHandler.cs:60-71`, `AddNodes`); dos tramos que acaban en el mismo punto comparten nodo por `RoadStop.Identity` (`RoadPlanTopology.cs:30`). Lo que no está probado es qué hacen con ese nodo las piezas, el evaluador, la cota y la edición. Leído en el código (sin ejecutar, r588):
- `CompoundJunction` no fusiona nodos de menos de 3 ramas (`src/Simulation/Geometry/CompoundJunction.cs:161-162`) y `TerrainFollowingProfile.cs:404` no les pone plataforma: coincide con «no forman plataforma ni unión compuesta».
- **Riesgo principal (previa r589, M1): una pieza `Bend` milimétrica en el nodo de curva.** `PiecePartition.AddJunction` (`RoadPlanPieces.cs:240`) da a todo nodo de dos ramas una pieza con `JunctionBuilder.Build`. Con dos ramas opuestas `Build` casi nunca devuelve nulo; lo que decide es `IsInLine` (`JunctionBuilder.cs:271-273`): `(w + 2·Rc)·|sen Δ| ≤ 4·tol`, que con los valores de `data/` deja Δ ≤ ≈ 0,5-0,7 mrad. La rama recta apunta a su extremo exacto, pero la rama en arco sale de `HeadingOf` (`:733-750`) y de `AxisBranch.Of` (`AxisBranch.cs:19`), que leen vértices redondeados a la rejilla, y el punto medio de la 077 se redondea con `GeoRound`: Δ ≈ 1 mrad. Por encima del umbral, `WithFillet` y `AroundTheNode` dibujan una esquina de ≈ 1 mm y `AddJunction` añade una pieza **`Bend` con plataforma de unos mm²**, que no es `Junction`, que `PlatformsOf` no devuelve y cuya área cabe en cualquier tolerancia de superficie. Es lo que la nota de ADR-0016 prohíbe («no forman plataforma», D4), y que salga o no depende del redondeo: se espera en los nodos de 30° y 20° y en parte de los de 90° y 45°. Hoy no pasa porque el punto tangente queda dentro de un tramo (`BendsOf`/`Turns`, `RoadPlanPieces.cs:333-371`, no lo tratan como quiebro).
- Riesgo menor: si `Build` devolviera nulo (ramas hacia el mismo lado, fallo de `Cuts` o `ShareBorders`), las dos tiras acabarían en corte recto según su última cuerda (`Beside`, `RoadPlanPieces.cs:485`) y los cortes de un arco y una recta no coincidirían: costura.
- `SectionResolver.PlanCrossingsWith` (`SectionResolver.cs:135`) compara cada tramo con todos los demás: dos tramos vecinos comparten su extremo, que se descarta por `at != _axis[0]`; falta probar que el redondeo de un arco no da un cruce falso a 1 mm del nodo.
- `MoveNodeHandler` (`EditRoadHandlers.cs:117-126`) mueve el punto y conserva las flechas de las primitivas.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:249`); `pruebas.md` CU-05, CU-11 (fila «son nodos de 2 ramas: no forman plataforma ni unión compuesta»), CU-19 (orden y persistencia), I5, I7.
**Requisitos**: TR-cam-008, TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva» y «Guardado y hash»), D4 (partición sin huecos ni solapes), criterios 1 y 3; ADR-0014 (aprobado) línea 157 (nodos de tablero de una pasarela ordenados por id de tramo).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
Los planos de los tests se arman con `StrokeNodes.Split` (077) sobre los trazos de CU-05 y CU-11; ningún criterio depende de la herramienta.
- [x] CA-H078-1 (construir): `BuildRoad` con el plano partido de un quiebro de 90° crea 4 nodos y 3 tramos (recta, arco, recta), el arco guardado como arco (su `Stroke` original, no cuerdas); con el de 30°, 3 nodos y 2 tramos. La evaluación es Construible sin `node_spacing`, `min_radius`, `junction_angle`, `overlap` ni `min_ring`. El plano de dos curvas con un nodo de frontera (CA-H077-4, recta de `s − 1` mm) es Construible; el de la cadena de CA-H077-4b también (P6b, decisión del usuario, 2026-12-22: sus dos nodos de frontera quedan en uno, regla 3d de la 077), con un tramo que lleva dos curvas, y borrar ese tramo (`DeleteSegment`) se lleva las dos.
- [x] CA-H078-2 (partición sin costura ni pieza en el nodo, ADR-0016 criterio 2 y D4): en esos planos, en los cuatro de CA-H077-9 (90°, 45°, 30°, 20°) y en el lazo de CU-11:
  - **en un nodo de curva no hay ninguna pieza `Bend`, ninguna `Junction` y ninguna plataforma**: el test recorre todas las piezas (no solo `PlatformsOf`) y exige que las únicas que tocan el nodo sean las dos tiras, y que las dos acaben en **el mismo corte** (los mismos dos vértices, una arista interior usada dos veces en sentidos opuestos);
  - las piezas cumplen suma de áreas = área del contorno; **ninguna arista del borde cruza la banda en un nodo de curva**; el número de piezas es exactamente el de tramos más las uniones reales (así una pieza de mm² no se esconde en una tolerancia de superficie);
  - **nodo de curva frente a `IsInLine`** (texto de la previa r606, M1, 2026-12-22): un nodo de 2 ramas que sale de `Split` (077) se une con **un solo corte compartido**, a inglete como un vértice interior de la tira, cuando el ángulo entre las tangentes de sus dos ramas (`HeadingOf`) no pasa del de un giro suave de `StraightStroke` (el giro cuya flecha a radio mínimo queda bajo `tolerancia_geometrica_m`: 2·acos(1 − t/R), ≈ 51,6 mrad hoy con r = 3 m y t = 1 mm, calculado en enteros como `IsGentleTurn`). `IsInLine` no cambia, y las uniones de 3 o más ramas siguen igual (mismo hash, CA-H078-7). **Test**, para el camino más ancho y el más estrecho de `data/`: con el desvío máximo del barrido de la 077 (`StrokeNodesTurnSweep`, 24,2 mrad a 7,5° el 2026-12-22) y con una rama desviada a propósito hasta ese límite menos 1 mrad, ni `Bend` ni plataforma, y las dos tiras con los mismos dos vértices de corte; con el límite más 1 mrad, el nodo tiene su pieza de quiebro, como hoy;
  - la superficie cubierta difiere de la del plano sin partir en menos de `tolerancia_geometrica_m` × perímetro.
- [x] CA-H078-3 (sin cruces falsos): 400 planos con semilla fija (los de CA-H077-8, partidos): ningún nodo `NewNode` aparece a menos de `s` de un nodo de curva sin ser él, y el conjunto de nodos construidos es **la unión** de los nodos que da `Split` y los que da el mismo plano **sin partir** (un tramo por trazo, como se construye hoy) construido en una red vacía: sus extremos y sus cruces consigo mismo, que son los cruces reales. El número esperado es el tamaño de esa unión y se compara punto a punto (`d² < 1 mm²` cuenta como el mismo). Los planos que alguna de las dos construcciones no da por Construibles se excluyen y el test anota cuántos son.
- [x] CA-H078-4 (CU-11): el lazo de 20 × 20 m, en modo recto, con los clics (en m) (−5, 0), (20, 0), (20, 20), (0, 20), (0, −6), (−8, −6) y el camino de tierra (radio `r` leído de `data/`, 3 m hoy) **con su ancho mínimo, 1,5 m, leído de `data/logistics/roads/types.jsonc` y no escrito en el test** (con el ancho máximo, 4 m, el núcleo de la X llegaría a unos 4 m e invadiría el arco que empieza en (0, −3), a 3 m): se cruza a 90° en X = (0, 0) y sus cuatro quiebros de 90° tienen cuerda ≥ `s`, así que da **11 nodos y 11 tramos**: los dos extremos, X (4 ramas) y ocho nodos de 2 ramas en (20 − r, 0), (20, r), (20, 20 − r), (20 − r, 20), (r, 20), (0, 20 − r), (0, −6 + r), (−r, −6) (con r = 3 m: (17, 0), (20, 3), (20, 17), (17, 20), (3, 20), (0, 17), (0, −3), (−3, −6)), con ±1 mm de redondeo. El nodo (0, −3) dista de X 3 m: más que `s` y menos que la distancia mínima entre uniones de `min_junction_distance_by_width` (8-10 m según el ancho, hoy); la X **no se fusiona** con él, X sigue con 4 ramas y él con 2. El test comprueba primero, con los valores de `data/`, que `s ≤ d(X, (0, −6 + r)) <` esa distancia, y falla con un mensaje claro si un cambio de `data/` lo deshace.
- [ ] CA-H078-5 (unirse a un nodo de curva): un trazo nuevo que acaba en un nodo de curva construido lo convierte en unión de 3 ramas con su plataforma; la rama en arco sale por su tangente (070) y el ángulo se mide contra ella. Casos, sobre el nodo de inicio del arco de un quiebro de 90° ya construido, con el trazo nuevo llegando por el lado interior de la curva y el ángulo mínimo `a` = `junction_min_angle_deg` (o `junction_narrow_min_angle_deg` si los dos caminos son estrechos; el test lee el que aplica):
  - ángulo con la tangente del arco de `a + 1°`: Construible, 3 ramas, plataforma; de `a − 1°`: No construible con `junction_angle`;
  - el caso que distingue tangente y cuerda: con `δ` el ángulo que abarca la primera cuerda de muestreo del arco (leído del muestreo, anotado en el test), un trazo a `a + δ/4` de la tangente queda a `a − δ/4` de esa cuerda: es **Construible** (con la cuerda se rechazaría). Si `δ/4` sale menor de 0,1°, el test usa el arco de radio mínimo del camino más ancho de `data/` y lo anota.
  - nodo generado junto a lo construido: lo cubre la 079 (CA-H079-7, `node_spacing` en el plano); aquí no se repite.
- [x] CA-H078-6 (determinismo, ADR-0016 criterio 3): mismo hash I7 y mismo hash de la red en dos construcciones, en «reconstruido = incremental» con nodos de curva, y tras guardar y cargar (CU-19). **Vector dorado**: el hash I7 de las piezas y el hash de la red de los cuatro planos de CA-H077-9 ya construidos, anotados en el test.
- [x] CA-H078-7 (guardados anteriores): una red con un tramo de varias primitivas (recta, arco, recta en un solo tramo, como se construye hoy) se carga, da las mismas piezas y el mismo hash que antes de esta historia (valor anotado antes de tocar nada) y admite uniones nuevas.
- [x] CA-H078-8 (borrar y mover): borrar el tramo del arco de una curva de dos nodos (`DeleteSegment`) deja las dos rectas con sus nodos y la red válida; con dos curvas separadas por un nodo de frontera, borrar el tramo de una deja la otra entera. `MoveNode` sobre un nodo de curva **no rehace la curva** (P4, decisión del usuario, 2026-12-22): las primitivas conservan su flecha, y si el arco queda demasiado cerrado (baja del radio mínimo) el movimiento se rechaza, No construible con `min_radius`, y la red no cambia; nunca una excepción. Test a los dos lados del radio mínimo. (Borrar una curva de nodo único es la historia 080, P5.)
- [x] CA-H078-9 (pasarela, ADR-0014:157): test de guarda: un plano de tipo pasarela con un tramo partido en un nodo de curva conserva el orden de sus nodos de tablero por id de tramo y el mismo hash de rutas en dos construcciones. (La herramienta no puede producirlo hoy: `RoadPlanAssembler` solo manda el tipo 0.)
- [x] CA-H078-10 (cota): el perfil de dos tramos unidos en un nodo de curva es continuo en el nodo y el límite de pendiente se cumple a los dos lados (ADR-0014:123: la partición no lo relaja ni lo endurece respecto al tramo único, ± la unidad de altura).

## Archivos
Producción: **1 probable y hasta 3 condicionales (máximo 4)**, contados contra `main` `ca494cb0` (recuento rehecho tras la previa r589, M1: ya no son «0 previstos»).
- src/Simulation/Roads/RoadPlanPieces.cs (**probable**, CA-2: un nodo de dos ramas tangentes se trata como corte compartido entre las dos tiras, sin pasar por `JunctionBuilder.Build`; «tangentes» se decide en enteros con la cota de CA-H077-2b, no con un número nuevo en el código)
- src/Simulation/Geometry/JunctionBuilder.cs (condicional, alternativa a lo anterior para CA-2: la tolerancia de `IsInLine`, `:271-273`. Solo si el corte compartido no basta; cambiarla afecta a todos los nodos de dos ramas ya construidos y CA-7 tiene que seguir en verde)
- src/Simulation/Roads/SectionResolver.cs (condicional, CA-3: cruce falso junto al extremo compartido)
- src/Simulation/Roads/EditRoadHandlers.cs (condicional, CA-8)
El test de CA-2 se escribe primero y su **fallo inicial** esperado es la pieza `Bend` en el nodo de 30°. Si hacen falta más de 4, o `AxisBranch.cs`/`CompoundJunction.cs` (`src/Simulation/Geometry/`), se para y se parte (CA-2 es el candidato a historia propia).
Tests: `tests/Simulation.Tests/Roads/CurveNodeCrossTests.cs` (nuevo; los de 400 planos, `[Trait("Category", "Slow")]` si pasan de 10 s).

**Reales (r610, contra `main` `e4628d66`): 5 de producción**, dentro del tope de 5 del prompt. No se tocaron `JunctionBuilder` (`IsInLine` igual), `SectionResolver`, `EditRoadHandlers` ni `AxisBranch`/`CompoundJunction`.
- `src/Simulation/Roads/RoadPlanJunctions.cs`: `PlanJunctionSet` reconoce el nodo de curva (2 ramas del mismo ancho, giro suave entre las tangentes de sus primitivas) y le da un corte a inglete compartido en lugar de pasarlo a `CompoundJunction.Merge`.
- `src/Simulation/Roads/RoadPlanPieces.cs`: las tiras acaban en ese corte (`StripEnd`).
- `src/Simulation/Roads/RoadPlanEvaluator.cs`: dos piezas seguidas unidas por nodos de curva se comprueban como un solo eje (`AxisSelfOverlap`), no con `Touch` (el solape falso de 45° y 30°).
- `src/Simulation/Roads/RoadPlanEndJoins.cs`: un extremo libre no se une al tramo del plano con el que ya comparte su otro extremo si su pie cae junto a ese nodo (CA-3 lo encontró: un tramo más corto que el ancho quedaba sin longitud y el perfil lanzaba `IndexOutOfRangeException`).
- `src/Simulation/Geometry/StraightStroke.cs`: `IsGentleTurn` pasa a `internal` (la cota de CA-H077-2b, sin número nuevo).
Tests: `CurveNodeCrossTests.cs`, `.Network.cs`, `.Game.cs` (nuevos) y `Geometry/StrokeNodesTests.cs` (`RandomChain` pasa a `internal`).

## Fuera de alcance
Que la herramienta mande los tramos (079); el dibujo de la esquina interior (pregunta 19); recalcular la curva al mover su nodo (P4: decidido que no se rehace); borrar una curva de nodo único (P5, historia 080); la Acequia.

## Qué cambia en el hash, la huella, los vectores y el soak
- **Hash de la partida**: no cambia para lo ya construido ni para la partida del soak (SimCli no construye caminos: sin referencias a caminos en `tools/SimCli`). CA-2 obliga, casi seguro, a tocar `RoadPlanPieces` (o `JunctionBuilder`): el hash I7 de las piezas de redes **con nodos de dos ramas** puede cambiar: CA-7 fija que el de los tramos de varias primitivas no cambia, y la ficha anota qué vectores existentes se regeneran.
- **Huella de `BuildRoad`/`MoveNode`**: el formato no cambia. La huella es la de la evaluación, que tiene una parte por tramo: un plano partido tiene otra huella que el mismo trazo sin partir. No hay nada que migrar (la huella no se guarda entre sesiones).
- **Vectores dorados nuevos**: CA-6.
- **Soak**: punto del día 1 12:00 (`b8dd4e089ab7259d`) si no se toca producción; si se toca (lo previsto), soak corto de 10 días con el resto de la tanda (el resultado esperado es el mismo: la partida no tiene caminos).

## Dependencias
- Depende de: 077. No depende de la 079 ni de la 069/074.
- Desbloquea: 079 y 080. En serie con 056 y 075: se prevé tocar `RoadPlanPieces.cs` (y quizá `SectionResolver.cs`).

## Evidencias
**Fallo inicial** (r610, 2026-12-22, antes de tocar producción): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CurveNodeCrossTests&Category!=Slow" -m:1`
- `SplitTurn_HasNoPieceAtItsCurveNodes(1500, 30)` — aserción `Assert.True(through.Count == 2)`: `1 pieces at Mm2 { X = 99972, Z = 100103 }: Bend` (la pieza `Bend` milimétrica del nodo de 30°, la prevista); igual en 20° y 7,5°, los dos anchos.
- `SplitTurn_HasNoPieceAtItsCurveNodes(4000, 30)`, `SplitTurn_BuildsItsNodesAndSections_WithTheArcKept(30, 3, 2)`, `SplitTurnOnASlope_…`: `NotBuildable: overlap, NotBuildable: overlap` (`JunctionBuilder.Build` nulo en el nodo de 2 ramas, causa `overlap`).
- `BuiltTurn_HasTheSameHashesEverywhere_AndTheGoldenOnes(45)`: no se construye: `overlap` entre las dos rectas a los lados de un arco de cuerda (2,3 m) menor que el ancho (4 m).
- `NodeOfTwoBranches_SharesOneCutUpToAGentleTurn(*, -1)` y `…AtTheLargestDeviationOfTheSweep…`: `1 pieces at Mm2 { X = 100000, Z = 100000 }: Bend`.
- `Loop_HasNoPieceAtItsCurveNodes`: la cobertura difiere en 505 503 mm² de la del trazo sin partir.
- Pasan a la primera (guardas): 90° y 45° en CA-2 (sus nodos están en puntos del trazo, Δ bajo `IsInLine`), `+1 mrad` (pieza de quiebro, como hoy), CA-1 de 90°, CA-H077-4, CA-4 (lazo construido), CA-5 tangente/cuerda y `a − 1°`, CA-7, CA-8 (borrar y mover), CA-9.
- CA-7, valor anotado antes de tocar nada: hash I7 `15157007471281978338` (main `43520b5b` + merge `e4628d66`).
- No anotado arriba: `RoadEndingOnACurveNode_…(+1°)` también fallaba (`NotBuildable: overlap`), ver «Desviaciones».
- Segundo test en rojo (commit `158ebb9e`, antes del arreglo): `SplitPlan_HasNoCrossingBesideTheNodeTwoSectionsShare` — aserción `Assert.Null(thrown)`: `System.IndexOutOfRangeException` en `TerrainFollowingProfile.PointAt` (el plano 195 de la rejilla de CA-3).

**Verde final** (r610, 2026-12-22, commit `ff1b3db4`):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CurveNodeCrossTests&Category!=Slow" -m:1`: 37 superadas, 1 omitida (CA-5 `a + 1°`).
- Roads y Geometry rápidas: 1663 superadas, 1 omitida; lentas de Roads y Geometry: 28/28 (CA-3: 508 planos comparados y 292 excluidos por no ser Construibles en alguna de las dos construcciones).
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2213/2213; Simulation 9123 superadas, 1 omitida.
- `dotnet format --verify-no-changes`: limpio. `tools/comprobar-premisas.ps1`: sin hallazgos.
- SimCli Release `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d` (igual).
- **Hash y huella**: el hash de la partida no cambia (SimCli no construye caminos). El hash I7 de las piezas cambia solo en redes con nodos de 2 ramas de giro suave y mismo ancho (los nodos de curva, que antes llevaban un `Bend` milimétrico); **ningún vector existente se ha regenerado** (Roads y Geometry en verde sin tocarlos) y CA-7 sigue dando `15157007471281978338`. Vectores nuevos: CA-6. Formato de la huella sin cambios.

## Desviaciones y decisiones aplicadas
- **CA-H078-5, `a + 1°`, pendiente (sin cerrar).** `JunctionBuilder` rechaza con `overlap` toda unión por debajo de 50° por el lado exterior del arco de un quiebro de 90° a r = 3 m, con 1,5 m y con 4 m de ancho, **con o sin el corte de esta historia** (medido el 2026-12-22 desactivando el corte): la esquina (radio 2 m, tangente hasta 3 m) no cabe en un arco de 4,7 m. Es anterior a la 078 y su arreglo está en `src/Simulation/Geometry/JunctionBuilder.cs`, fuera de los archivos de la ficha: el test `RoadEndingOnACurveNode_OverTheMinimumAngle_IsAJunctionWithItsPlatform` queda escrito con `Skip` y su motivo. Propuesta para la principal: historia propia (¿se admite una esquina que pase al tramo siguiente por un nodo de curva, o se acepta que a r mínimo no haya unión bajo 50°?). `a − 1°` y tangente frente a cuerda, en verde.
- [PREGUNTA: aplicada la recomendada] CA-5 por el **lado exterior** de la curva, no por el interior que dice el texto: por dentro, a θ < 45° de la tangente, el trazo nuevo corta el arco a 2R·sen θ del nodo (3,1 m a 31°) y forma un cruce propio. Por eso el caso tangente/cuerda es el espejo: a `a − δ/4` de la tangente (`a + δ/4` de la cuerda) se rechaza con `junction_angle`.
- [PREGUNTA: aplicada la recomendada] La cota del giro suave usa el **radio mínimo más grande de los tipos** (`StrokeLimitsOf` del más estricto): en `PlanJunctionSet` una sección no dice su tipo. Hoy todos tienen 3 m.
- [PREGUNTA: aplicada la recomendada] El sentido de cada rama del nodo de curva se toma de la **primitiva del trazo** que acaba en él, no del eje muestreado: la mitad de un arco corto (7,5°) es una sola cuerda, una recta para `AxisBranch`, y sin esto el nodo daba 64 mrad y su `Bend`.
- [PREGUNTA: aplicada la recomendada] CA-9 sin capa de nodos de tablero (aún no existe en el código): el test guarda el orden de los tramos por id y el hash de dos construcciones.
- El lazo de CU-11 se desplaza +100 m para quedar dentro del mapa del test. Su cobertura no se compara con la del trazo sin partir: sin partir, su cruce sale como `Bend` y no como la `Junction` de dos tramos (17,8 m² frente a 9,0 m²); la partición y el borde lo comprueban.
- **Deuda (comprobar-deuda.ps1)**: EXACTA TD-529 en `StraightStroke.cs`: **su disparador se cumple** («cualquier historia que toque `StraightStroke.cs`»), pero su arreglo pide también `RoadPlanLimits.cs`, un sexto archivo: no cabe; propuesta a la principal para pasarla a `Lista` con historia propia (S, 2 archivos). TD-528 (disparador: `Biarc.cs`) no se cumple. Las CARPETA no se cumplen por esta rama.

## Revisión de código
Autorrevisión (r610, 2026-12-22), tras el filtro sin modelo (`comprobar-premisas.ps1` sin hallazgos y batería rápida en verde). Falta la revisión independiente previa a integrar.
- Arquitectura y determinismo: todo en `Simulation`, sin Godot; el giro suave se decide en enteros (`IsGentleTurn`); el inglete usa `DetMath.Sqrt` y `GeoRound`; `_curveCuts` es un diccionario solo de consulta (nunca se recorre).
- Datos: sin números nuevos; la cota sale de `min_curve_radius_m` y `tolerancia_geometrica_m` vía `StrokeLimitsOf` (el test de fuente `CurveLimits_AreBuiltOnlyByTheRulesReader` lo vigila).
- Código limpio: `RunBetween` (≈ 18 líneas) e `IndexOfPiece` (lineal: el número de piezas de un plano es pequeño); `TangentBranch` busca la arista con `First` (orden estable de `_edges`). `RoadPlanJunctions.cs` crece; no pasa de los umbrales de método.
- Riesgo a mirar por el revisor: el corte a inglete con ramas de sentido casi opuesto y anchos iguales; con anchos distintos el nodo sigue por `JunctionBuilder`, como hoy.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A aquí; la captura es de la 079.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
