# Historia 057: Un trazo que vuelve sobre sí mismo no pierde vértices al construirse

> **Épica**: herramientas-de-trazado · **Estado**: Hecha (2026-12-25) · **Capa**: Núcleo (caminos, sin Godot) · **Tipo**: Lógica · **Estimación**: S-M (Opus; cambia el estado de la partida y su hash)
> **Origen**: aviso de la sesión r434 al arreglar n2 de `production/informes/revisiones/previa-r434-caminos-038.md`. El test de propiedad de la 038 (400 trazos, `Random(434)`) halló que `RoadPlanJunctions.SubAxis` y `AddSplitRoad` situaban un punto por el vértice **más cercano del eje**, y en un trazo que vuelve sobre sí mismo la red perdía vértices (arreglado en la 038 solo para las piezas del plano). El mismo patrón sigue en `BuildRoadHandler.cs:150-164`, `EditRoadHandlers.cs:267-268` y `RoadPlanJunctions.NodesAlong`.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), `logistica/caminos` (aprobada) · **ADR**: ADR-0016 (aprobado)

## Criterios de aceptación
- [x] CA-H057-1: si un trazo vuelve sobre sí mismo (C→A→B→A→D, o C→A→B→E con E entre A y B) y se parte justo en esa vuelta, el manejador de construcción (`BuildRoadHandler`) conserva todos los vértices del trazo: el eje guardado de cada parte, concatenado, es el trazo original (test que falla hoy por aserción).
- [x] CA-H057-2: lo mismo para las ediciones que parten un tramo (`EditRoadHandlers`, `:267-268`) y para `RoadPlanJunctions.NodesAlong`.
- [x] CA-H057-3: se sitúa cada punto por su **índice** en el eje (o por la posición a lo largo del eje), nunca por el más cercano; un test de propiedad determinista (semilla fija, trazos de 3 a 6 puntos sobre una rejilla pequeña, incluyendo colineales e invertidos) exige que construir y volver a leer da el mismo eje.
- [ ] CA-H057-4: la partida de SimCli del día 1 no cambia (no hay trazos así en la partida base); si cambia, la principal lo mide y renueva la línea base. Un guardado anterior carga igual (test de compatibilidad). *(Compatibilidad: hecho. Hash del día 1: lo mide la principal.)*

## Archivos
Producción: 3 previstos (`src/Simulation/Roads/BuildRoadHandler.cs`, `EditRoadHandlers.cs`, `RoadPlanJunctions.cs`); recontar contra `main` tras integrar la 038. **Recontados contra `main` (`14cc60b2`): 3**, los mismos; **4** tras el arreglo M1 de la previa (`RoadPlanTopology.cs`, reclamado por la principal). Tests: `BuildRoadTests.cs`, `EditRoadTests.cs`, `RoadNetworkSavingTests.cs`.

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla y **Verde final**.

**Fallo inicial**
- CA-H057-1 (`e0aacd13`, `BuildRoadTests`, 4 de 4 con error): `Build_AcrossAStrokeThatTurnsBackOntoItself_KeepsEveryVertexInItsParts` con C→A→B→E→D y corte en (107; 100) falla en `Assert.Equal`: esperado `[C, A, (107;100), B, E, D]`, real `[C, A, E, (107;100), B, …]` (E va donde el trazo pasó primero y falta en la vuelta); con C→A→B→A→D lanza `ArgumentException` («Two consecutive points of a stroke cannot coincide»: la primera parte recibe A dos veces). `…KeepsThePartsThePlanRead` (la red construida frente a lo que leen `NodesAlong` y las partes de las uniones del plano) falla en `Assert.Equal` en el índice 0 con E fuera de sitio, y lanza lo mismo con C→A→B→A→D.
- CA-H057-2 (`980aec87`, `EditRoadTests`, 2 de 2 con error): `SplitSection_WhereAStrokeTurnsBackOntoItself_KeepsEveryVertexInItsParts` falla en `Assert.Equal`: esperado `[C, A, (107;100), B, E, …]`, real `[C, A, E, (107;100), B, …]`; con C→A→B→A→D, la misma `ArgumentException`.
- CA-H057-3, largo de un tramo en rasante fija (`04ffc206`): `SplitSection_OnAFixedGradeThatEndsWhereItFirstPassed_TheNodeTakesTheHeightOfTheWalkedLength` falla en `Assert.Equal`: esperado `2002500`, real `2012500` (el largo era el del punto más cercano al final, 10 m, no los 50 m recorridos). Mismo patrón, en `EditRoadHandlers.cs:296`; no estaba en la lista del aviso.
- CA-H057-3, propiedad (`2a3a1377`, `Random(457)`, 150 trazos de 3 a 6 puntos de una rejilla de 5 × 5 a 10 m, cada uno tal cual y al revés, cortados por un plano entre dos columnas): sobre el código anterior a los arreglos (archivos de `e0aacd13`, restaurados después) falla en `Assert.True` con el trazo (120;120)→(90;120)→(110;110)→(110;100)→(110;110), que acaba donde pasó: la red pierde el vértice. Con los arreglos de CA-1 y CA-2 seguía fallando en `Assert.True` (lectura del plano ≠ red construida) con un plano **confirmable**: (120;80)→(80;100)→(120;90)→(100;90)→(90;120)→(90;90) cortado en x = 105: las uniones partían el camino en (105; 90), una parada a la que solo llegan trozos que reutilizan el camino, y la construcción no pone nodo allí. Arreglado en `7a605da7`.
- Previa M1 (`9a5f76c1`, `RoadPlanTopologyTests.Plan_EndingOnAFixedGradeThatEndsWhereItFirstPassed_TakesTheHeightOfTheWalkedLength`): un plano que se une en (105;100) al tramo C→A→B→F en rasante fija (0 y 5000) falla en `Assert.Equal`: esperado `HeightTenthMm = 2500` (lo que da la partición), real `12500` (`HeightAt` medía el tramo hasta donde pasa primero su final, 10 m). Arreglado en `a5a7aa8a` con `AxisWalk.LengthOf`.
- Previa m1 (`a6e40f57`, `BuildRoadTests.Build_OfAPlanThatFollowsARoadFromItsMagnetAndLeavesIt_SplitsItOnlyWhereItLeaves`): pasa con `7a605da7`; con la línea 102 devuelta a `AddExistingRoads(planStops, …)` (restaurada después) falla en `Assert.Equal(built, read)` en el índice 0: las partes leídas cortan el camino en (80;100), donde empieza el imán, y la red construida solo en (110;100).
- CA-H057-4 (`6ceb7dba`, `RoadNetworkSavingTests`): **sin fallo inicial**: el formato del guardado no cambia; es test de compatibilidad (un guardado con las partes mal partidas por el código anterior carga byte a byte igual y nada las rehace).

**Implementación**: `a7dffc79` (refactor aparte: `SubAxis` pasa a `AxisWalk.Between`), `52cb7196` (CA-1), `dd176747` (CA-2), `222a63e6` (largo recorrido), `7a605da7` (paradas de las uniones), `a5a7aa8a` (previa M1: altura de una unión del plano), cada una después de su test.

**Verde tras la previa** (en `a6e40f57`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation **8857 correctas, 0 con error, 0 omitidas** (1 m 53 s); Presentation **1914 correctas, 0 con error, 0 omitidas** (7 s). Lentas de `Roads`: **3 correctas, 0 con error** (2 m 44 s). `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1 -Ruta src/Simulation/Roads` sin hallazgos.

**Verde final** (en `6ceb7dba`): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation **8855 correctas, 0 con error, 0 omitidas** (1 m 51 s); Presentation **1914 correctas, 0 con error, 0 omitidas** (7 s). Lentas `Category=Slow&FullyQualifiedName~Roads`: **3 correctas, 0 con error** (2 m 39 s). La propiedad tarda 2 s (sin etiqueta Slow) y compara lectura y red en al menos 30 casos confirmables (lo exige el test). `dotnet format TheGrass.sln --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos en los tres archivos. Hash del día 1: no medido aquí (lo mide la principal con SimCli); la partida base no construye caminos, así que no debería cambiar.

## Revisión de código
Autorrevisión tras el filtro sin modelo (premisas sin hallazgos y batería rápida arriba). La independiente previa a integrar la reparte la principal.
- **Regla única, `AxisWalk`** (en `RoadPlanJunctions.cs`, sin archivo nuevo): `Between` reparte los vértices por su índice, con largos sumados y redondeados igual que `AxisQueries` (así un vértice por donde el eje pasa una sola vez cae donde lo pondría `ClosestOn`); `LengthOf` es el largo recorrido; `AlongOf` sitúa un punto dado solo por su posición. La usan `BuildRoadHandler.Split`, `SplitSectionHandler.Apply` y `PlanJunctionSet.AddSplitRoad`; plano y red ya no pueden repartir distinto.
- **[PREGUNTA: aplicada la recomendada] Un corte justo donde el eje pasa dos veces** (un punto que solo se conoce por su posición) va a la **primera** pasada: no hay otro dato en la parada (`RoadStop` no lleva índice) y es la misma elección en el plano y en la red. La otra pasada sigue sin nodo por ese punto, como antes.
- **Paradas que no parten nada** (`BuiltStops`): las uniones solo parten un camino en las paradas que son extremo de un trozo del plano (`PlanEdge`); la construcción hace nodos solo ahí. Cambia lo que el evaluador ve en planos que reutilizan un camino junto a la parada; los tests de `Roads` (724) siguen en verde.
- **Extremos de la sección**: `0` y `long.MaxValue`, como ya hacía `AddSplitRoad`: el final de un eje que acaba donde ya pasó no se confunde con esa pasada.
- **Determinismo**: el único conjunto (`ends`) solo se consulta; el orden sale de las listas.
- **Fuera de mis archivos, mismo patrón** (para la principal): `RoadPlanTopology.cs:203-204` (`HeightAt`: el largo del tramo es `ClosestOn` de su final, el defecto de `222a63e6`; **arreglado en `a5a7aa8a`, M1 de la previa**), `RoadPlanRamps.cs:54-55`, `RoadPlanSurface.cs:56` y `TerrainFollowingProfile.cs:457` sitúan por el más cercano. Propuesta: una historia de arreglo con el test de rasante fija del plano.
- **Deuda** (`comprobar-deuda.ps1`): EXACTA TD-477 (S): parece pagada desde 010b-1 (`SectionsSplittingRoadsAt` y el test `RoadPlanReadyTests.SplitThatLeavesANeighbourJunctionOverlapping_ReachesASectionOfThePlan`); la principal puede cerrarla. EXACTA TD-478 (S, Espera): su disparador («la malla de la unión») parece cumplido con la 038/040; no la pago aquí (pide decidir qué cuerda usa la malla). EXACTA TD-495 y TD-502 (M): fuera de alcance. CARPETA TD-496: su historia (caminos 011) está Hecha y `RoadNetwork.Split` sigue sin pasar el encargo: disparador cumplido.

## Dependencias
Depende de: 038 (integrada). Va antes de la 052 (publicar las piezas de la red) porque ésta lee la red construida.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (la principal mide el hash del día 1)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre; el usuario dice Cierra (2026-12-25)
