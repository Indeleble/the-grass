# Historia 070: Una rama en arco sale de su nodo por la tangente

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r531-070
> **Capa**: Simulación (uniones del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: deuda TD-478 y hallazgo de la sesión r527 (historia 061, previa `previa-r527-061.md`). Una rama en arco sale del nodo por su **primera cuerda**, no por la tangente. Consecuencia comprobada con el evaluador: una T con rama en arco de 2 m de flecha sobre 10 m de cuerda (y también sobre 40 m) deja el plano entero `NotBuildable: overlap`, porque la primera cuerda mide unos 0,69 m (2,5 m sobre 40 m) y el núcleo de la unión no cabe. Con la rama recta la misma T se construye. La premisa original de TD-478 (el ángulo cerca del límite se decide distinto que en la malla) era falsa; el defecto real es éste.
**Qué hace**: la rama en arco sale de su nodo por la tangente del arco (o con un criterio equivalente que no dependa de lo corta que sea la primera cuerda), de modo que una T con rama en arco que se puede construir recta también se puede construir en arco.
**Premisa a verificar (lección de la 060)**: antes de escribir nada, un test con el caso mínimo (T con rama en arco, 2 m de flecha sobre 10 m) debe reproducir `overlap` en `main`. Si ya no falla, la ficha se descarta con el motivo escrito.

## Criterios de aceptación
- [x] CA-H070-1 (`RoadPlanJunctionsTests.ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_IsBuildable(10000, 2000)` y `(40000, 2500)`; `ArcBranchAtATee_HasAStripThatStartsWhereThePlatformEnds`): la T con rama en arco (2 m sobre 10 m y 2,5 m sobre 40 m) sale construible, con `Pieces` y sin `overlap` (fallo inicial: `overlap`), y la tira de la rama empieza donde acaba la plataforma.
- [x] CA-H070-2 (`StraightBranchAtATee_IsCheckedAndDrawnTowardsItsEnd`; no regresión): la misma T con la rama recta no cambia.
- [x] CA-H070-3 (`ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_IsBuildable` sustituye al `…_Overlaps` de la 061; `ArcBranchAtATee_IsCheckedAndDrawnAlongItsArc` sustituye a `…AlongItsFirstChord`, la T de 100 mm sobre 40 m sigue construible): el test de la 061 que fija el `overlap` de 2 m sobre 10 m (`ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_Overlaps`) se actualiza al comportamiento nuevo, y el de la T en arco construible sigue en verde.
- [x] CA-H070-4 (`ArcBranchAtATee_IsCheckedAndDrawnAlongItsArc`): el ángulo de la rama con las otras se decide igual en el evaluador y en la malla de la unión (la parte válida de TD-478). Los dos leen la misma rama de `PlanJunctionSet.BranchesAt` (`CompoundJunction.Merge` comprueba el ángulo y dibuja la plataforma con ella), y es la del arco hecho a mano (±3 mm de redondeo).
- [x] CA-H070-5 (SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`): hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00). El evaluador decide qué órdenes `BuildRoad` se aceptan; la partida base no emite esas órdenes.

## Archivos
Producción: 4 de 5 (r531, contados contra `main`).
- src/Simulation/Roads/AxisBranch.cs (nuevo: la rama que da un eje a su unión, la línea o el arco más largo desde el nodo que siguen sus vértices, sin pasar de donde se encuentran dos líneas o arcos del trazo)
- src/Simulation/Roads/RoadPlanJunctions.cs (`BranchesAt` usa `AxisBranch`; `InnerPointsOf`; `PlanEdge.Stroke`)
- src/Simulation/Roads/RoadPlanTopology.cs (`EdgeOf` pasa el trazo del tramo)
- src/Simulation/Roads/RoadPlanPieces.cs (`StripRing` salta los vértices bajo el corte: `VerticesBetweenCuts`; `Turns` pasa a `internal`)
Tests: `tests/Simulation.Tests/Roads/RoadPlanJunctionsTests.cs`.

## Fuera de alcance
El imán y la unión de extremos (069); fusionar el solape como unión (otra épica).

## Dependencias
- Depende de: 061 integrada. En serie con la 069 si comparten `RoadPlanTopology.cs`.

## Evidencias
**Premisa comprobada (2026-12-21, r531)**: en `main`, `ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_Overlaps` (061) pasa: la T con rama en arco de 2 m sobre 10 m da `overlap`; y con 2,5 m sobre 40 m también (fallo inicial de abajo). La historia sigue.

**Fallo inicial** (commit `test(herramientas-de-trazado-070)`):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanJunctionsTests" -m:1`
- CA-H070-1 `ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_IsBuildable(10000, 2000)` y `(40000, 2500)`: `Assert.Null() Failure … Actual: JunctionCause { Reason = overlap, First = 0, Second = 0 }`.
- CA-H070-1 `ArcBranchAtATee_HasAStripThatStartsWhereThePlatformEnds`: `Assert.Single() Failure: The collection did not contain any matching items` (sin plataforma: la T no se dibuja).
- CA-H070-3/4 `ArcBranchAtATee_IsCheckedAndDrawnAlongItsArc` (sustituye a `…AlongItsFirstChord` de la 061): `Assert.Equal() Failure … Expected: 34 Actual: 28` (la plataforma es la de la primera cuerda, no la del arco).
- Pasa desde el primer momento: `StraightBranchAtATee_IsCheckedAndDrawnTowardsItsEnd` (CA-H070-2, no regresión).
- Resumen: `Con error: 4, Superado: 24, Total: 28`.

**Verde final** (commit `feat(herramientas-de-trazado-070)` `70978ed4`):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Roads|FullyQualifiedName~TheGrass.Simulation.Tests.Geometry" -m:1`: `Con error: 0, Superado: 1532`.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation `Superado: 2039`, Simulation `Superado: 8929`, 0 con error.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Roads" -m:1`: `Superado: 3`, 0 con error. `data/` no cambia.
- Build sin warnings; `dotnet format --verify-no-changes` sobre lo tocado: limpio. `tools/comprobar-premisas.ps1 -Rama`: sin hallazgos.
- SimCli Release `--seed 1 --days 1`: `hash day=1 time=12:00 … total=b8dd4e089ab7259d` (sin cambios).
- En el camino, la primera versión (el arco de tres puntos sin límite) rompió `RoadPlanLimitsTests.KinkCloserToAJunctionThanTheirCuts_IsRejected` (4 casos: la rama cruzaba la unión de la línea con su arco) y `RoadPlanPiecesTests.NetworkOfASplitArc_GivesThePiecesOfThePlan` (un camino construido partido de un arco guarda sus cuerdas como puntos, TD-495). De ahí la regla de `InnerPointsOf`; los dos en verde sin tocarlos.

**Decisiones propias** (`/story-done` preguntará si se quedan):
1. [PREGUNTA: aplicada la recomendada] La rama es la línea o el arco más largo desde el nodo que siguen los vértices del eje (tolerancia técnica de 3 mm, `AxisBranch.RoundingMm`), leída del eje y no del trazo, para que un camino del plano y uno de la red se lean igual. `AxisBranch.cs`.
2. [PREGUNTA: aplicada la recomendada] La rama no pasa de un punto del trazo donde un arco se encuentra con una línea u otro arco, ni de uno donde dos líneas giran (`PiecePartition.Turns`, el mismo criterio que pone las curvas de la tira). Sí pasa por un punto entre dos líneas que no giran: las cuerdas de un arco construido y partido (TD-495). `RoadPlanJunctions.InnerPointsOf`.
3. La tira de una rama ya no repite los vértices del eje que quedan antes del corte de la plataforma (antes el corte caía siempre en la primera cuerda). `RoadPlanPieces.VerticesBetweenCuts`.
4. Lo visible cambia: las uniones con una rama en arco, en el plano y en la red construida, se dibujan con el arco y no con su primera cuerda. **Captura pendiente**: esta sesión no la ha hecho; la debe revisar el usuario (una T con rama en arco, en el plano y construida).

**Encaje con la decisión de curvas automáticas** (`project_curvas_automaticas_decision`, sin implementar aquí): con nodos al inicio y al final de cada curva, cada arco va de nodo a nodo dentro de un solo trazo, y la rama sale con el arco entero. No la contradice. Las esquinas con borde interior recto no se tocan.

## Revisión de código
Autorrevisión de la sesión r531 (2026-12-21), tras el filtro sin modelo (premisas sin hallazgos y batería rápida en verde). Hace falta la revisión independiente previa a integrar.
- Arquitectura y determinismo: todo en `src/Simulation`, sin Godot; aritmética en `double` con `DetMath.Sqrt` y redondeo con `GeoRound`, como `ArcSampling`; los `HashSet` solo se consultan, nunca se recorren.
- Datos: `RoundingMm` (3 mm) es un valor técnico de redondeo, con comentario; ningún valor de diseño nuevo.
- Coste: `AxisBranch.Of` es cuadrático en las cuerdas de un tramo de línea o arco (se para en el primer punto del trazo); un arco tiene como mucho unas decenas de cuerdas. Sin medición: no es un bucle de tick.
- `RoadPlanJunctions.cs` y `RoadPlanPieces.cs` pasaban ya de 300 líneas; la lógica nueva va en `AxisBranch.cs` para no engordarlos.
- Riesgo que mirar en la revisión independiente: el ajuste por tres vértices (el primero, el del medio y el último) de un arco que empieza a mitad de su trazo (un cruce), y los cortes que caen a menos de un milímetro de un vértice del eje (`VerticesBetweenCuts` compara longitudes del eje con la del eje de la rama, que se vuelve a muestrear).
- Sugerencias pendientes: ninguna.

**Arreglos de la previa r532** (2026-12-21, r531):
- M1: test `LineCrossingAnArcBetweenItsVertices_GivesBranchesAlongTheWholeArc` (`a35ed6c7`, recta en x = 100,38 m que cruza el arco de 2 m sobre 10 m entre dos vértices). **Fallo inicial**: `Assert.Equal() Failure … Expected: Mm2 { X = 95000, Z = 100000 } Actual: Mm2 { X = 99311, Z = 98033 }` (y lo mismo hacia 105000: ramas de ~1,1 m). Arreglo `398cee2d`: con más de tres vértices, el arco se ajusta desde el vértice siguiente al nodo y el nodo se admite a `ArcSampling.ToleranceMm` (10 mm, ahora `internal`, leída de allí); la flecha devuelta sigue siendo la de nodo-medio-final. Archivos de producción: 5 de 5 (`ArcSampling.cs`, reclamado). **Verde**: `Roads|Geometry` 1582, 0 con error.
- m1: comentario de la clase corregido (`10e4e79a`).
- Batería rápida de la solución: Presentation 2039, Simulation 8930, 0 con error. SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d` (sin cambios).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
