# Previa de r507-fichas-criterios (fichas 052a, 052b, 061, 063 y 065)

> Revisor: r508-previa-fichas (Opus, solo lectura, sin compilar) · 2026-12-20 · `git diff main...sesion/r507-fichas-criterios` (`926255c1`) contra `main` (`aa0c4b7d`) y las fichas y el código de `sesion/r505-caminos-066-067` (`65105fc3`).
> Filtro sin modelo: `validar-docs.ps1` sobre el árbol de r507: 0 errores, 0 avisos. No hay código que pasar por `comprobar-premisas.ps1`.

## Premisas comprobadas (bien)
- **061, TD-478**: `BranchesAt` pasa la primera cuerda sin flecha (`RoadPlanJunctions.cs:243-258`, `JunctionPieces.cs:7`), y `HeadingOf` con flecha 0 devuelve `branch.End` (`JunctionBuilder.cs:733-740`). Límite y malla coinciden: TD-478 no se da.
- **061, CA-2**: `NodeSpacing` compara con `_newStops` (`RoadPlanEvaluator.cs:162`, `:299`), y `BuiltStops` (`RoadPlanJunctions.cs:145-151`) descarta P. Las líneas citadas son correctas.
- **063**: `PlanDrawing.cs:50` usa `PreviewWorker.Shared`, así que son 5 archivos. Las líneas `:40`, `:64`, `:73`, `:89`, `:94`, `:148`, `:174`, `:179`, `:195`, `:198` y `:234-237` son exactas, y las causas de CA-3 son ciertas.
- **065**: `RoadPlanLimits.ReasonsOf` (`:36`) no recibe piezas, y `RoadPlanEvaluator.cs` no nombra `RoadPlanPieces`.
  - Cifras comprobadas a mano: ángulos de 78,7° y 56,7°; el final a 693 mm del primer tramo; extremos a 1803 mm y a 1500 mm.
  - Los extremos del triángulo no se cruzan, así que la 066 no pone nodo. El lazo abierto a 6000 mm no da `Touch`.
- **052a/052b**: el hash `b8dd4e089ab7259d` es el vigente (la 066 lo vuelve a medir).
  - Son ciertos `IsFinal` (`RoadSectionTransitions.cs:12`), los 11 estados, `OfNetwork` (`:126`), `CanonicalHash` (`:59`), `Create` (`:30`) y `RebuildDerived` (`:75`).
  - CA-H052a-7 es coherente con lo que pide la 052b.
- **Orden**: no hay ciclos (052a → 052b; 062 → 063; 066 → 067 → 065 → 061). La 065 va antes que la 061, por el archivo compartido.

## Hallazgos
- **S1 · serio · 065 CA-H065-2 y Archivos (ficha 065, «Archivos»; también la 063, «Dependencias»).** La triangulación no pasa por `PlanMarkModel.CutOf`.
  - `PlanMeshCache` se usa solo en `PlanDrawing`, en su propia lane (`PlanDrawing.cs:49-50`, `:128-133`).
  - `PreviewLane.Run` se traga cualquier excepción y devuelve `null` (`ThreadPreviewExecutor.cs:202-214`). Por eso `TryCollect` da falso y `DrawMesh` no se llama.
  - `CutOf` (`PlanMarkModel.cs:257-276`) solo envuelve `RoadPlanPieces.Of`.
  - Escenario: un anillo en ocho hace lanzar a `PlanMeshCache.Of`. El test unitario pasa, pero en el juego queda la malla anterior y no hay aviso: el mismo silencio que la historia quiere quitar.
  - Arreglo: llevar el fallo de la malla a un estado que lea `RoadToolNode`, por ejemplo un `PlanMesh` con `Failure` o un aviso desde `PlanDrawing`. Hay que recontar los archivos: entra `PlanDrawing.cs`, y quizá `RoadToolNode.cs`.
  - Además la 065 pasa a ir **en serie con la 063**, que también toca `PlanDrawing.cs` y está en el tope de 5. La línea de la 063 que dice «en serie con la 065 solo si toca `PlanMarkModel.cs`» es falsa.
- **M1 · medio · 061 CA-H061-1.** En el escenario no hay plataforma en E, así que no hay rampa ni antes ni después del arreglo.
  - E es un extremo nuevo: `ResolveEnd` devuelve `NewNode` (`RoadPlanTopology.cs:181`).
  - La 066 no pone nodo donde el trazo se toca en un vértice suyo (r505: `IsWithinBoth`, y el «Desvío» de la ficha 066). La frase «con la 066 integrada, E es un nodo del propio trazo» contradice a la 066.
  - `RoadPlanRamps` solo da rampa hacia una `JunctionCut`. La referencia desplazada 3 m tampoco tiene unión, de modo que la aserción pasa hoy y no prueba nada.
  - Arreglo: poner una unión en un punto ya recorrido. Por ejemplo, un camino existente (100;80)→(100;120) que C→A cruza en E (una X), con el trazo acabando exactamente sobre él (`:172-178`). La aserción debe comprobar el plano de la plataforma, no compararlo con un extremo libre.
- **M2 · medio · 052a CA-H052-3 (b).** Salen 9 piezas, no 10.
  - A (30–36) une dos nodos de la misma U2 (6 m < 8 m, `junctions.jsonc:29`). Por eso queda bajo la plataforma y no tiene tira (`IsUnderOnePlatform`, `RoadPlanPieces.cs:252`, `:263-264`).
  - Con la regla de la 052 (`historia-052…:22`) salen 7 tiras (A 0–30, A 36–70, B, D, C norte, C sur, A 70–100) y 2 plataformas.
  - Escenario: la sesión obtiene 9 y se para, como manda la ficha.
- **m1 · menor · 065 CA-H065-1.** El ayudante `AssertEachContourSimple` duplica uno que ya trae la 067.
  - La 067 añade `AssertNoEdgesMeet(pieces, mayOverlap)` (r505, `RoadPieceChecks.cs`): mira cada contorno consigo mismo y las parejas que no se eximen.
  - El motivo que da la ficha («mira todas las piezas») solo vale para el `:85-96` de `main`. Hay que usar la sobrecarga, eximiendo las partes de una misma tira.
- **m2 · menor · 065 CA-H065-3.** Falta una guarda contra falsos positivos de la detección «misma pieza consigo misma».
  - En un desvío suave de 30°, los puntos de tangencia del arco de 3 m quedan a 2R·cos 75° ≈ 1,55 m, que es menos que 4 m. Una prueba `Touch` entre cuerdas no contiguas los marcaría.
  - Añadir de no regresión: los desvíos de 30, 45, 90 y 135° de CA-H038-3 no dan `self_overlap` ni parten la tira, y los casos con anillo de la 067 siguen en verde.
- **m3 · menor · 063 CA-H063-5 y Evidencias.** CA-5 ya pasa hoy: `Dispose` espera al hilo (`:94`), así que después `IsAlive` (`:64`) es falso. Las Evidencias piden fallo inicial de CA-2 a CA-5: hay que marcarlo como no regresión.
  - En CA-1, `NewExecutor` es de `RoadToolWorld` (`RoadPlanController.cs:16-20`). Se fija con `game.RoadWorld with { … }` (`HostedGame.cs:39`), sin archivo extra. Conviene decirlo en la ficha.
- **m4 · menor · 061 CA-H061-5 frente a la 066.** No está claro quién cierra TD-468.
  - La 066 (r505, «Revisión de código») deja la parte de solapes de un trazo consigo mismo para la 065.
  - La 061 y el informe r507 la cierran entera si pasa CA-5.
  - Arreglo: TD-468 se cierra con la 065 integrada y CA-H061-5 en verde, no solo con esta.

## Sin hallazgo
- Las fichas no se contradicen entre sí fuera de lo anterior: la 065 CA-4 y la 067 CA-3 se remiten bien, y la 052a no choca por archivo con la cadena 066-067.

## Repaso de los arreglos (r509, 2026-12-20, solo `99573700`, sin compilar)
- **S1 cerrado.** `PlanMesh` es un record de `PlanPieceMesh.cs:39`, y solo se construye en `:42` y `:225`. Así que `Failure` no añade archivos. `OfCancellable` (`:95`) es el que llama `PlanDrawing.cs:132`, `DrawMesh` está en `:135-149`, y el texto y la regla «avisar al cambiar» copian `RoadToolNode.cs:95-102`. La 063 y la 065 van en serie en las dos fichas.
- **M1 cerrado.** C→A cruza X (100;80)→(100;120) en E (100;100), y B→E solo toca X en E. Test (a): `ClosestOn` da `To` = 20 m (`RoadPlanRamps.cs:55`); a unos 88 m, `along > to` y se devuelve el perfil (`:63`). Falla por la razón dicha. `ResolveEnd` (`RoadPlanTopology.cs:172-178`, `:181`) e `IsTheEnd` (`:147`) son exactos, y el (b) tiene su guarda.
- **M2 cerrado, recontado.** El paso 4 añade D y parte A(30–70) en 36. Se rehacen las uniones de sus extremos: la U2 30/36 entera (el extremo libre de D no da pieza) y, por la A 36–70 nueva, la X de 70. Tiras: A 0–30, A 36–70, B, D, C norte, C sur y A 70–100, que son 7. A 30–36 queda bajo la plataforma. Plataformas: 2. **Total: 9.** F no se toca.
- **m1 cerrado.** `AssertNoEdgesMeet(RoadPieces, Func<RoadPiece, RoadPiece, bool>)` es público en r505 (`RoadPieceChecks.cs:44`).
- **m2, m3 y m4 cerrados**, como se pedía. m3: `_thread.Join()` en `:94`, y `RoadPlanController.cs:16-20` y `HostedGame.cs:39` son correctos.

### Nuevo
- **M3 · medio · 065, «Archivos» (recuento).** La razón nueva también necesita `PlanMarkModel.cs`, así que son 6 archivos, no 5.
  - Cada razón se convierte en texto con `ReasonKeys` (`PlanMarkModel.cs:41-59`). Una razón que falte en ese diccionario se muestra con `tools.reason.unknown` (`:32`).
  - Escenario: la sesión añade `self_overlap` a `RoadPlanReasons.cs` y a los `.po`. La marca del plano muestra «razón desconocida» y la clave `tools.reason.self_overlap` no se usa nunca. Para que se vea, hay que tocar `PlanMarkModel.cs`, que la ficha deja fuera expresamente («no ve la triangulación»).
  - Con eso son 6 archivos de producción, por encima del tope de 5 que fija la propia ficha.
  - Arreglo: aplicar ya el partido que prevé la ficha. La 065a (simulación y su razón) lleva `RoadPlanPieces.cs`, `RoadPlanEvaluator.cs`, `RoadPlanReasons.cs` y `PlanMarkModel.cs` (`ReasonKeys`), más los `.po`. La 065b (presentación) lleva `PlanPieceMesh.cs` y `PlanDrawing.cs`.
  - Hay que recolocar el orden con la 063. Las dos tocan `PlanMarkModel.cs` y `PlanDrawing.cs`, así que siguen en serie.

## Repaso de M3 (r510, 2026-12-20, solo `813485c4`, sin compilar)
- **M3 cerrado.** `ReasonKeys` está en `PlanMarkModel.cs:41-59` y se usa en `:227` con `UnknownReasonKey` (`:32`). `RoadToolInputReasonTextsTests.cs:52-54` recoge las constantes de `RoadPlanReasons` por reflexión. **065a**: 4 archivos de producción (`RoadPlanPieces`, `RoadPlanEvaluator`, `RoadPlanReasons`, `PlanMarkModel`). `PlanMarkSamples.cs` usa dos razones fijas y no necesita la nueva. **065b**: 2 archivos (`PlanPieceMesh`, `PlanDrawing`).
- **Sin ciclos.** El orden es 066 → 067 → 065a → {065b, 061} y 065b → 063. La 067 ya no depende de la 065 en la tabla. Las fichas 061, 063, 065a y 065b y la tabla de la épica dicen lo mismo, y `comprobar-epicas.ps1` da «sin desfases». La 063 toca `PlanMarkModel.cs` y `PlanDrawing.cs` (está en su «Archivos»), así que va bien en serie después de las dos. La 061 y la 065b no comparten archivos.
- **Criterios.** Los seis de la 065 quedan una sola vez: 1, 3, 4 y 5 en la 065a; 2 y 6 en la 065b. CA-H065a-3 es nuevo y tiene su aserción que falla. Ninguno se pierde ni se repite.
- **Fuera de la rama (no es hallazgo):** la 066 (`:4`, `:21`, `:29`, `:33`) y la 067 (`:4`, `:15`, `:21`, `:39`, `:43`) siguen citando «la 065» y «CA-H065-4». Están reclamadas por r505, y el informe de r507 ya lo deja para la principal. La mención de la 064 (`:73`) es histórica.

Veredicto: APROBADA
Hallazgos abiertos: 0
