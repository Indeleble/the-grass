# Historia 040: El plano se dibuja con las piezas de la simulación

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
> **Capa**: Presentación
> **Tipo**: UI (lógica en Presentation con test; dibujo con captura)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`. `PlanDrawing.DrawStrip` (`src/Game/Tools/PlanDrawing.cs:91-105`) hace un `TriangleStrip` por trazo desplazando cada muestra media anchura según la dirección media de sus vecinas (`SideOf`, líneas 170-175): en un quiebro cerrado el borde interior se cruza consigo mismo (triángulo más claro por doble transparencia), el exterior sale en punta, dos trazos que se cruzan se pintan uno encima de otro y dos tramos que se tocan dejan hueco y muesca. Es el greybox de la 018a-1, que no tenía piezas que dibujar.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), Requisitos visuales «Plano sobre el terreno»: «la simulación entrega tramos y uniones como polígonos que no se solapan … Se rellenan con una transparencia constante y un solo borde por polígono, de modo que las uniones no se ven más oscuras que los tramos y no hay huecos»; regla 3 («en una unión se raya el polígono de la unión»).
**ADR**: ADR-0017 (aprobado) D9 (malla dinámica con las piezas del plano: vértices `Mm2` compartidos, índices por pieza, clase por pieza; milímetros a `float` relativos a un origen local; altura de `TerrainHeightSampler` más un desplazamiento técnico; se reescribe solo cuando cambia la versión del plano); ADR-0016 (aprobado) D4 y D6.
**Ensamblado**: Presentation y Game · **APIs de Godot**: `ImmediateMesh` o `ArrayMesh`

## Criterios de aceptación
- [x] CA-H040-1: `PlanMarkModel` da, por parte del plano, sus piezas (las de la 038 sobre los trazos redondeados de la 039) con su clase; una unión toma la clase más grave de las partes que llegan a ella. `[PREGUNTA: aplicada la recomendada: la regla 3 da a la unión su propio estado, pero el evaluador aún da clases por tramo; hasta que dé partes de unión, la más grave de sus ramas]`
- [x] CA-H040-2: un triangulador sin Godot (nombre provisional `PlanPieceMesh`, en Presentation) convierte cada contorno en triángulos en metros relativos a un origen local: la suma de sus áreas es la del polígono (± tolerancia) y ningún par de triángulos de la partición se solapa, así que la transparencia es constante (sin el triángulo claro de `caminomal2.png`). Test antes que la implementación.
- [x] CA-H040-3: el borde se dibuja una vez por arista exterior de la partición, con las aristas del borde que entrega la 038 en su salida pública (CA-H038-1; `SharedVertexList` es `internal` y no se nombra desde `Presentation`): entre dos piezas vecinas no hay línea ni hueco.
- [x] CA-H040-4: `PlanDrawing` dibuja esas piezas con el material y el patrón de su clase (los de la 018a-2) y una etiqueta por parte; se reconstruye solo al cambiar la versión del plano o el resultado, nunca por fotograma, y sin reservar memoria por fotograma.
- [ ] CA-H040-5: los quiebros se ven como curvas del radio mínimo (039), los cruces de dos trazos como una sola plataforma con esquinas redondeadas y la unión en T sin muesca; ninguna esquina exterior en punta.
- [ ] CA-H040-6 (captura, la revisa el usuario): el trazado de `caminomal2.png` repetido (zigzag con quiebros de 30° a 150° y dos trazos que se cruzan), cerca y lejos, con la semilla anotada, en `production/informes/capturas/2026-MM-DD-herramientas-040-*`. Si la sesión no puede tomar capturas, lo anota y la historia queda `Implementada` con la lista de abajo.

**Qué debe mirar el usuario en la captura**: que ninguna esquina tiene punta ni el borde interior se cruza (sin zonas más claras); que el cruce de dos trazos se ve como una plaza pequeña redondeada, del mismo tono que los tramos; que donde dos tramos se tocan no hay hueco ni muesca en V; que el plano sigue apoyado en el terreno sin flotar; y que los extremos libres acaban rectos (decisión del usuario D-1, 2026-12-19: extremo recto).

## Archivos
Producción: 5, recontados contra `a79dbf7d`.
- src/Presentation/Tools/PlanMarkModel.cs (piezas por parte)
- src/Presentation/Tools/PlanPieceMesh.cs (nuevo: triangulación y borde, sin Godot)
- src/Game/Tools/PlanDrawing.cs (dibuja triángulos por clase en lugar de una tira por trazo)
- src/Game/Tools/RoadToolNode.cs (pasa las reglas de caminos al modelo; `RoadToolSetup`)
- src/Game/Valley/ValleyView.cs (`RoadToolSetupOf`, `ValleyView.cs:130-139`: añade las reglas `game.Session.RoadPlanning.Rules`; permiso P-S, D128)

## Fuera de alcance
Silueta original y etiqueta de lo ajustado (041); fantasma hasta el cursor y uniones con lo construido (046: aquí el lector de la red es uno vacío); el dibujo de los caminos construidos (render 023b y 023c).

## Evidencias
**Exigido**: test xUnit antes que la implementación para CA-H040-1 a 3 (Presentation); captura revisada por el usuario para CA-H040-5 y 6 (presentación pura).

**Fallo inicial** (firmas que compilan: `PlanPieceMesh.Of` devolvía `PlanMesh.Empty`; `PlanMarkModel.Pieces` devolvía `PlanPieceSet.Empty`)
- CA-H040-2 y 3 (`5d010539` y `c9b17aeb`, `PlanPieceMeshTests`, reproducido sobre el esbozo de `5d010539`: 20 de 20 con error): `AContour_IsCoveredExactlyByTrianglesThatDoNotOverlap` (cuadrado, L, U, puntos en línea, quiebro cerrado, peine) falla en la aserción de área: «Covered 0 of 66000000 (twice the mm²)»; `ThePiecesOfAPlan_AreCoveredByTrianglesThatDoNotOverlap` (cruce, T, `caminomal2`, quiebros) igual; `TheBorder_IsDrawnOncePerEdgeOutside_AndNeverBetweenNeighbours` en `Assert.Equal`: esperadas las aristas exteriores de la partición, real `[]` (y con aristas partidas a 1 m: esperado 242 149 mm de borde, real 0); `ASplitEdge_IsSharedByItsTwoPieces`, `AlongAStrip_TheTrianglesAreAsShortAsItsCells`, `TheMetres_AreRelativeToTheOrigin` y `AFreeEnd_EndsStraight` en `Assert.NotEmpty`; la propiedad `GridStrokes_ArePartitionedExactly_WithoutOverlaps` (pieza a pieza simple, rejilla aleatoria con semilla) en su aserción de área.
- CA-H040-1, 3 y 4 en el modelo (`bb453a81`, `PlanMarkModelTests`, 5 de 35 con error): `ThePiecesOfAPart_TakeItsClass` en `Assert.Equal`: esperado `[Buildable, Adjusted]`, real `[]`; `AJunction_TakesTheGravestClassOfItsParts` (dos filas) en `Assert.Equal`: esperado 5 piezas, real 0; `ThePieces_KeepTheVerticesAndTheBorderOfTheSimulation` en `Assert.Equal` (vértices esperados `(99250;98250)…`, real `[]`); `ReadingThePiecesAgain_GivesTheSameSet_UntilThePlanChanges` en `Assert.NotSame`. `WithoutRules_ThereAreNoPieces` pasaba ya (regresión).

**Implementación**: `0bb3483c` (`PlanPieceMesh`), `fb45f577` (`PlanMarkModel`), `45a3979f` (`PlanDrawing`, `RoadToolNode`, `ValleyView`), cada una después de su test. La lista de arquitectura (`DrawsThePieces`, siete tipos) va en el commit del test `bb453a81`.

**Verde final**: (en `45a3979f`) `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation **8846 correctas, 0 con error, 0 omitidas** (1 m 27 s); Presentation **1910 correctas, 0 con error, 0 omitidas** (5 s). Sin lentas en `Presentation.Tests` `Tools`; no cambia `data/`. `dotnet format TheGrass.sln --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos. Hash de la partida: no cambia (solo Presentation y Game; nada se monta en la raíz de la simulación).

**Captura (CA-H040-5 y 6): PENDIENTE.** Esta sesión no tomó capturas (decisión de la principal). La historia queda `Implementada`; el usuario mira lo que dice «Qué debe mirar el usuario» arriba, con `caminomal2` repetido cerca y lejos. Además: que el patrón del Ajustado (rayas) ya no sigue la dirección del camino sino los ejes del mapa (ver «Revisión de código») y que el borde, de 1 px, se lee lejos.

## Revisión de código
Autorrevisión tras el filtro sin modelo (`comprobar-premisas.ps1` sin hallazgos; batería rápida arriba). La independiente previa a integrar la reparte la principal.
- **Archivos de producción: 5**, los de la ficha: `PlanPieceMesh.cs` (nuevo), `PlanMarkModel.cs`, `PlanDrawing.cs`, `RoadToolNode.cs` y `ValleyView.cs`.
- `[PREGUNTA: aplicada la recomendada]` **Lector vacío de la red (decisión de la principal, opción 1):** `PlanMarkModel.EmptyNetwork` es una `private sealed class` en Presentation; sus métodos lanzan salvo `SectionsNear => []`. Por su firma, `IRoadNetworkReader` hace que Presentation nombre `RoadNode` y `RoadSection`: van en la lista nueva `DrawsThePieces` de `ArchitectureTests.cs` (siete tipos: `RoadPlanPieces`, `RoadPieces`, `RoadPiece`, `RoadPieceEdge`, `RoadPieceKind`, `RoadNode`, `RoadSection`), con el comentario de que solo aparecen en esa firma y son valores. La 046 sustituye el lector vacío por el de verdad.
- `[PREGUNTA: aplicada la recomendada]` **Clase de una unión (CA-1):** la más grave de las partes que llegan a ella, es decir, de las secciones de las piezas que comparten un vértice con su plataforma (más la suya). Orden de gravedad: el del enum `PlanMarkClass` (Desconocida < Construible < Ajustada < No construible). Una rama sin respuesta no rebaja la unión.
- **Clase por sección, no por trazo:** las piezas toman la clase de `evaluation.Parts[pieza.Section]`, que el evaluador da por sección del plan ensamblado. Las etiquetas siguen por trazo (`Marks`), como en la 018a-2.
- **Sin reglas en Game:** `Game` no puede nombrar `IRoadRulesReader` (`Game_NamesNoWorkingStateOfTheSimulation` lee sus fuentes), así que `ValleyView` crea el `PlanMarkModel` con `game.Session.RoadPlanning.Rules` y lo pasa en `RoadToolSetup.Marks`; `RoadToolSetup.WidthM` desaparece (la anchura sale de las reglas).
- **Reconstrucción (CA-4):** el modelo corta las piezas una vez por versión del plan (`PieceCutter`) y las reclasifica solo al llegar otro resultado; `Marks` y `Pieces` se rehacen juntos, y `RoadToolNode` sigue comparando la referencia de `Marks`. `PlanDrawing` vuelve a subir la malla solo entonces: en fotogramas sin cambios no reserva nada.
- **Origen local (ADR-0017 D9):** el nodo del dibujo se coloca en el origen de la malla y los vértices van en metros relativos; las etiquetas usan `GlobalPosition`. La altura es `TerrainHeightSampler` en el punto absoluto más `LiftOverGroundM`; las aristas largas se parten al lado de una celda.
- **Patrón:** las UV van en metros del mapa para que dos piezas vecinas continúen el patrón sin costura; por eso las rayas del Ajustado ya no siguen el camino. Es greybox; si el usuario lo quiere a lo largo, haría falta la dirección de la tira en la pieza (otra historia).
- **Borde:** una superficie de líneas por clase, del color de la clase oscurecido (`BorderShade`): 1 px de Godot.
- **Deuda** (`comprobar-deuda.ps1 -Rama`): CARPETA **TD-527** (`StraightStrokeLimits` repetida): ahora hay una tercera copia en `PlanMarkModel.PieceCutter` (la misma construcción que `RoadPlanController.ToolOf`); unificarla pide tocar el controlador (7.º archivo): para la principal, que añada `PlanMarkModel.cs` a sus archivos. EXACTA **TD-369** (tests de arquitectura en dos sitios): **su disparador se ha cumplido** («siguiente cambio de los tests de arquitectura»), pero moverlo pide escribir `tests/Simulation.Tests/Architecture/`, que no está reclamado: para la principal (pasarla a `Lista`). EXACTA TD-368: su disparador (una clase de `Game` que lea una publicación) no se cumple.

## Dependencias
- Depende de: 038 y 039; 018a-2 (Implementada: materiales por clase).
- En serie por `ValleyView.cs` con render 020, 023b, 023c y 026 y con 018b-1b; por `RoadToolNode.cs` y `PlanDrawing.cs` con 041, 045 y 046.
- Desbloquea: 041 y 046.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
