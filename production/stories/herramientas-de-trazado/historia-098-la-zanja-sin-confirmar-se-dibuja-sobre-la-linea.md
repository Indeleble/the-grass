# Historia 098: La zanja sin confirmar y su fantasma se dibujan sobre la línea trazada, con bordes rectos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada (2026-12-25; pendiente la captura y su revisión por el usuario)
> **Capa**: Presentación (con una función pura de geometría en Simulation)
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743, previa r745: 4 archivos y en serie con 094, 096, 097 y 091; lazo y U estrecha; dónde se prueba cada criterio; repaso m4: ruta `src/Game/Valley/ValleyView.cs`)

## Decisión tomada (usuario, 2026-12-24)
Lo que menos le gusta de las capturas `production/informes/capturas/2026-12-24-088c-*` es que las diagonales salen en escalera, sin líneas rectas. Ya estaba decidido (D37, `production/informes/decisiones-2026-12-12.md`: la rejilla nunca se ve) y nunca llegó a una historia. El plano de terreno sin confirmar y el fantasma se dibujan sobre la línea trazada, con su ancho y bordes rectos, no casilla a casilla. El terreno ya excavado queda fuera: lo trata un prototipo aparte (pendiente del visto bueno del usuario).

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Requisitos visuales y sonoros»: «La rejilla nunca se ve» (D37), «Plano sobre el terreno» (transparencia constante, un borde), «Validez sin depender del color» (regla 3) y regla 18 (el fantasma se prolonga hasta el cursor).
**Pruebas**: CA-97 (captura).
**Requisitos**: TR-trazado-007 (dibujo del plano), TR-trazado-008 (lógica de presentación probada sin Godot).
**ADR**: ADR-0016 (aprobado), D4 y D5 (la banda de un trazo); ADR-0017 (aprobado), D9.
**Ensamblados**: Simulation (geometría pura) y Presentation · **APIs de Godot**: ninguna nueva

### Qué hay hoy (leído en el código, `9c472de5`)
- `TrenchMarks.Build` y `TrenchMarks.Ghost` (`src/Presentation/Tools/TrenchMarks.cs:47-80`) piden `StrokeBand.Cells` y dibujan el contorno de la unión de celdas (`CellOutline.Rings`): de ahí la escalera. La 088c lo fijó así a propósito (criterio «la zanja se ve como las celdas que se van a excavar», H1 de la previa r684); esta historia lo sustituye.
- `StrokeBand.Polygons` (`src/Simulation/Geometry/StrokeBand.cs:18-32`) ya da la banda exacta: un rectángulo por cuerda y un triángulo que cierra el lado exterior de cada quiebro. Es la banda de la que el evaluador saca las celdas (`StrokeBand.Cells` → `PathFootprint.Cells`: celdas con el centro dentro, más las que cruza el eje). Los rectángulos de dos cuerdas seguidas se solapan por el lado interior del quiebro, así que no sirven tal cual como piezas.
- El evaluador da una parte por trazo, en su orden (`TerraformingPlanEvaluator.cs:66-69`), y `TrenchMarks.ClassAndTexts` le pone su clase a todas las piezas del trazo.

## Qué pasa con cada cosa (decidido aquí)
- **Estados por parte.** No cambian: una parte por trazo; la banda entera del trazo lleva el color y la trama de su clase (construible, con aviso, no construible, sin respuesta), y su marca de texto sigue en el mismo sitio. El aviso «tramo sin excavar (N m²)» sigue igual, con la superficie real de las celdas.
- **Lo que la simulación excava de verdad.** No cambia nada: `StrokeBand.Cells`, el comando, la huella y el hash son los de hoy. La banda dibujada es la forma pedida (ancho exacto); lo que se cava son las celdas de 2 m cuyo centro cae dentro de esa banda o que cruza el eje. En una diagonal el corte real seguirá en escalera y puede ser una fila más ancho o más estrecho que la banda según el desfase. Los costes del panel son los del corte real. `[PREGUNTA: aplicada la recomendada: se acepta esa diferencia entre el plano y el resultado hasta que el prototipo del terreno excavado diga cómo se ve lo cavado; es la segunda excepción a «lo dibujado es lo validado» y, si el usuario la acepta, se propone anotarla en la especificación]`.
- **Lo confirmado y lo excavado.** Fuera: el terreno excavado (prototipo aparte) y las marcas de obra de terreno (no existen aún).

## Criterios de aceptación
- [x] CA-H098-1 (`StrokeBandTests`): `StrokeBand.Outline(eje, ancho)` da, para un trazo recto en diagonal de (0, 0) a (20 m, 14 m) y ancho 2 m, un solo anillo de 4 vértices, antihorario, cada uno a 1 m del eje en perpendicular (± 1 mm). Test antes que el cambio (firma que compile primero y devuelva vacío; aserción que falla: el anillo tiene 4 vértices). · StrokeBandTests.Outline_OfADiagonalStroke_…
- [x] CA-H098-2: con un quiebro, un solo anillo simple: en el lado exterior, las dos esquinas de los rectángulos (el mismo triángulo de cierre que `Polygons`); en el lado interior, un único vértice donde se cortan los dos bordes. Su área es la de la unión de `Polygons` (± 1 mm por vértice) y contiene todos sus vértices: lo dibujado es la banda de la que salen las celdas. Cuerdas en línea no añaden vértices; cuerdas de longitud cero se saltan. · Outline_AtABend_…, Outline_SkipsChordsOfNoLength…, Outline_OfAnyStroke_…
- [x] CA-H098-3 (`StrokeBandTests`, Simulation): `Outline` nunca devuelve un anillo que se cruza a sí mismo; cuando un solo anillo no puede ser simple, da varios anillos simples (por tramo, como `Polygons`). Casos, cada uno con su test que comprueba que ningún par de lados no contiguos de un mismo anillo se corta: (a) el vértice interior no cabe (un tramo más corto que lo que pide el quiebro, o un quiebro de casi 180°); (b) **un lazo**: el trazo pasa sobre sí mismo (por ejemplo (0, 0), (20, 0), (20, 20), (10, 20), (10, −10) con 2 m); (c) **una U estrecha**: dos brazos paralelos más juntos que el ancho ((0, 0), (20, 0), (20, 1), (0, 1) con 2 m), cuyos quiebros son todos correctos por separado. En (b) y (c) las piezas pueden solaparse (historia 101), pero ninguna se cruza. · Outline_WhenOneRingWouldNotBeSimple_…, Outline_OfAnyStroke_…
- [x] CA-H098-3b (`TrenchMarksTests`, Presentation; `EarCutting` es `internal` de Presentation y no se prueba desde Simulation): para los trazos de CA-H098-2 y de CA-H098-3 (a), (b) y (c), la malla de cada pieza se triangula entera (`PlanMesh.Failure` nulo, o la comprobación equivalente de `PlanPieceMesh`): ninguna zanja se dibuja a medias. · TrenchMarksTests.EveryPieceOfATrench_IsCutIntoTrianglesWhole
- [x] CA-H098-4 (`TrenchMarksTests`): un trazo da una pieza por anillo, con la clase de su parte; dos trazos con partes Construible y No construible dan piezas de esas dos clases; sin respuesta, clase desconocida y «calculando». Las marcas (una por trazo, sus textos y sus puntos) no cambian. · AStrokeThatCannotBeOneRing_…, TheClassOfAPiece_…, WithoutAnAnswer…, AMarkPerStroke_…
- [x] CA-H098-5 (la rejilla no interviene): desplazar el trazo (700 mm, 300 mm) desplaza todos los vértices de las piezas exactamente lo mismo; ningún test exige vértices en múltiplos de la celda. Cambian los tests de `TrenchMarksTests` que hoy fijan el contorno de celdas. · MovingAStrokeByPartOfACell_…, AStraightTrench_…
- [x] CA-H098-6: el fantasma es el anillo del tramo del último punto al cursor, con el ancho del plano y clase desconocida; ninguno sin trazo en curso ni con el cursor sobre el último punto. `[PREGUNTA: aplicada la recomendada: el fantasma no recorta el final del plano; en el interior del quiebro se solapan una cuña hasta el clic (historia 101)]` · TheGhost_IsTheBand…, WithTheCursorOnTheLastPoint_…, WithoutAStrokeInProgress_…
- [x] CA-H098-7: el mismo conjunto mientras no cambian plano ni respuesta (el test de hoy, en verde). · WhileNothingChanges_…
- [x] `CellOutline` y lo que quede sin uso se retiran en un commit `refactor(...)` aparte. · commit refactor
- [ ] Captura (la revisa el usuario): la misma escena de `2026-12-24-088c-1-antes-de-confirmar.png` (vertical, diagonal y quiebro, con fantasma), más un trazo no construible. Qué debe mirar: bordes rectos en la diagonal, ancho constante, un solo borde, trama por clase, ninguna casilla.

## Archivos
Producción: 6 (tope de 6). Los 4 del plan (recontados contra `9c472de5` tras la previa r745), más `JunctionLimits.cs` y el nuevo `JunctionOverlap.cs` (arreglos de la previa r805). El recorte al mapa vuelve a pasar la forma de la rejilla por `TrenchSight` y `ValleyView`.
- src/Simulation/Geometry/StrokeBand.cs (`Outline`: pura, junto a `Polygons` para compartir las esquinas exactas; no la usa ningún proceso)
- src/Presentation/Tools/TrenchMarks.cs (piezas desde `Outline`; sin `CellOutline`. Sin celdas, el parámetro `GridShape shape` del constructor primario (`:22`) queda sin leer: CS9113, que `Directory.Build.props:5` convierte en error; se quita)
- src/Presentation/Tools/TrenchSight.cs (pasa la forma de la rejilla a `TrenchMarks`, que la usa para recortar la banda al mapa)
- src/Simulation/Geometry/JunctionLimits.cs (pierde `JunctionOverlap`)
- src/Simulation/Geometry/JunctionOverlap.cs (nuevo: `JunctionOverlap` en su archivo; `Outline` usa `AreClear` para comprobar que el anillo es simple)
- src/Game/Valley/ValleyView.cs (construcción de `TrenchSight`; con la forma de la rejilla queda como en `main`)
Si al quitar `shape` saliera un quinto archivo de producción más allá de estos: parar y consultar.
Tests: `tests/Simulation.Tests/Geometry/StrokeBandTests.cs`, `tests/Presentation.Tests/Tools/TrenchMarksTests.cs` (y `TrenchSightTests.cs` si alguno fija vértices).

## Fuera de alcance
- Lo que sobresale del mapa no se dibuja (decisión propia r804, previa r805): la banda y el fantasma se recortan al rectángulo del mapa.
- Donde dos trazos se cruzan, o uno pasa sobre sí mismo (CA-H098-3 (b) y (c) exigen que ahí haya varias piezas simples), las piezas se solapan y se ven más oscuras (hoy una celda compartida se dibuja una vez): historia 101.
- El terreno ya excavado y su borde: prototipo aparte, pendiente del usuario.

## Dependencias
Depende de: 088c (integrada). No depende de 094-097.
En serie (mismo archivo `TrenchMarks.cs`) con 099 (y con la 100b si su fantasma lo pide): va **antes** de ellas (la 099 solo cambia de dónde sale el ancho).
En serie también con la 096 (`TrenchSight.cs`) y con 094, 097 y 091 (`ValleyView.cs`): **no** va en paralelo con ellas. No toca `TerrainPlanController.cs` ni `TerrainToolNode.cs`: puede ir en paralelo con 095, 088e, 088e2 y 092 (comprobarlo al repartir contra sus archivos).
Desbloquea: 101.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar. Saldrá TD-534 (el faldón del mapa) como EXACTA por `src/Game/Valley/ValleyView.cs`: no se paga aquí, la paga [render 041](../render-del-terreno-y-camara/historia-041-el-faldon-sigue-al-terreno-del-borde.md); el cambio de esta historia en ese archivo es solo quitar un argumento.

## Qué cambia en el hash, la huella y el soak
Nada: `Outline` es una función pura que solo usa la presentación; las celdas, el comando y la huella no cambian. Basta el punto del día 1 12:00.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio y captura.
**Fallo inicial** (firma `StrokeBand.Outline` que compila y devuelve vacío):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StrokeBandTests"`: 11 con error, 9 en verde. `Outline_OfADiagonalStroke_…` y `Outline_AtABend_…`: `Assert.Single() Failure: The collection was empty`; `AWidthThatIsNotPositive_Throws`: `Assert.Throws() Failure: No exception was thrown`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TrenchMarksTests"`: 4 con error, 13 en verde. `AStraightTrench_…`: `Expected [(5000, 4800) …] Actual [(4000, 4000) …]` (el contorno de celdas).
**Verde final** (2026-12-25):
- `dotnet build TheGrass.sln`: 0 avisos, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentación 2458 en verde; Simulación 9512 en verde y 1 omitida.
- Lentas: `Simulation.Tests` `~Geometry` 27 en verde; `Presentation.Tests` `~Tools` 4 en verde.
- `tools/comprobar-premisas.ps1`: sin hallazgos.

**Arreglos de la previa r805** (4 hallazgos y 2 deudas):
**Fallo inicial** (firmas con la forma de la rejilla, sin usarla):
- `StrokeBandTests`: 5 con error, 20 en verde. `Outline_OfTheNearlyStraightStroke…`: `Assert.Single() Failure: The collection contained 3 items`; `Outline_OfAnyNearlyStraightBend…`: `3 rings, trial 5, width 16000`; `Outline_AlongOrAcrossAnEdge…`: `Assert.InRange() Failure: Value not in range`.
- `TrenchMarksTests`: 7 con error, 17 en verde. `ANearlyStraightStrokeWithALoop…` (8 y 20 m) y `AnyStrokeOfNearlyStraightBends…`: `a piece of 7 vertices is not a simple polygon…`; `ATrenchAndItsGhostByAnEdge…`: `Value not in range`.
**Verde final** (2026-12-25): build sin avisos, `dotnet format` sin cambios; rápidas: Presentación 2465, Simulación 9517 y 1 omitida. Lentas: Simulación `~Geometry` 27 en verde (12 min 37 s), Presentación `~Tools` 4 en verde.

**Captura**: NO TOMADA. `run_project` de godot-mcp-runtime pidió confirmación y, sin usuario delante, se canceló. Pendiente: la escena de `2026-12-24-088c-1-antes-de-confirmar.png` (vertical, diagonal y quiebro, con fantasma) más un trazo no construible. Qué mirar: bordes rectos en la diagonal, ancho constante, un solo borde, trama por clase, ninguna casilla.

**Decisiones propias**:
- Si algún quiebro no permite un solo anillo, el trazo entero se dibuja por piezas (las de `Polygons`), no solo el tramo conflictivo: ahí se ve más oscuro y con bordes internos (historia 101).
- El vértice interior exige además que cada cuerda llegue hasta la esquina interior de la otra; si no, el anillo dejaría fuera parte de la banda.
- Por debajo de 90° el vértice interior sale del inglete de los dos desplazamientos; desde 90°, del cruce de los bordes (estabilidad del redondeo).
- Dos esquinas exteriores a 2 mm o menos son una (valor técnico).
- El vértice interior puede quedar hasta 2 mm antes del inicio de la cuerda que sale (redondeo de un quiebro casi nulo).
- No se dibuja ninguna pieza de altura media menor de 2 mm + medio ancho / 500 (22 mm con 20 m): no se ve y no se podría triangular.
- `StrokeBand.cs` pasa de las 300 líneas orientativas: banda, anillo y recorte comparten cuerdas y predicados.

**Deuda** (`comprobar-deuda.ps1 -Rama`): EXACTA TD-213, TD-214 y TD-244 por `JunctionLimits.cs`, que solo cambia de visibilidad. De TD-213 se paga la parte de `JunctionOverlap` (archivo propio); `BranchAxis` y `Between` quedan para `r691-079b`, que los tiene reclamados. TD-214 y TD-244: historia 030 de geometria-compartida (medición). TD-534: render 041. Ninguna CARPETA tiene su disparador cumplido por este cambio.

## Revisión de código
Autorrevisión de la sesión (2026-12-25), sobre `main...sesion/r804-herramientas-098`; la revisión independiente queda pendiente.
- Arquitectura y determinismo: `Outline` es pura y entera, sin Godot; ningún proceso la llama. `Cells` y `Polygons` dan lo mismo que antes (solo se reutilizan `Chord.At` y `Chord.Turn`).
- Tests: rojo en el commit de tests; un barrido de 300 trazos compara lo cubierto por los anillos con lo cubierto por `Polygons`.
- Código: El paso de un quiebro está en `Sides.TryBend`. Sin comentarios desfasados: el resumen de `Cells` ya no dice que es lo dibujado.
- Sin hallazgos abiertos en el código. Pendiente: la captura.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: función pura sin uso en procesos.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
