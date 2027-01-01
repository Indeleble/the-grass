# Historia 046b: El camino fantasma en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r587-046b
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: partición de la 046 (recuento del 2026-12-21: 7 archivos). La lógica está en la 046a (integrada). Especificación `interfaz/herramientas-de-trazado`, regla 11 «Camino fantasma» y Requisitos visuales; ADR-0016 D6/D8 y ADR-0017 D9 (aprobados).

## Criterios de aceptación
Los de la sección «Partición» de la ficha 046, con sus mismos números:
- [x] CA-H046b-1: `RoadToolNode` entrega el punto resuelto al modelo cada fotograma; fuera de `Roads`/`Draw` llama `Follow(null, red)`, con test. — Lo hace `RoadMagnetCursor.Frame` (el nodo le pasa el modelo): `Frame_NothingInReach_StillGivesTheResolvedPoint`, `Frame_WithAStrokeInProgress_TheGhostGoesToTheResolvedPoint`, `Frame_OutOfDrawing_LeavesNoGhost` (Editar y herramienta cerrada), `Frame_NothingMoved_WithTheGhost_CutsNothingAndReservesNoMemory`. El ratón se lee de la posición real (`GetViewport().GetMousePosition()`), como en la 045.
- [~] CA-H046b-2: `PlanDrawing` dibuja `Ghost.Pieces` mientras hay fantasma, con borde más tenue; las piezas `ChangesExisting` como «existente que cambia» (ADR-0017 D9); `GhostFailure` se avisa una vez. — Lógica: `ChangingPiecesTests` (4). Dibujo: **pendiente de captura**.
- [ ] CA-H046b-3: la malla del fantasma se mide en el valle (≤ 1 ms por fotograma); se anotan los números. — **Pendiente**: hace falta el juego con ventana (abajo). La malla en CPU ya está medida en la 046a (p95 2,8-2,9 ms en Release, por encima del límite; lo arregla la 076, exceso aceptado por el usuario el 2026-12-22).
- [ ] CA-H046b-4 (captura, la revisa el usuario): con un camino construido, el cursor cruzándolo, acabando en él y pasando cerca de un nodo; semilla anotada. — **Pendiente de captura** (pasos abajo).
- [x] CA-H046b-5: el anuncio lee la rama sobre el trazo ajustado del fantasma (`RoadPlanAssembler`, `AxisBranch.StopsOf`) y la rama nueva con la primitiva real hasta el cursor; test con el quiebro redondeado y la rama a ±0,5° de `union_angulo_min_grados` (cierra P3 de la previa r570). — `OnTheLineOfAStrokeOfThePlanNextToARoundedBend_TheAngleIsToTheFittedLine` (±29,5°, ±30,5°), `OnAMiddlePointOfThePlan_WithTheFittedPlan_JoinsItFromTwoToThree`; cableado: `Frame_OnTheLineNextToARoundedBend_AnnouncesWithThePlanOfTheGhost`.

## Archivos
Producción: 5 (recontados contra `main` `ca494cb0`; `PlanMarkClass.cs` no se toca, `PlanGhost.cs` sí):
- `src/Presentation/Tools/RoadMagnetCursor.cs` (`Resolved`; `Frame` llama a `Marks.Follow` y el anuncio lee `Ghost.WithTheClick`; `RoadMagnetCursorSetup.Marks`)
- `src/Presentation/Tools/MagnetAnnouncement.cs` (`FittedPlan`: ramas y rama nueva sobre el plano ajustado; `SpanCrosses.AxisOf(Stroke)`)
- `src/Presentation/Tools/PlanGhost.cs` (`PlanGhost.WithTheClick`; `ChangingPieces`, `PlanMeshPair`, `PlanMeshPairCache`)
- `src/Game/Tools/RoadToolNode.cs` (pasa el modelo al cursor; dibuja el fantasma y su parte «calculando»; avisa una vez de `GhostFailure`)
- `src/Game/Tools/PlanDrawing.cs` (dos mallas: lo demás y «existente que cambia», con su color y rayas verticales anchas; borde tenue del fantasma)

Tests: `tests/Presentation.Tests/Tools/ChangingPiecesTests.cs` (nuevo), `RoadMagnetCursorTests.cs`, `MagnetAnnouncementTests.cs`.

## Dependencias
- Depende de: 046a y 045 (integradas); de la 076 salvo que el usuario acepte el exceso de coste (aceptado el 2026-12-22).

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` El cursor del imán llama a `Follow` (no el nodo): así CA-H046b-1, también `Follow(null)` fuera de Trazar, se prueba en Presentation, y el anuncio puede leer el fantasma del mismo fotograma. Dónde: `RoadMagnetCursor.Frame`.
- `[PREGUNTA: aplicada la recomendada]` El anuncio lee el plano con el clic que ya ensambla el fantasma (`PlanGhost.WithTheClick`), sin ensamblarlo otra vez. Sin fantasma (sin trazo en curso, demasiado cerca), lee el trazo dibujado, como antes. Si el plano ajustado no tiene en ese punto tantas ramas como el dibujado (un anillo que el clic cierra es una sola sección con él), también. Dónde: `FittedPlan.Site`.
- `[PREGUNTA: aplicada la recomendada]` «Existente que cambia» no es un valor nuevo de `PlanMarkClass` (sería un 6.º archivo): `PlanDrawing` dibuja aparte, con una segunda malla, las piezas `ChangesExisting` **sin clase**. Con la clase de la respuesta se dibuja la clase: la validez no se tapa. En el fantasma no tienen clase. Dónde: `ChangingPieces.Split`.
- `[PREGUNTA: aplicada la recomendada]` El borde tenue es el mismo borde con alfa 0,35 (`GhostBorderAlpha`), en las partes sin clase mientras hay fantasma. Lo que el clic conserva, con su clase, guarda su borde. Es un valor del greybox junto a los demás del dibujo del plano (colores, sombra del borde, patrón), ninguno de los cuales está aún en `data/`; se mueven juntos cuando el dibujo lea los datos de presentación (ADR-0017 D9). Por eso no se ha reclamado ningún archivo de `data/`.
- `[PREGUNTA: aplicada la recomendada]` Color de «existente que cambia»: violeta (0,7; 0,45; 0,95), rayas verticales de 4 px cada 8 (las de «ajustado» son horizontales). A confirmar con la captura.
- `[PREGUNTA: aplicada la recomendada]` La parte fantasma lleva su texto «calculando» (la `Mark` de la 046a) como las demás marcas.
- Sin textos nuevos: el fantasma usa `tools.status.calculating`, ya en `data/locale`. Los avisos de fallo son diagnósticos en inglés (`GD.PushWarning`).

## Evidencias
**Fallo inicial** (`2110c555`; firmas sin comportamiento: `Resolved` nunca se asigna, el cursor no llama a `Follow`, `Of` ignora el plano con el clic, `ChangingPieces` y `PlanMeshPairCache` lanzan `NotImplementedException`):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ChangingPiecesTests|FullyQualifiedName~RoadMagnetCursorTests|FullyQualifiedName~MagnetAnnouncementTests" -m:1`
```
Con error Split_TakesApartThePiecesThatChangeABuiltRoadWithNoClass — System.NotImplementedException
Con error Split_APieceThatChangesABuiltRoadWithAClass_StaysWithTheOthers — System.NotImplementedException
Con error Split_WithNothingThatChanges_GivesTheSameSet — System.NotImplementedException
Con error MeshPair_HasTheTrianglesOfEachSet_AndItsBorder — System.NotImplementedException
Con error Frame_NothingInReach_StillGivesTheResolvedPoint — Assert.IsType() Failure: Value is null
Con error Frame_WithAStrokeInProgress_TheGhostGoesToTheResolvedPoint — Assert.Equal() Failure: Expected [<50. 50>, <80. 80>]; Actual null
Con error Frame_NothingMoved_WithTheGhost_CutsNothingAndReservesNoMemory — Assert.Equal() Failure: Expected 1, Actual 0
Con error Frame_OnTheLineNextToARoundedBend_AnnouncesWithThePlanOfTheGhost — Assert.Equal() Failure: Expected PlanSpan, Actual null
Con error OnTheLineOfAStrokeOfThePlanNextToARoundedBend_TheAngleIsToTheFittedLine(29,5, CannotJoin) — Expected CannotJoin, Actual TJunction
Con error OnTheLineOfAStrokeOfThePlanNextToARoundedBend_TheAngleIsToTheFittedLine(-30,5, TJunction) — Expected TJunction, Actual CannotJoin
Con error: 10, Superado: 65 (los de antes; OnTheLine…(30,5) y (-29,5) dan lo mismo con el trazo dibujado; Frame_OutOfDrawing_LeavesNoGhost es guarda y pasa con el esbozo)
```
El arco ajustado por el quiebro dibujado sale del pie girado hacia el sur: en el lado sur la rama se lee más estrecha y en el norte más ancha de lo que lee el evaluador (P3 de la previa r570).

**Verde final** (tras `f9475080` y `43826320`):
- Los de la historia, con `PlanGhostTests`: 86/86. Una corrección del test tras el rojo: `…ReservesNoMemory` leía `Ghost` por primera vez dentro de la medida y medía el clasificado inicial (448 B), no un fotograma quieto. Ahora lo lee en el calentamiento, como el juego, que lo lee en cada fotograma. No hubo que cambiar el código.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2212/2212, Simulation 9015/9015.
- Lentas de lo tocado: `tests/Presentation.Tests --filter "Category=Slow&FullyQualifiedName~Tools"` 4/4. Sin cambios en `data/` ni en Simulation.
- `dotnet build src/Game/TheGrass.Game.csproj`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes` sobre lo tocado: limpio. `tools/comprobar-premisas.ps1`: sin hallazgos. `tools/comprobar-deuda.ps1 -Rama`: sin deuda abierta en lo tocado (al empezar y al final).
- SimCli no se pasa: no cambia Simulation ni la raíz de composición. El día 1 12:00 sigue siendo `b8dd4e089ab7259d` por construcción.

**Arreglos de la previa r590** (2026-12-22):
- M1. Fallo inicial (`67f68e1e`): `OnASpanOfTheStrokeInProgress_WithAFinishedStrokeNearby_IsAJunctionInTWithTheFittedPlan`: `Assert.Equal() Failure: Expected TJunction, Actual CannotJoin`. El anuncio leía las mitades del trazo terminado cercano, casi paralelo a la rama nueva. Arreglo (`fcf16634`): `FittedPlan` lee solo los lados ajustados del trazo que engancha el imán (los dos extremos son puntos suyos), con el pie a media anchura como mucho. El trazo en curso, que el ensamblador deja en una sola sección con el clic, se lee como está dibujado.
- m1 (`47ea5642`, refactor): `RoadPlanTopology.SampleAxis` pasa a público y el anuncio lo usa. La copia `SpanCrosses.AxisOf(Stroke)` desaparece. `RoadPlanTopology` entra en la lista de `ArchitectureTests` (DrawsThePieces), igual que `AxisBranch`.
- m3 (`324697bc`, refactor): `FittedPlan` va a su propio archivo.
- m2 se descarta en esta rama: los colores y el alfa del fantasma en `PlanDrawing.cs` siguen el criterio del resto de los colores del plano. Es la misma deuda que TD-519; la principal la amplía con `src/Game/Tools/PlanDrawing.cs`.
- Verde: `Tools` de Presentation 474/474. `Architecture` y `RoadPlanTopology` de Simulation 521/521. `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2213/2213, Simulation 9015/9015. Lentas de Roads: 3/3. `dotnet build src/Game`: 0 advertencias. SimCli Release `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d`, sin cambios (en Simulation solo cambia la visibilidad).
- `comprobar-deuda.ps1 -Rama`: aparecen TD-368 (su disparador, una clase de `Game` que lea una publicación, no se cumple) y TD-467 (ya tiene la historia 075). Ninguna se paga aquí.

**Captura y medida pendientes** (CA-H046b-2, -3, -4; sesión sin ventana: no se ha tomado ninguna ni se da por hecha). Para reproducirlas:
1. Lanzar el juego desde `src/Game` con `-- --seed development` (`HostedGame.DevelopmentSeed`) y esperar al valle.
2. C (caminos, Trazar). En llano, construir un camino recto de unos 40 m con un nodo intermedio (clic, clic, clic, Intro y confirmar; la obra es al instante).
3. Empezar un trazo nuevo a unos 15 m del camino y capturar con el cursor: (a) al otro lado del camino, de modo que el fantasma lo **cruce** (plaza en X; el camino construido partido con el violeta de «existente que cambia»); (b) **acabando** a mitad del camino (T, el camino partido en violeta); (c) a menos de 3 m del **nodo** intermedio (unión al nodo, 2 → 3 ramas); (d) suelto, lejos de todo (solo el tramo fantasma con borde tenue y «calculando»).
4. Hacer clic en (b) y comprobar que la forma no salta: lo que se ve es lo que se construye.
5. Medida (CA-H046b-3): con el perfilador de Godot (o un `Stopwatch` temporal alrededor de `PlanDrawing.DrawMesh`), mover el cursor en (a) sobre el plano de 39 puntos de la 046a y anotar el p50 y el p95 de la subida de la malla.

**Qué debe mirar el usuario**: lo de la ficha 046; además, que el borde del fantasma se ve más tenue que el de lo colocado, y que el violeta con rayas verticales se distingue de «ajustado» (rayas horizontales) también sin color.

## Revisión de código
Autorrevisión de la sesión (2026-12-22), tras el filtro sin modelo (`comprobar-premisas.ps1` sin hallazgos, batería rápida en verde). Falta la revisión independiente previa a integrar.
- Arquitectura: sin Godot en Presentation. El anuncio lee el plano que ensambla el fantasma con el ensamblador de la herramienta y `AxisBranch`/`StopsOf` de la simulación, sin reglas propias (ADR-0016 D8).
- Fotograma: con el cursor quieto, `Frame` compara una estructura y vuelve; `Ghost` devuelve el mismo objeto; el nodo compara referencias. Sin reservas (test). Al moverse el cursor se reserva lo que reservan el corte y el anuncio, y una lista de marcas con la del fantasma. El coste por movimiento es el de la 046a (lo arregla la 076).
- Menores aceptados: (m1) `MagnetAnnouncement.Of` tiene 5 parámetros (el 5.º, opcional, es el plano del fantasma), sobre los 4 orientativos; agruparlos sería un tipo para un solo uso. (m2) `MagnetAnnouncement.cs` pasa de unas 255 a unas 400 líneas en 5 clases, ninguna de más de 300. (m3) `SpanCrosses.AxisOf(Stroke)` repite el muestreo de `RoadPlanTopology.SampleAxis`, que es `internal` de Simulation; hacerlo público sería un 6.º archivo.
- Sugerencias pendientes: ninguna más.
- Revisión independiente previa (r590, CON DEFECTOS): M1, m1 y m3 están corregidos en la rama (ver Evidencias). m2 se descarta y va a TD-519. Falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Pendiente: sesión sin ventana.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
