# Historia 067: Nada del plano desaparece del dibujo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (segunda de la cadena 066 → 067, en la misma sesión y rama; antes de la 065, con la que comparte `RoadPlanPieces.cs`)
> **Capa**: Simulación (piezas del plano)
> **Tipo**: Lógica + Visual
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: `complex_figure_eight` (0 piezas), `complex_loop_chords` (el lazo desaparece) y `complex_grid` (hueco sin relleno en un cruce triple) de la validación visual 064; diagnóstico `production/informes/diagnosticos/diagnostico-trazados-complejos-2026-12-20.md` y revisión `production/informes/revisiones/previa-r501-diagnostico-complex.md` (M1, M2, M4).
**Causas** (leídas en `main`):
- (a) `RoadPlanGraph.Edges` (`RoadPlanTopology.cs:418-419`) excluye toda pieza con `Ring(...).Any()`, y `Ring` (`:458-469`) la marca en **dos casos**: `min_ring` 1, la pieza que va de un nodo a sí mismo (`first == second`); y `min_ring` 2, **dos piezas entre el mismo par de nodos** (`_pairs[...] > 1`, con el par ordenado por `PairOf`, `:506-515`) o una pieza entre dos nodos que ya une la red. `RoadPlanPieces.Partition` solo hace tiras de `set.Edges` (`RoadPlanPieces.cs:164-168`), y el `PlanJunctionSet` se construye con `graph.Edges` (`RoadPlanPieces.cs:119`): ninguna pieza con anillo se dibuja. Ejemplos: el cuadrado cerrado da `[S, S]` (una pieza, `min_ring` 1); tras la 066, la pajarita cerrada da `[S, X, X, S]`: X→X es `min_ring` 1 y S→X y X→S comparten el par (S, X), `min_ring` 2: **cero piezas**; la α abierta da `[S, X, X, E]` y pierde su lazo X→X.
- (b) tres cruces a 3-5 m se funden en una unión compuesta; si esa unión queda sin piezas (`Pieces == null`), `IsUnderOnePlatform` (`RoadPlanPieces.cs:263-264`) mira solo `_junctionOf` y quita igualmente las tiras interiores, y las exteriores acaban en escuadra (`CutAt` → null, `:362-367`): un hueco sin borde (distinto del de la 065, que deja borde sin relleno). Contradice CA-H038-4 y CA-H038-2/I9.
**Qué hace**:
1. `RoadPlanGraph` expone, aparte de `Edges`, las **piezas con anillo** (las de `min_ring` 1 y 2, con eje de 2 puntos o más) como `PlanEdge` para dibujar. `Edges` no cambia: las uniones y su geometría siguen sin ellas.
2. `RoadPlanPieces.Of(plan, …)` las pasa a `Partition`, que las dibuja con `AddStrip` (tiras y quiebros de su trazo) **sin que entren en ninguna unión**: no pasan por `PlanJunctionSet`, así que no son ramas de ningún nodo, `CutAt` no encuentra su rama y sus dos extremos salen **en escuadra** (como un `TooSharp`); y nunca cuentan como «bajo una plataforma» (`IsUnderOnePlatform` es falso para ellas, también para la de un nodo a sí mismo sin quiebros). Su `SegmentId` es provisional y no choca con los del plano: `CompoundJunction.ProvisionalId(Edges.Count + k)`.
3. `IsUnderOnePlatform` exige además que la unión tenga piezas (`Pieces is not null`): sin plataforma, las tiras interiores se dibujan.
**Decisión** `[PREGUNTA: aplicada la recomendada]`: el plano con anillo mínimo sigue siendo inconstruible (`min_ring` en rojo; la regla de los tres nodos, especificación de caminos `:78`, no cambia), pero se dibuja entero. Donde una pieza con anillo pisa otra pieza (el cruce de la pajarita, el nodo de cierre del cuadrado, el lazo de la α sobre la unión de X) **se acepta el solape**, por el mismo motivo que la 065: el plano ya es inconstruible. Por eso CA-H067-1 no aplica `AssertNoEdgesMeet` entre piezas cuando una de ellas es de anillo (desvío consciente del CA-1 del diagnóstico, que lo pedía entre todas).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); ADR-0016 D4. CA-H065-4 (el «ojo») remite a CA-H067-3.

## Criterios de aceptación
Entradas en mm, sección de 4000 de ancho, sin red. Tests sin Godot en `RoadPlanPiecesTests` (y la evaluación en `RoadPlanEvaluatorTests`). «Cubre el eje» = cada vértice del eje muestreado de cada pieza del plano y cada punto medio de sus cuerdas queda dentro (o en el borde) del contorno de alguna pieza de `RoadPlanPieces.Of`; «contorno simple» = `AssertNoEdgesMeet` de la 038 sobre cada contorno.
- [ ] CA-H067-1 (anillo de un nodo, `min_ring` 1): el cuadrado cerrado `(0,0)→(30000,0)→(30000,30000)→(0,30000)→(0,0)` da 4 tiras (una por lado, partida en los quiebros `(30000,0)`, `(30000,30000)` y `(0,30000)`) más los quiebros que dé `AddBend` en esas tres esquinas; las tiras cubren todo el eje; cada contorno es simple; los dos extremos en `(0,0)` son en escuadra. El evaluador da `min_ring` 1. Fallo inicial (aserción): 0 piezas.
- [ ] CA-H067-2 (la α abierta tras la 066, hallazgo M2): `(0,0)→(40000,20000)→(40000,0)→(0,20000)` con paradas `[S, X, X, E]`, `X = (20000,10000)`, da las tiras de S→X y X→E (de `Edges`, cortadas por la unión de X si tiene piezas) y las del lazo X→X (de anillo): 3 tiras, partidas en `(40000,20000)` y `(40000,0)`, con extremos en escuadra en X; en particular hay pieza que contiene `(40000,10000)`. Todo el eje cubierto; el evaluador da `min_ring` 1 (solo en X→X). Fallo inicial (aserción, con la 066 ya en la rama): ninguna pieza contiene `(40000,10000)`. Antes de la 066 pasa (una pieza S→E): por eso la cadena no se integra a medias.
- [ ] CA-H067-3 (unión compuesta sin piezas): tres rectas `(0,0)→(40000,0)`, `(18000,-20000)→(18000,20000)` y `(9000,-16000)→(30000,12000)` se cortan en A `(18000,0)`, B `(21000,0)` y C `(18000,-4000)` (triángulo de 3, 4 y 5 m, a menos de los 10 m de `min_junction_distance_by_width` para 4 m: una unión compuesta). Las 9 piezas del plano son W→A, A→B, B→E (la E-O), S→C, C→A, A→N (la N-S) y D→C, C→B, B→F (la diagonal); las tres del triángulo son A→B, C→A y C→B. Esperado: si la compuesta tiene piezas, sus plataformas más 6 tiras exteriores; si no las tiene (`Pieces == null`), las 9 tiras. En los dos casos, los puntos medios de los lados `(19500,0)`, `(18000,-2000)`, `(19500,-2000)` y el baricentro `(19000,-1333)` quedan dentro de alguna pieza, y todo el eje queda cubierto. Fallo inicial (no verificado: depende de que `Pieces` sea nulo): ninguna pieza contiene `(19500,-2000)`. Si sale verde al empezar, se anota en Evidencias y el fallo inicial lo dan CA-H067-1, 2 y 4; si la compuesta falla por `PlanOf`, se anota hallazgo para la geometría de uniones (otra historia).
- [ ] CA-H067-4 (anillo de dos nodos, `min_ring` 2, hallazgo M1): la pajarita cerrada `(0,0)→(40000,20000)→(40000,0)→(0,20000)→(0,0)` con paradas `[S, X, X, S]` (de la 066) da las tiras de sus tres piezas con anillo: S→X (1 tira, recta), X→X (3 tiras, partidas en `(40000,20000)` y `(40000,0)`) y X→S (2 tiras, partidas en `(0,20000)`): 6 tiras más los quiebros de `AddBend` en esas tres esquinas, todas con extremos en escuadra en S y en X; el eje entero cubierto; cada contorno simple. El evaluador da `min_ring` 1 en X→X y `min_ring` 2 en S→X y X→S. Fallo inicial (aserción): 0 piezas.
- [ ] CA-H067-5: los tests de 038/040/057/058 siguen en verde (las piezas sin anillo no cambian); hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).
- [ ] CA-H067-6 (captura, la revisa el usuario o el escenario automático de la 064 cuando su arnés no se quede en «Calculando…»): `complex_figure_eight`, `complex_loop_chords` y `complex_grid` dibujan todo lo trazado, sin huecos; el solape aceptado se ve como superposición, no como agujero. La rejilla completa de `complex_grid` (trazos ondulados con muchos quiebros) no tiene test de recuento: su caso mínimo es CA-H067-3.

## Archivos
Producción (2, recontados contra `main` al escribir la ficha):
- `src/Simulation/Roads/RoadPlanTopology.cs`: `RoadPlanGraph` expone las piezas con anillo para dibujar.
- `src/Simulation/Roads/RoadPlanPieces.cs`: `Of` las pasa a `Partition` (con un parámetro nuevo en el `Of` interno, vacío por defecto), `Partition` las dibuja con `AddStrip`, `IsUnderOnePlatform` las excluye y exige plataforma.
No hacen falta `RoadPlanJunctions.cs` ni `RoadPlanEvaluator.cs`: las piezas con anillo no pasan por `PlanJunctionSet` (`JunctionEdge` se construye sin cambiar su tipo), y el evaluador ya da `min_ring` para toda pieza con `_graph.Ring` (`RoadPlanEvaluator.cs:287`, `:307`). Si el dibujo del solape lo pide, `src/Presentation/Tools/PlanMarkModel.cs` (3 en total). Si la sesión ve que hace falta tocar `PlanJunctionSet`, sigue siendo ≤ 5; si salen más, para y lo dice.

## Fuera de alcance
El imán al propio plano (043: `ToolOptions.Magnet` no se lee en ningún sitio); el cruce consigo mismo (066); la tira que pasa cerca de sí misma (065); dar plataforma a la unión compuesta con anillo (geometría de uniones, otra historia si CA-H067-3 lo muestra); unir las piezas con anillo a las uniones (diseño nuevo de ADR-0016 D4).

## Dependencias
- Depende de: 066, en la **misma sesión y rama** (cadena 066 → 067; la rama se integra con las dos).
- La 065 va después y depende de esta (comparten `RoadPlanPieces.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
