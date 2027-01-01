# Historia 079: El plano manda un tramo por cada par de nodos (dos nodos por curva generada)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Rama**: `sesion/r888-079`
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación y Núcleo (CA-7b, `SectionEnds.cs`; previa r619, m3)
> **Tipo**: Lógica (con captura: cambia lo que se ve en los nodos)
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: C1 del informe de impacto del 2026-12-21 y punto 5 de su revisión técnica («C1 va en el comando»). Hoy `RoadPlanAssembler.RoundedSides` (`src/Presentation/Tools/RoadPlanAssembler.cs:85-102`) manda un tramo por cada lado entre puntos anclados, con todos sus arcos dentro, y `AsPlaced` (`:58-66`) un tramo por trazo del modo curva. Con esta historia el ensamblador pasa cada uno por `StrokeNodes.Split` (077) y manda **un `RoadPlanSection` por tramo entre nodos**. Como el comando lleva esos tramos, el manejador no deduce nada: repetir una orden no depende del algoritmo.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:249`, y «Quiebro enganchado», `:241`); `pruebas.md` CU-05 y CU-11 (filas del 2026-12-21).
**Requisitos**: TR-cam-008, TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva»: van como puntos del trazo que lleva el comando) y D8 (lo que se ve es lo que se construye).
**Ensamblado**: Presentation, y Simulation por CA-7b (`SectionEnds.cs`) · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H079-1 (CU-05): un trazo recto con un quiebro de 90° se ensambla en 3 tramos (recta, arco, recta) y uno de 30° en 2 (unidos en el punto medio del arco); `AdjustedParts` marca solo los arcos; `SectionStarts` y `PlanModes` tienen una entrada por tramo, en el orden del trazo. Test antes que la implementación (aserción que falla hoy: 1 tramo). — `AKinkOf90Degrees…`, `AKinkOf30Degrees…`, `SeveralStrokes_KeepTheirOrder…` (`PlanCurveNodesTests`)
- [x] CA-H079-2 (quiebro enganchado, CA-H043-5b): un clic intermedio anclado sigue partiendo el redondeo; cada lado se parte además en sus nodos de curva; el ancla vuelve solo al punto de su posición y los nodos generados no llevan ancla. — `AnEngagedKink_KeepsItsAnchor…`
- [x] CA-H079-3 (modo curva y libre, P9): un trazo con arcos (`AsPlaced`) se manda partido por la misma función, en modo `Curve`. El biarco de tres puntos (dos arcos que se tocan; sus extremos son nodos de clic) se fija con dos casos, según las reglas 3a-3c de la 077: (a) el punto donde se tocan dista `s` o más de los dos extremos del trazo: es nodo y salen 2 tramos, un arco cada uno; (b) dista menos de `s` de alguno de los dos extremos: no es nodo y sale 1 tramo con los dos arcos (el nodo de clic manda, 3c). Los tests de la 050 (`AStrokeWithAnArc_IsSentAsPlacedInCurveMode_WithItsAnchors`, `ARoadEndingOnAPointOfAnArc_MakesACleanJunction`) se revisan uno a uno: cambian el número de tramos, no la forma. — `TwoArcsInCurveMode_AreSplitWhereTheyMeet…`
- [x] CA-H079-4 (misma forma; reescrito el 2026-12-27 con la aprobación de la principal, previa r897 M1 y M2): para los trazos de `PlanArcsAndAnchorsTests` y 200 planos generados con semilla fija:
  - **Eje**: los arcos de los tramos concatenados son los del ensamblado anterior (≤ `tolerancia_geometrica_m` + 1 mm). — `StrokesWithArcs_KeepTheirAxis` y el test siguiente
  - **Clase y motivos**, por cada trazo (un tramo del ensamblado anterior): el que era Construible lo sigue siendo en todos sus tramos, salvo que un nodo nuevo quede a menos de `s` de otro (CA-H079-7 y 7c, `node_spacing`) o aflore un solape real que ocultaba compartir el cruce (CA-H079b-4 y 4b). El que ya estaba rechazado puede cambiar de motivos, porque su plano tiene más nodos, pero **solo como fija la tabla del test** (motivos de antes → de ahora, con su número de trazos). — `RandomPlans_KeepTheirAxis_AndChangeTheirReasonsOnlyAsInTheTable`
  - **Ningún solape real se pierde**: donde dos superficies del plano se tocan lejos de un nodo común, medido sin el evaluador, alguno de los dos trazos sigue rechazado por ello. Todo `overlap` o `self_overlap` que desaparece queda explicado en «CA-H079-4, medido». — `RandomPlans_WithSurfacesThatTouchAwayFromANode_AreStillRejectedForIt`
- [x] CA-H079-5 (lo que se ve es lo que se confirma): la consulta, el fantasma y la orden llevan exactamente los mismos tramos (`WhatIsSeenWhileDrawing_IsWhatIsConfirmed` y `TheGhostPieces_AreThoseOfThePlanWithTheClick_OverTheBuiltNetwork` en verde); al confirmar, la red tiene los nodos de CA-H078-1. — los dos citados, `WhatIsSeenWhileDrawing_HasTheSections…` y `AKink_IsBuiltWithTheNodesOfItsCurve`
- [x] CA-H079-6 (fantasma): `PlanGhostCutter.SectionsKept` cuenta ahora tramos entre nodos: en el plano de CA-83 con el cursor en movimiento, los tramos que no son los 2-3 últimos conservan su clase (test con el número exacto de tramos conservados). `Reopen` por el inicio (CA-H050-6) da los mismos nodos que el trazo sin invertir. — `TheGhostOfThePlanOfCA83_KeepsTheClass…` (37 de 39) y `AStrokeReopenedByItsStart_HasTheSameNodes`
- [x] CA-H079-7 (P3, decisión del usuario, 2026-12-22: nodo generado junto a un nodo de la red): si un nodo de curva queda a menos de `s` (`separacion_nodos_min_m`, `d² < s²`) de un nodo ya construido que no es el suyo, el plano es **No construible con `node_spacing`** y el anuncio dice ese motivo. No se une en silencio a ese nodo, no se quita ni se mueve el nodo generado. Tests: nodo de inicio de curva, punto medio y nodo de frontera (el único nodo entre dos curvas seguidas separadas por un recto de menos de `s`, regla 3b de la 077: está en un extremo de ese recto, así que es a la vez el fin de una curva y el inicio de la otra; no es el nodo de inicio de una curva suelta) a `s − 1` mm de un nodo construido (rechazado) y a `s` mm (Construible); la red no cambia al confirmar el rechazado. Lo que el propio trazo hace al pasar junto a un nodo (regla 11, uniones especiales: se une y se desvía) no cambia: esto solo habla del nodo generado. — `NodeOfACurveBesideABuiltNode_IsNodeSpacingUnderTheSpacing`
- [x] CA-H079-7b (un nodo generado no es un extremo de trazo; r617): `SectionEnds.Propose` (`src/Simulation/Roads/SectionEnds.cs`; desde la 074 cada extremo propone por su cuenta y `PlanEndGroups` pone de acuerdo a los que se unen) trata hoy igual todo extremo de tramo sin ancla, y un nodo generado no lleva ancla (CA-2): si su superficie toca un camino construido, «Unión de extremos» (`Touched`) lo **mueve** al pie de ese camino o al nodo más cercano a menos de `s` (`OnSectionOrNode`), justo lo que P3 prohíbe, y el tramo acabaría en un punto que no es el suyo. **Nodo del plano** (definición; qa-tester, r624): un extremo sin ancla en un punto P es nodo del plano si otro tramo del plano tiene un extremo exactamente en P y lo continúa con un giro suave: `StraightStroke.IsGentleTurn` sobre las tangentes de sus primitivas en P, con los mismos límites que usa la 078 para el nodo de curva (`RoadPlanJunctions.AddCurveCuts`: el tipo de radio mínimo mayor). Son nodo del plano todos los nodos de `StrokeNodes.Split` (inicio y fin de curva, punto medio, frontera, clic sin giro: todos tangentes) y no lo es el extremo de un trazo que llega en esquina a otro: ese sigue con «Unión de extremos» como hoy, que es lo que la especificación dice de los extremos. Lo que no puede distinguir: un trazo que empieza exactamente donde acaba otro y lo continúa sin girar es, para la simulación, el mismo dibujo que un trazo con un clic sin giro, y se trata igual (no se une a la red). `[PREGUNTA: aplicada la recomendada, r624]` Un nodo del plano no pasa por «Unión de extremos» con la red (`Touched`): propone solo el `JoinedEnd` del tramo que lo continúa, con el que comparte nodo, sin `Network` (salvo exactamente sobre el eje, abajo) ni `Interior`. — `RoadPlanCurveNodeEndTests` (a-e y CA-H043-5c)
  - **Exactamente sobre el eje** de un camino construido R (el bucle de `Propose` sobre `_section.Near`; valor esperado deducido de la regla 11 y del código, r624): el nodo del plano no se mueve, porque el pie sobre el eje es el propio P. Si P dista `s` o más de los dos nodos de R, es la unión del trazo con R en P (`OnSection` de R en la posición de P, la que hoy da `OnSectionOrNode`): X si el trazo sigue al otro lado de R, T si no, y la evalúan las reglas de unión de siempre (ángulo, anillo); los dos tramos que comparten P lo resuelven igual y no hay `overlap` con R (`Shares`). Si P dista menos de `s` de un nodo de R, `OnSectionOrNode` lo llevaría a ese nodo, que es moverlo: queda `NewNode` en P y CA-7 da `node_spacing`.
  - **Con los grupos de extremos** (`PlanEndGroups`, 074; comprobado leyendo el código, r863, 2026-12-26): el nodo del plano **sí entra** en un grupo, por su `JoinedEnd`, con el tramo que lo continúa y con los extremos libres que lo alcanzan. Sin `Network` ni `Interior` de nadie, el grupo toma un punto dibujado (`Candidates`): P si solo están los dos tramos de P. Con un extremo libre E a la distancia de unión (semisuma de anchos) o menos, el orden no prefiere P, porque los tres llevan `JoinedEnd`, y P puede acabar en E; y si E toca R, el grupo toma el sitio de E en la red y arrastra a P. `[PREGUNTA: aplicada la recomendada]` Un nodo del plano fija el sitio de su grupo: los demás van a P o quedan fuera del grupo. La propuesta de cada extremo (`Propose`, `OnThePlan`) solo mira los puntos dibujados, así que no depende del orden de los tramos.
  - Tests (Simulation, plano escrito a mano): (a) el nodo de inicio de un redondeo a `s − 1` mm de un nodo construido **y a menos de medio ancho de su eje** da `node_spacing` y la red no cambia (el caso de CA-7 que hoy se uniría en silencio); (b) una curva que pasa a 1 m de un camino construido da `overlap`, no una T en su nodo generado; (c) un nodo de curva exactamente sobre el eje de R, a `s` o más de sus nodos, con el trazo cruzando: Construible, R se parte en P y P tiene 4 ramas; el mismo a `s − 1` mm de un nodo de R: `node_spacing`; (d) con P tocando R, un tercer tramo cuyo extremo libre cae a `s − 1` mm de P, toca uno de los tramos de P y no toca R (`Touched` mira la red antes que el plano, `OnThePlan`): propone como `JoinedEnd` el extremo de P y el grupo queda en P, no en el pie de R; (d2) el mismo con el extremo libre a 1 m de P, en todos los órdenes de los tramos, sin tocar R y tocándolo: P no se mueve; (e) el extremo de un trazo que llega en esquina (90°) al de otro, tocando R: se une a R como hoy (test que ya pasa y protege que la regla no alcanza a los extremos).
  - **Caso CA-H043-5c** (qa-tester, r624: se acota el test, no cambia la especificación): el punto compartido es **intermedio en los dos trazos** (cada trazo tiene un tramo que acaba en él y otro que sigue con giro suave: cuatro extremos de nodo del plano), sin ancla, a `s − 1` mm de un nodo construido y tocando la superficie de su camino: `node_spacing` y la red no cambia. Un punto compartido que es extremo de alguno de los dos trazos queda fuera de este test: sigue con «Unión de extremos» (test e). **Criterio de núcleo**: CA-7b pasa por `qa-tester` (¿cada caso es comprobable y tiene su test?) antes de que la historia se reparta, por la regla de especialistas de `sesiones.md`; la principal lo encarga, no la sesión de desarrollo.
- [x] CA-H079-7c (cruce junto a un nodo generado; r617): con los tramos partidos, dos tramos a ambos lados de un cruce X que no comparten nodo se comparan con `Touch` (`RoadPlanEvaluator.cs:469-476`, usado en `:364` con la red y en `:381` con el plano; el `RunBetween` de la 078 solo encadena por nodos de curva, y X no lo es). Con el camino de tierra (1,5 m) se tocan si un nodo generado queda a menos de 1,5 m del eje de la otra rama, es decir, a 2 m de X con un cruce de menos de unos 48°. **Decisión del usuario (2026-12-22, «la alternativa simple»):** el nodo generado se mantiene y la simulación no cuenta como solape el contacto en ese nodo con la rama cruzada; lo hace la **079b** (`historia-079b-el-contacto-en-el-nodo-de-curva-junto-a-un-cruce-no-es-solape.md`, Simulation, rama propia, integrada antes que esta), que define con precisión qué contacto se exime. Tests, desde los trazos de la herramienta y con la 079b en `main`: el lazo de CU-11 cruzado a 90° con un redondeo que empieza a 2 m de X es **Construible**; cruzado a 35° (por encima de `junction_narrow_min_angle_deg`, 20°) con el redondeo a 2 m de X (2 m · sen 35° ≈ 1,15 m < 1,5 m) es **Construible**, sin `overlap`, y al confirmarlo la red tiene nodo en N; y cruzado a 90° con el redondeo a `s − 1` mm de X da **`node_spacing`** (N se compara con X en `NodeSpacing`), como junto a un nodo construido (CA-7). El ensamblador no cambia por este criterio. — `LoopWithACurveBesideItsCrossing_IsBuildableFromTheSpacing`
- [x] CA-H079-7d (cierra CA-H079b-1, 1b y 3; previa r827): se quitan los cuatro `Skip` de `tests/Simulation.Tests/Roads/CurveNodeBesideACrossingTests.cs`, el de `StraightBranchWithANodeOnIt_IsNotReused` (`CurveNodeBesideACrossingTests.Reuse.cs`) y la constante `WaitsFor079`, y los tests pasan. Los planos, con caminos escritos a mano. — `CurveNodeBesideACrossingTests`, sin ningún `Skip` de la 079:
  - **CA-H079b-1**: cruce a 35° con 1,5 m, N a 2 y a 2,6 m de X, y la T que nace en B en X → Construible (`NodeOfACurveBesideACrossing_At35Degrees_IsBuildable`).
  - **CA-H079b-1b**: dos ramas de 4 m a 90°, cada una con su nodo a 2,5 m → Construible (`BothBranchesRounded_AtRightAngles_IsBuildable`); a 35° con 1,5 m y los nodos a 2 m → sin `overlap` (`BothBranchesRounded_At35Degrees_DoesNotOverlap`).
  - **CA-H079b-3**: el cruce a 35° sobre un camino construido, con N a 2 y a 2,6 m → Construible, N en la red y X con 4 ramas (`NodeOfACurveTwoMetresAlongABuiltRoad_IsBuilt`). Necesita además la [079b-5](historia-079b-5-el-trozo-que-sale-de-una-union-no-se-reutiliza.md): sin ella `FindReused` toma X→N por un trozo del camino construido.
- [x] CA-H079-8 (medida, sin límite): se repite `TheGhostOfThePlanOfCA83_IsMeasured` en Release y se anotan geometría, ensamblado y malla antes y después. Es el dato de partida de la 076; esta historia no promete cumplir el presupuesto (ver «Coste» abajo). — medido, en «Medida de CA-H079-8»
- [x] CA-H079-9 (captura, la revisa el usuario): un camino con quiebros de 90°, 45° y 30°, dos curvas seguidas con un recto corto entre ellas y el lazo de CU-11 (cruzado a 90° y a 35°, con la curva a 2 m del cruce), en plano y construido. **Qué debe mirar**: que en los nodos de las curvas no se ve costura, escalón ni pieza distinta; que la forma del camino es la de antes; que un clic sin giro deja su nodo (P1); que entre las dos curvas seguidas hay un solo nodo y que cada una se selecciona y se borra sin llevarse la otra (P2); que una cadena de tres giros de 20° con clics a 2 m se construye y que sus curvas sin nodo entre ellas se seleccionan y se borran juntas (P6b); que las curvas de 90° y 45° se seleccionan y se borran solas. La curva de 30° (nodo único) todavía no se puede borrar entera dejando sus rectos: eso es la historia 080 (P5) y no se mira aquí.
- [x] CA-H079-10 (anillo; hallazgo del usuario del 2026-12-23, `anillos.png`; r681): un trazo que termina en su propio nodo de inicio («Cerrar anillo»), con al menos tres nodos distintos tras partirlo (p. ej. tres quiebros de 90° redondeados), se ensambla en tramos con pares de nodos distintos y es **Construible**, sin `min_ring`. A la inversa, si tras partirlo quedan menos de tres nodos distintos sigue dando `min_ring`. Test antes que la implementación (aserción que falla hoy: `min_ring`). El anillo entra también en la captura de CA-H079-9. Si con la 079 hecha sigue fallando, mirar el nodo de cierre en `RoadPlanTopology.cs` (5.º archivo). — `RingDrawnInOneStroke_IsBuildable` y `RingOfFewerThanThreeNodes_IsStillMinRing`
- [x] CA-H079-11 (añadido por r888; guarda de CA-H079b5-8): un trazo que va entero a lo largo de un camino construido se sigue reutilizando con los nodos de sus curvas, que ahora se quedan donde están. Los nodos a los que solo llegan trozos reutilizados no se construyen y no cuentan para `node_spacing`. — `NodesOfAStrokeThatIsAllTheRoad_KeepNoSpacing`, `AnyStrokeJoinedInOneSection_IsJoinedWithTheNodesOfTheTool` y `AnyStrokeJoinedBeforeTheStory_IsStillJoined`

## Archivos
**Recuento de r863 (2026-12-26, contra `main` `07349c36`; con `PlanEndGroups.cs` añadido al releer la 074): 7, más de los 5 permitidos, así que no se ha empezado.**
1. `src/Presentation/Tools/RoadPlanAssembler.cs`: parte cada trazo. La separación ya le llega en `limits.Junctions.MinNodeSpacingMm` (es la misma que `IRoadRulesReader.MinNodeSpacingMm`), así que **`PlanGhost.cs` y `RoadPlanController.cs` no cambian**.
2. `src/Simulation/Roads/SectionEnds.cs`: CA-7b.
3. `src/Simulation/Roads/RoadPlanJunctions.cs`: la tangente de `TangentBranch` pasa a un sitio común con CA-7b.
4. `src/Presentation/Tools/FittedPlan.cs` (no estaba contado): `Of` e `IsASideOf` suponen que cada tramo empieza y acaba en un clic. Con el trazo partido, tras un quiebro redondeado el último tramo empieza en un nodo generado, `Of` devuelve `null` y el anuncio del imán vuelve a leer el trazo sin ajustar (rompe CA-H046b-5).
5. y 6. `PlanMarkModel.cs` y `PlanMarkBuilder.cs` (no estaban contados): la marca del trazo `n` lee `Parts[n]`, que va por tramo. Con cada quiebro partido, casi todas las marcas tomarían la clase y los motivos de otro trazo. Es el defecto que ya arregla la [041](historia-041-la-parte-ajustada-a-la-vista.md), `Lista`.

7. `src/Simulation/Roads/PlanEndGroups.cs`: el nodo del plano fija el sitio de su grupo (CA-7b, «Con los grupos de extremos»).

`[PREGUNTA: recomendada]` Hacer antes la 041: esta queda en 5 archivos (1 a 4 y 7), sin partirla. La alternativa es sacar CA-7 y CA-7b a una historia de Simulación propia (3 archivos), pero la 041 seguiría haciendo falta antes. Si CA-H079-10 pide tocar `RoadPlanTopology.cs`, serían 6: entonces CA-10 pasa a su propia historia.

`PlanConfirmation.cs` (`:87`, `:153`) y `PlanMarkModel.cs` (`:309`) usan `Assemble` sin cambio de firma: compilan igual. Tests: `tests/Presentation.Tests/Tools/PlanCurveNodesTests.cs` (nuevo) y los revisados de la 039, 043, 046 y 050.

La 074 y la 079b ya están en `main`; lo que r789 pedía comprobar al empezar sobre los grupos de la 074 está hecho y escrito en CA-7b. Al empezar se repite solo el recuento, contra el `main` que tenga la 041.

**Recuento de r888 (2026-12-26, contra `main` `d382b854`, con la 041 integrada): 5** (1 a 4 y 7). `PlanGhost.cs`, `PlanMarkModel.cs` y `PlanMarkBuilder.cs` ya reúnen los tramos por trazo y no cambian. Tocados: esos 5. Con la previa se añade `SectionResolver.cs` (6), en un commit `refactor` aparte. El evaluador va aparte, en la [079c](historia-079c-las-filas-de-tramos-no-dependen-del-orden.md) (2 archivos), en esta misma rama.

## Coste (aviso para la 076)
Partir no abarata el fantasma por sí solo: `RoadPlanPieces.Of` sigue recorriendo el plano entero, y con 39 tramos en vez de 1 el cruce de cada tramo con los demás (`SectionResolver.PlanCrossingsWith`) pasa de unas 18 000 comprobaciones de cuerdas (el trazo consigo mismo) a unas 50 000 (estimación r588, sin medir). La geometría puede salir igual o peor hasta la 056; la malla debería bajar mucho (piezas de unos 14 vértices en vez de una de 380). CA-8 lo mide.

## Fuera de alcance
El coste (076 y 056); el gesto del modo curva (051) y la herramienta del trazo libre; la esquina interior recta (pregunta 19); la Acequia (pregunta 20); quitar nodos generados leyendo la red (P3: decidido que no se quitan, se rechaza); borrar una curva de nodo único (P5, historia 080).

## Decisiones del usuario (2026-12-22), ya en la especificación
P2, P3 y P6b están en la regla 11 (`especificacion.md:251`, «Cambio admin 2026-12-22»: nodo único entre curvas seguidas, nodos generados juntos y nodo generado junto a lo construido), y también el giro muy suave sin nodo (flecha 0), que la 077 ya implementa (`StrokeNodes.cs:81-82`). Lo que bloqueaba el paso a `Lista` ya no lo bloquea.

## Premisas revisadas (r617, 2026-12-22)
- La 078 (rama `sesion/r610-078`, `Implementada`, sin integrar) da lo que esta historia necesita de la simulación: `PlanJunctionSet.IsCurveNode`/`CurveCutOf` (nodo de dos ramas con giro suave: corte a inglete, sin plataforma), `RunBetween` en `PlanOverlaps` (dos tramos seguidos unidos por nodos de curva se miran como un solo eje) y `IsBesideTheirNode` en `RoadPlanEndJoins` (un extremo libre no se une al tramo con el que ya comparte su otro extremo). El nodo de curva se reconoce **por la geometría**, no por una marca: también lo es un nodo de cruce cuyo anillo queda fuera (`min_ring`) y deja dos ramas con giro suave.
- `NodeSpacing` (`RoadPlanEvaluator.cs:318-332`) ya compara los nodos nuevos con los de la red y con los demás nodos nuevos del plano: CA-7 no necesita código propio **si** el nodo generado llega como `NewNode`. Lo que lo impide es `SectionEnds` (CA-7b).
- Su pendiente (CA-H078-5 `a + 1°`, en `JunctionBuilder.cs`) no afecta a esta historia.

## Qué cambia en el hash, la huella, los vectores y el soak
- **Hash de la red y guardado**: lo trazado **desde ahora** tiene más nodos y tramos (un quiebro de 90°: de 2 nodos y 1 tramo a 4 y 3), así que su contenido guardado y su hash son otros. Lo ya guardado no se migra (CA-H078-7).
- **Huella de `BuildRoad`**: mismo formato; otra huella para el mismo dibujo, porque el plano tiene más partes. Vista y confirmación cambian a la vez (CA-5), así que no hay rechazo por `result_changed`. `MoveNode` no cambia.
- **Vectores dorados**: los de la 077 y la 078 cubren la geometría y la red. Los tests de Presentation con número de tramos, piezas o huellas anotados (039, 043, 046, 050, 038 vía el plano de CA-83) se actualizan uno a uno; la ficha lista cuáles y por qué.
- **Soak**: el hash del día 1 12:00 no cambia (`1622e6deff71784a`; SimCli no construye caminos). No hace falta soak de 10 días por esta historia.

## Dependencias
- Depende de: 077 y **078 integrada y limpia** (no se manda a la red lo que no está probado en ella); 043, 046a y 050 (integradas); 018b-2a integrada (comparten `RoadPlanController.cs`). No depende de la 082 (otro archivo).
- Depende también de la **079b** (integrada y limpia antes de empezar esta; regla 6 de «Revisión independiente antes de integrar»): sin ella la 079 traería `overlap` a los cruces de menos de unos 48° junto a un nodo generado. El `node_spacing` de un nodo generado a menos de `s` de un cruce se queda (decisión del usuario).
- Depende también de la **041** (r863): sin ella las marcas del plano toman la clase de otro trazo.
- Depende también de la **079b-5** (antes o a la vez; CA-H079-7d).
- Desbloquea: 076 y 080. En serie con 051 y 069 por `RoadPlanAssembler.cs` y `RoadPlanController.cs`.

## Evidencias
**Fallo inicial** (sin tocar `src/`):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanCurveNodes|FullyQualifiedName~MagnetAnnouncement"`: 9 fallan. CA-1 `AKinkOf90Degrees…` Expected `[[0], [1], [0]]`, Actual `[[0, 1, 0]]` (1 tramo); CA-2 `AnEngagedKink…` Expected 6 tramos, Actual 2; CA-3 `TwoArcsInCurveMode…(2000)` Expected 2, Actual 1; CA-6 `TheGhostOfThePlanOfCA83…` Expected 39 piezas, Actual 1; imán `OnTheLineOfTheStrokeInProgress…(-30,5)` Expected `TJunction`, Actual `CannotJoin`.
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanFromTheTool|FullyQualifiedName~RoadPlanCurveNodeEnd|(FullyQualifiedName~CurveNodeBesideACrossing&Category!=Slow)"`: 25 fallan. CA-7b `NodeOfACurveOnTheAxis…UnderTheSpacing…` Expected `(NewNode, P)`, Actual `(ExistingNode, …)`; `FreeEnd…` Expected `NewNode` en P, Actual `OnSection` en el pie; CA-7d los 8 casos que tenían `Skip` (`overlap`, `min_ring`, `reused_road`); CA-10 `RingDrawnInOneStroke…` `min_ring`; CA-7 y CA-7c sin `node_spacing` o con `min_ring`.
- CA-11 (con la historia ya implementada; lo encontró el barrido lento de la 079b-5): `AnyStrokeJoinedBeforeTheStory…` `164 of 4480: … Rejected`; `NodesOfAStrokeThatIsAllTheRoad…` Expected `reused_road`, Actual `node_spacing`. La herramienta no manda esos planos (son curvas cortas partidas a mano en sus dos extremos), pero un mod sí puede.
- Ya pasaban y protegen: CA-7b (e), CA-10 a la inversa, la clase y el eje de CA-4.

**Verde final** (2026-12-27, tras los arreglos de la previa): rápidas de `TheGrass.sln`, 13.173 pasan (10.540 de Simulation y 2.633 de Presentation), 0 fallan, 1 omitida (no es de la 079). En Release, con sus lentas: `Roads` 1.264 (1 omitida) y `Tools` 749; lentas de `Session` y `SimCli`, 60; 0 fallan. `dotnet format` limpio. SimCli Release con río, semilla 1, día 1 12:00: `1622e6deff71784a`, y 24:00 `1ba03d3a9faf04ae`, sin cambios.

**CA-H079-4, medido** (200 planos con semilla, la mitad con caminos construidos; 315 trazos):
- Eje: los arcos nuevos quedan a 2 mm o menos de los de antes. Se comparan los arcos y no sus cuerdas: media curva puede llevar menos cuerdas, y el eje muestreado se aparta hasta 7 mm en algún caso. El muestreo ya admite 10 mm por cuerda (`ArcSampling.ToleranceMm`).
- Clase: los 165 trazos que se podían construir siguen pudiéndose; en esta muestra no aparece ninguna de las dos excepciones.
- Motivos: el test separa el `overlap` de una unión cuya plataforma no cabe (parámetros `0/0`) del de dos superficies que se pisan. Así, de los 150 rechazados, 53 siguen por lo mismo, 86 cambian de motivos y 11 pasan a construibles. La tabla completa está en `RoadPlanFromTheToolTests.Changes.cs`; por motivo (trazos):

| Motivo | Desaparece | Aparece |
|---|---|---|
| `min_ring` | 49 | 0 |
| `overlap` de una unión | 46 | 6 |
| `overlap` de superficies | **0** | 33 |
| `self_overlap` | 1 | 0 |
| `node_spacing` | 2 | 48 |
| `junction_angle` | 7 | 2 |
| `junction_branches` | 0 | 18 |

- **Los `overlap` que desaparecen (46) son todos de una unión**, ninguno de superficies: la unión ya sigue por la curva (079b) o se hace en otro nodo. En 22 el plano da ahora el de superficies, en 18 otro motivo, y 6 pasan a construibles.
- **El `self_overlap` que desaparece** (plano 124): el final del trazo tocaba su propio tercer lado y ahora se une a él en un nodo. Sigue rechazado por `junction_angle`.
- **Solapes reales**: los 200 planos tienen 90 contactos lejos de un nodo común, y los 90 siguen rechazados (`overlap`, `self_overlap`, `min_ring` o `junction_angle`). Un contacto junto a un nodo solo se admite hasta donde se tocan dos ramas con el ángulo mínimo.
- **Los 11 que pasan a construibles**: 5 solo tenían `min_ring` y ya tienen tres nodos (CA-10; planos 4, 40, 64, 108 y 165). Los otros 6 tenían el `overlap` de una unión (la ficha decía 5: el del plano 177 tenía además `min_ring`):
  - Plano 42 (los dos trazos) y 43 (trazo 0, que tenía además `node_spacing`): un trazo empieza junto a una curva suave del otro. La T quedaba a 1,2 m del nodo de esa curva y ahora se hace en él.
  - Plano 101 (los dos trazos): T a 3,2 m de una curva. El corte de la plataforma llega a la curva y ahora sigue por ella.
  - Plano 177 (trazo 0): cruces con `min_ring`, resueltos con los nodos nuevos. El trazo 1 sigue rechazado, así que el plano no se puede confirmar.
  - El plano 4 tampoco se puede confirmar: su trazo 1 sigue rechazado por `junction_angle`, por el mismo contacto de antes.

**Medida de CA-H079-8** (Release, plano de CA-83, un solo equipo, con otra sesión abierta): antes, 1 pieza; ahora, 39, con los mismos 380 vértices.

| | Antes p50 / p95 | Ahora p50 / p95 (5 medidas) |
|---|---|---|
| Geometría | 5,0 / 5,8 ms | 4,8-7,1 / 11,1-12,4 ms |
| De ella, ensamblar | 1,4 / 1,6 ms | 0,2-0,6 / 1,5-1,7 ms |
| Malla | 1,5 / 2,9 ms | 0,5-0,7 / 0,8-0,9 ms |

El p95 de la geometría se dobla, como avisaba «Coste», y la malla mejora.

**Repetida tras descartar por caja** (previa r897, M3; 2026-12-27, medidas alternadas en el mismo equipo, sin garantía de reposo): el p95 de la geometría pasa de 11,0-12,0 ms (y una medida de 22,1) a 7,0-9,0 ms (y una de 13,5); el p50, de 4,2-8,0 a 4,6-6,3 ms. Sigue por encima de los 2 ms de ADR-0016 D6, que ya se incumplían antes: el resto es rehacer el plano entero en cada movimiento, y lo recogen la 056 y la 076.

**Tests anteriores cambiados** (cambia el número de tramos, no la forma): en `RoadPlanAssemblerAnchorTests`, `KinksOnBothSides…` (2 a 6), `KinkOnlyOnItsOwnStroke…` (2 a 4) y `RightAngleWithoutAnchor…` (1 a 3; ahora se llama `…_IsRounded`); en `PlanConfirmationTests`, los dos del quiebro (1 a 3); en `PlanArcsAndAnchorsTests`, `AStrokeWithAnArc…`, `ARoundedStraightStroke…` y `AReversedStroke…`; en `PlanMarkStrokesTests`, los cinco del quiebro, con una parte evaluada por tramo; `TheQueuedAxis_OfAPlanWithAKink…`, `TheAskedPlan…` y `TheGhost_IsCalculating…` (con dos casos: si el clic sigue recto, el tramo anterior también conserva su clase).

**Decisiones propias** `[PREGUNTA: aplicada la recomendada …]`:
- El nodo del plano fija el sitio de su grupo de extremos: los demás van a él o se quedan fuera (`PlanEndGroups.Candidates`).
- Un trazo que empieza justo donde acaba otro y lo sigue sin girar es el mismo dibujo (`SectionEnds.EndThatGoesOnFrom`), pero no si están a dos niveles (una pasarela y un camino; `PathThatGoesOnAsAFootbridge_IsTheEndOfAStroke`).
- Si el nodo cae sobre otra calle del mismo plano, salvo el redondeo a 1 mm, esa calle pasa por él.
- El imán lee también el trazo en curso ya redondeado, no el dibujado (`FittedPlan.AlongTheClosest`).
- Un trazo cuyo final toca su propio principio se une a él con una T, como a otro camino: ya son tramos distintos (`EndThatTouchesTheStartOfItsOwnStroke_MakesATWithIt`). La regla 11, «Unión de extremos», habla de «otro camino».

**Capturas de CA-H079-9** (r944, 2026-12-27, semilla 1; pendientes de la revisión del usuario), en `production/informes/evidencias/herramientas-de-trazado-079/`:
- `01-plano-quiebros-curvas-y-anillo.png` y `02-construido.png`: quiebros de 90°, 45° y 30°, dos curvas seguidas con recto corto, cadena de tres giros de 20° (abajo, en el centro) y anillo.
- `03-construido-curvas-cerca.png`: las curvas de cerca.
- `04-editar-una-curva-seleccionada.png`: en Editar, una de las dos curvas seguidas seleccionada sola.
- `05-plano-cruces-90-y-35.png` y `06-construido-cruces-90-y-35.png`: a la izquierda el lazo a 90°; a la derecha el cruce a 35°, hecho con dos trazos. La curva queda a unos 2 m del cruce (puesta a ojo, sin medir).

No están capturados el borrado de curvas, la selección conjunta de la cadena de 20° (P6b) ni el nodo del clic sin giro (P1).

**Visto al capturar, sin diagnosticar**: en 02, 03 y 06 salen manchas rojizas difusas en el terreno junto a las curvas y los tramos en diagonal construidos; en 05 el texto «Se puede construir» se monta sobre «Ajustado».

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta la revisión independiente previa a integrar) · Archivos: FittedPlan, RoadPlanAssembler, PlanEndGroups, RoadPlanJunctions, SectionEnds
Corregido durante la sesión: dos trazos que salen en sentidos opuestos del pie del imán sobre una calle oblicua del plano dejaban a la calle sin nodo (`Cross_OverAnObliqueSectionOfThePlan…`), y CA-H079-11. Sin hallazgos abiertos.

Arreglos de la previa `previa-r888-079.md` (2026-12-27): M1 y M2, tabla fija de motivos y comprobación de contactos sin el evaluador (`RoadPlanContacts`), sin ningún solape real perdido; M3, descarte por caja; m4, decisión propia con su test; m5, test de la excepción, que falla si se quita. Falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Presentación: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (CA-H079-9; una sesión sin ventana la deja pendiente y la historia sigue `Implementada`.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

**Capturas aceptadas por el usuario el 2026-12-27** (`01-plano` y `03-construido-curvas-cerca`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta las capturas 01 y 03 el 2026-12-27.
