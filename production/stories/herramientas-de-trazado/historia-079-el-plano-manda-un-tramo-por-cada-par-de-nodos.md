# Historia 079: El plano manda un tramo por cada par de nodos (dos nodos por curva generada)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista, en espera de que la 078 (`sesion/r610-078`) esté integrada y limpia (diseñada por r588; P3 y P6b decididas por el usuario el 2026-12-22; premisas revisadas por r617 contra `main` `da82bcff` y la rama de la 078)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura: cambia lo que se ve en los nodos)
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: C1 del informe de impacto del 2026-12-21 y punto 5 de su revisión técnica («C1 va en el comando»). Hoy `RoadPlanAssembler.RoundedSides` (`src/Presentation/Tools/RoadPlanAssembler.cs:85-102`) manda un tramo por cada lado entre puntos anclados, con todos sus arcos dentro, y `AsPlaced` (`:58-66`) un tramo por trazo del modo curva. Con esta historia el ensamblador pasa cada uno por `StrokeNodes.Split` (077) y manda **un `RoadPlanSection` por tramo entre nodos**. Como el comando lleva esos tramos, el manejador no deduce nada: repetir una orden no depende del algoritmo.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:249`, y «Quiebro enganchado», `:241`); `pruebas.md` CU-05 y CU-11 (filas del 2026-12-21).
**Requisitos**: TR-cam-008, TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva»: van como puntos del trazo que lleva el comando) y D8 (lo que se ve es lo que se construye).
**Ensamblado**: Presentation, y Simulation por CA-7b (`SectionEnds.cs`) · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H079-1 (CU-05): un trazo recto con un quiebro de 90° se ensambla en 3 tramos (recta, arco, recta) y uno de 30° en 2 (unidos en el punto medio del arco); `AdjustedParts` marca solo los arcos; `SectionStarts` y `PlanModes` tienen una entrada por tramo, en el orden del trazo. Test antes que la implementación (aserción que falla hoy: 1 tramo).
- [ ] CA-H079-2 (quiebro enganchado, CA-H043-5b): un clic intermedio anclado sigue partiendo el redondeo; cada lado se parte además en sus nodos de curva; el ancla vuelve solo al punto de su posición y los nodos generados no llevan ancla.
- [ ] CA-H079-3 (modo curva y libre, P9): un trazo con arcos (`AsPlaced`) se manda partido por la misma función, en modo `Curve`. El biarco de tres puntos (dos arcos que se tocan; sus extremos son nodos de clic) se fija con dos casos, según las reglas 3a-3c de la 077: (a) el punto donde se tocan dista `s` o más de los dos extremos del trazo: es nodo y salen 2 tramos, un arco cada uno; (b) dista menos de `s` de alguno de los dos extremos: no es nodo y sale 1 tramo con los dos arcos (el nodo de clic manda, 3c). Los tests de la 050 (`AStrokeWithAnArc_IsSentAsPlacedInCurveMode_WithItsAnchors`, `ARoadEndingOnAPointOfAnArc_MakesACleanJunction`) se revisan uno a uno: cambian el número de tramos, no la forma.
- [ ] CA-H079-4 (misma forma): para los trazos de `PlanArcsAndAnchorsTests` y 200 generados con semilla fija, el eje muestreado de los tramos concatenados es el del ensamblado anterior salvo en los arcos partidos por el punto medio (≤ `tolerancia_geometrica_m` + 1 mm). La evaluación se compara **por tramo del ensamblado anterior**: cada tramo antiguo es Construible si y solo si lo son todos los tramos nuevos que lo cubren, y si no, el conjunto de motivos de esos tramos nuevos es el mismo que tenía el antiguo. Una excepción, que el test cuenta y anota en vez de ocultar: los planos con un nodo generado a menos de `s` de un nodo de la red (CA-H079-7), que pasan a `node_spacing`. Las cadenas de curvas muy juntas (CA-H077-4b) ya no lo son: sus nodos se juntan (P6b) y el plano conserva su clase.
- [ ] CA-H079-5 (lo que se ve es lo que se confirma): la consulta, el fantasma y la orden llevan exactamente los mismos tramos (`WhatIsSeenWhileDrawing_IsWhatIsConfirmed` y `TheGhostPieces_AreThoseOfThePlanWithTheClick_OverTheBuiltNetwork` en verde); al confirmar, la red tiene los nodos de CA-H078-1.
- [ ] CA-H079-6 (fantasma): `PlanGhostCutter.SectionsKept` cuenta ahora tramos entre nodos: en el plano de CA-83 con el cursor en movimiento, los tramos que no son los 2-3 últimos conservan su clase (test con el número exacto de tramos conservados). `Reopen` por el inicio (CA-H050-6) da los mismos nodos que el trazo sin invertir.
- [ ] CA-H079-7 (P3, decisión del usuario, 2026-12-22: nodo generado junto a un nodo de la red): si un nodo de curva queda a menos de `s` (`separacion_nodos_min_m`, `d² < s²`) de un nodo ya construido que no es el suyo, el plano es **No construible con `node_spacing`** y el anuncio dice ese motivo. No se une en silencio a ese nodo, no se quita ni se mueve el nodo generado. Tests: nodo de inicio de curva, punto medio y nodo de frontera a `s − 1` mm de un nodo construido (rechazado) y a `s` mm (Construible); la red no cambia al confirmar el rechazado. Lo que el propio trazo hace al pasar junto a un nodo (regla 11, uniones especiales: se une y se desvía) no cambia: esto solo habla del nodo generado.
- [ ] CA-H079-7b (un nodo generado no es un extremo de trazo; r617): `SectionEnds.Resolve` (`src/Simulation/Roads/SectionEnds.cs:116-158`) trata hoy igual todo extremo de tramo sin ancla, y un nodo generado no lleva ancla (CA-2): si su superficie toca un camino construido, «Unión de extremos» (`Touched`, `:142-148`) lo **mueve** al pie de ese camino o al nodo más cercano a menos de `s` (`OnSectionOrNode`), justo lo que P3 prohíbe, y el tramo acabaría en un punto que no es el suyo. Un extremo sin ancla que coincide exactamente con el extremo de otro tramo del plano es un nodo del plano: no pasa por «extremo sobre el eje» (`:128-135`) ni por «Unión de extremos» con la red; con el plano sigue como hoy (comparte el nodo). Tests: el nodo de inicio de un redondeo a `s − 1` mm de un nodo construido **y a menos de medio ancho de su eje** da `node_spacing` y la red no cambia (el caso de CA-7 que hoy se uniría en silencio); una curva que pasa a 1 m de un camino construido da `overlap`, no una T en su nodo generado. Ver la pregunta 3 del informe de r617 (puntos compartidos por dos trazos, CA-H043-5c).
- [ ] CA-H079-7c (cruce junto a un nodo generado; r617): con los tramos partidos, dos tramos a ambos lados de un cruce X que no comparten nodo se comparan con `Touch` (`RoadPlanEvaluator.cs:360-371`; el `RunBetween` de la 078 solo encadena por nodos de curva, y X no lo es). Con el camino de tierra (1,5 m) se tocan si un nodo generado queda a menos de 1,5 m del eje de la otra rama, es decir, a 2 m de X con un cruce de menos de unos 48°. Tests: el lazo de CU-11 cruzado a 90° no da `overlap`; cruzado a 35° (por encima de `junction_narrow_min_angle_deg`, 20°) con un redondeo que empieza a 2 m de X, el test anota lo que sale. Si sale `overlap`, se marca `[PREGUNTA]` para la principal y no se arregla aquí: es un aviso nuevo que la 079 traería a lazos que hoy dan `min_ring`.
- [ ] CA-H079-8 (medida, sin límite): se repite `TheGhostOfThePlanOfCA83_IsMeasured` en Release y se anotan geometría, ensamblado y malla antes y después. Es el dato de partida de la 076; esta historia no promete cumplir el presupuesto (ver «Coste» abajo).
- [ ] CA-H079-9 (captura, la revisa el usuario): un camino con quiebros de 90°, 45° y 30°, dos curvas seguidas con un recto corto entre ellas y el lazo de CU-11, en plano y construido. **Qué debe mirar**: que en los nodos de las curvas no se ve costura, escalón ni pieza distinta; que la forma del camino es la de antes; que un clic sin giro deja su nodo (P1); que entre las dos curvas seguidas hay un solo nodo y que cada una se selecciona y se borra sin llevarse la otra (P2); que una cadena de tres giros de 20° con clics a 2 m se construye y que sus curvas sin nodo entre ellas se seleccionan y se borran juntas (P6b); que las curvas de 90° y 45° se seleccionan y se borran solas. La curva de 30° (nodo único) todavía no se puede borrar entera dejando sus rectos: eso es la historia 080 (P5) y no se mira aquí.

## Archivos
Producción: 4, contados por r617 contra `main` `da82bcff` (antes 3, contra `ca494cb0`).
- src/Presentation/Tools/RoadPlanAssembler.cs (`Rounded`, `:106-127`, y `AsPlaced`, `:58-66`, pasan por `StrokeNodes.Split(stroke, StrokeNodeLimits)`; un `AssembledStroke` por tramo; la separación llega de `IRoadRulesReader.MinNodeSpacingMm`)
- src/Presentation/Tools/PlanGhost.cs (`PlanCut.AssemblerOf`, `:208-209`, pasa la separación al ensamblador)
- src/Presentation/Tools/RoadPlanController.cs (`:124`, `:125` con la 018b-2a: construye su propio ensamblador, sin pasar por `PlanCut.AssemblerOf`; recibe la misma separación)
- src/Simulation/Roads/SectionEnds.cs (CA-7b: el extremo compartido con otro tramo del plano no se une a la red)
`PlanConfirmation.cs` (`:87`, `:153`) y `PlanMarkModel.cs` (`:309`) usan `Assemble` sin cambio de firma: compilan igual. Tests: `tests/Presentation.Tests/Tools/PlanCurveNodesTests.cs` (nuevo) y los revisados de la 039, 043, 046 y 050.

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
- **Soak**: el hash del día 1 12:00 no cambia (`b8dd4e089ab7259d`; SimCli no construye caminos). No hace falta soak de 10 días por esta historia.

## Dependencias
- Depende de: 077 y **078 integrada y limpia** (no se manda a la red lo que no está probado en ella); 043, 046a y 050 (integradas); 018b-2a integrada (comparten `RoadPlanController.cs`). No depende de la 082 (otro archivo).
- Desbloquea: 076 y 080. En serie con 051 y 069 por `RoadPlanAssembler.cs` y `RoadPlanController.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Presentación: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (CA-H079-9; una sesión sin ventana la deja pendiente y la historia sigue `Implementada`.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
