# Historia 079b-2: El ensamblador no pone el nodo de curva junto a un cruce

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista, en cadena después de la 079 (misma rama) y con la 079b-1 integrada antes. Diseñada por r624 el 2026-12-22 tras la previa r625 (S1). **Antes de repartirla, responder la `[PREGUNTA]` de proporcionalidad de abajo.**
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: CA-H079-7c y la 079b-1, que da `CurveNodesBesideCrossings.Of(RoadPlan, IRoadNetworkReader, IRoadRulesReader)`: las uniones entre tramos seguidos que son nodos de curva junto a un cruce. Esta historia hace que el ensamblador funda los dos tramos de cada una, en **todos** los sitios que ensamblan, para que fantasma, marcas, consulta y orden lleven los mismos tramos (D8). El comando lleva ya el resultado: el manejador no deduce nada.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:251`) con la excepción de la 079b-1.
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva») y D8 (lo que se ve es lo que se construye).
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## De dónde sale la red en cada llamada (S1 de la previa r625)
`RoadPlanAssembler.Assemble(strokes, IRoadNetworkReader roads)`: la red va **en cada llamada**, nunca en el constructor (quedaría vieja tras una publicación). **Sin sobrecarga sin lector**: el compilador obliga a los seis sitios. El constructor recibe `IRoadRulesReader` (anchos, `s` y límites del giro suave que pide la consulta); `PlanCut.AssemblerOf(rules)` es la única fábrica y el controlador deja de construir el suyo (`RoadPlanController.cs:124`).

| Sitio | Lector | Por qué es coherente |
|---|---|---|
| `PlanGhost.CutWith` (`PlanGhost.cs:150`) | `PlanCut.ReaderOf(network)`, el mismo que pasa a `RoadPlanPieces.Of` en `:151` | Funde y corta sobre la misma red. |
| `PlanGhost.SectionsKept` (`:163`) | el mismo `network`, que `CutWith` le pasa | La caché `_placed` pasa a guardarse por versión **y** red (por referencia): con otra publicación el plano colocado se vuelve a ensamblar, si no compararía tramos fundidos con otra red. |
| `PlanMarkModel.PieceCutter.CutOf` (`PlanMarkModel.cs:309`) | `PlanCut.ReaderOf(network)`, un solo lector para `:309` y `:311` | Igual que el fantasma; corre en el hilo de la vista previa y la red publicada es inmutable. |
| `RoadPlanController.Ask` (`RoadPlanController.cs:160`) | se construye la captura **antes** de ensamblar (`_capture.Build`) y el lector es `PlanCut.ReaderOf(capture?.Roads)` (`WorldCapture.Roads`) | Funde con la red que evalúa la consulta. Sin captura, `NoRoadsAround`: la consulta falla igual con su motivo y no se envía nada. |
| `PlanConfirmation.Confirm` (`PlanConfirmation.cs:87`) | `ConfirmationPorts.LatestCapture` devuelve un `ConfirmationWorld(PreviewCapture Capture, IRoadNetworkReader Roads)` salido de **una** construcción de la captura; ensambla con su `Roads` y revalida con su `Capture` | La orden lleva exactamente lo que se revalidó. Si la red cambió desde la vista, la huella cambia y se rechaza con `result_changed`, como hoy. |
| `PlanConfirmation.NextProblem` (`:153`) | `ports.LatestCapture().Roads` | Solo coloca la vista en el tramo del problema. Si la red cambió, la consulta de la vista ya está desfasada (`WhatItReadsChanged`) y se repite; sin problemas vuelve antes de ensamblar. |

`CaptureBuilder.cs` no cambia: la red de la captura ya es pública (`WorldCapture.Roads`).

## Criterios de aceptación
Camino de tierra (1,5 m, `s` = 2 m de `data/`; los tests leen los valores). Mismos casos geométricos que la 079b-1, ahora desde los trazos de la herramienta.
- [ ] CA-H079b2-1 (lazo de CU-11 a 35°, redondeo a 2 m de X): el plano ensamblado tiene un tramo menos que con la 079 sola y la evaluación da **Construible** (ni `overlap` ni `node_spacing` ni `min_ring`). A 2,7 m: mismos tramos que con la 079 sola y Construible. Test antes que la implementación (aserción que falla con la 079 sola: `overlap`).
- [ ] CA-H079b2-2 (fundir): el tramo fundido tiene los puntos y las primitivas de los dos en orden, N como punto sin nodo, las partes ajustadas de los dos, el modo y el inicio del primero; `SectionStarts`, `PlanModes` y `AdjustedParts` tienen una entrada por tramo tras fundir.
- [ ] CA-H079b2-3 (camino construido): con X sobre un camino construido R a más de `s` de sus nodos, a 2 m y 35°: al confirmar, R se parte en X, la red no tiene nodo en N y la sección construida va de X al nodo siguiente con el arco dentro.
- [ ] CA-H079b2-4 (lo que se ve es lo que se confirma): fantasma, marcas, consulta y orden llevan los mismos tramos fundidos (`WhatIsSeenWhileDrawing_IsWhatIsConfirmed` y `TheGhostPieces_AreThoseOfThePlanWithTheClick_OverTheBuiltNetwork` en verde con el caso de CA-1 sobre R); tras confirmar el de CA-1, borrar la sección que va de X al nodo siguiente se lleva la curva y el recto vecino a la vez, y no queda nodo en N.
- [ ] CA-H079b2-5 (la red cambia): con el fantasma del caso de CA-H079b2-3 ya cortado, se publica una red sin R: el fantasma vuelve a ensamblar (no reutiliza `_placed`) y N vuelve a ponerse; confirmar con la vista anterior da `result_changed`.
- [ ] CA-H079b2-6 (coste, sin límite): `TheGhostOfThePlanOfCA83_IsMeasured` en Release anota el tiempo de la consulta junto a los de la 079 (CA-H079-8).
- [ ] CA-H079b2-7 (captura, la revisa el usuario): el lazo de CU-11 cruzado a 35° y a 90°, en plano y construido. **Qué debe mirar**: que a 35° el plano se construye y no hay nodo al pie del cruce; que esa curva se selecciona y se borra con su tramo vecino; que a 90° la curva tiene sus nodos y se borra sola.

## Archivos
Producción: 5, contados por r624 contra `main` `74c2833c` (con los cambios de la 079 encima).
- src/Presentation/Tools/RoadPlanAssembler.cs (`Assemble(strokes, roads)`; funde tras `StrokeNodes.Split` las uniones que nombra la consulta; constructor con `IRoadRulesReader`)
- src/Presentation/Tools/PlanGhost.cs (`:150`, `:163` y la clave de `_placed`; `PlanCut.AssemblerOf`, `:208-209`)
- src/Presentation/Tools/PlanMarkModel.cs (`:309`)
- src/Presentation/Tools/PlanConfirmation.cs (`:87`, `:153`; `ConfirmationPorts` y `ConfirmationWorld`)
- src/Presentation/Tools/RoadPlanController.cs (`:124` por `PlanCut.AssemblerOf`; `Ask`, `:157-166`, captura antes de ensamblar; `CaptureOf`, `:168-174`, y el puerto de `ToolOf`, `:127`)

Tests: `tests/Presentation.Tests/Tools/PlanCurveNodesTests.cs` (de la 079) y los que construyen `RoadPlanAssembler` o `ConfirmationPorts` (cambio de firma).

## [PREGUNTA] ¿Merece la pena? (r624, para el usuario)
Lo que evita: que un camino que cruza a otro (o a sí mismo) **en ángulo cerrado, de menos de unos 48°**, con una curva que empieza a unos 2 m del cruce, salga «No construible» por solaparse; y que cualquier curva que empiece a menos de 2 m de un cruce salga «No construible» por nodos demasiado juntos. Lo que cuesta: dos historias (079b-1 y esta), 7 archivos, una consulta más cada vez que se mueve el ratón, y seis sitios del dibujo que tienen que fundir igual para que lo que se ve sea lo que se construye.

La alternativa más simple: **dejar el nodo y no quitarlo**, y que la simulación no cuente como solape el contacto entre la curva y el camino cruzado cuando entre ellos solo hay ese nodo de curva y el cruce (como ya hace la 078 con dos tramos unidos por un nodo de curva). Serían unos 2 archivos de Simulation (`RoadPlanEvaluator.cs` y `PlanOverlaps.cs`, a contar), sin tocar el dibujo, y el plano se construye con la misma forma de siempre. Diferencias: la curva tendría su nodo a 2 m del cruce y se borraría sola, no con el recto vecino; y la curva que empiece a menos de 2 m del cruce seguiría saliendo «No construible» por nodos demasiado juntos, como ya pasa junto a un nodo construido (P3): el jugador mueve el giro un poco más lejos.

Mi recomendación, con franqueza: la alternativa. Lo que evita la 079b es un caso estrecho, y su coste está sobre todo en mantener iguales fantasma, marcas y orden, que es donde más defectos han salido. Si el usuario elige la alternativa, la 079b-1 y esta se sustituyen por una sola historia de Simulation, y CA-H079-7c cambia de «el test lo deja en `overlap`» a «Construible».

## Qué cambia en el hash, la huella, los vectores y el soak
- Solo los planos con una unión nombrada: un tramo menos en el comando (otra huella) y un nodo menos en la red. Los demás, igual que con la 079.
- Soak: el hash del día 1 12:00 no cambia (`b8dd4e089ab7259d`; SimCli no construye caminos).

## Fuera de alcance
El coste de fondo (076 y 056); el segundo orden (un nodo que, tras fundir, quedara junto al mismo cruce: no se repite la consulta, y si pasa se rechaza con `overlap` como en la 079).

## Dependencias
- Depende de: 079 (misma rama, antes) y 079b-1 (integrada antes de empezar esta, regla 6 de «Revisión independiente antes de integrar»).
- Desbloquea: el cierre de CA-H079-9 con el lazo cruzado a 35°.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Presentación: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (CA-H079b2-7; una sesión sin ventana la deja pendiente.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
