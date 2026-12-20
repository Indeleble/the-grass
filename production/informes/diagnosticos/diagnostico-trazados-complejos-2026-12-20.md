# Diagnóstico: trazados complejos en la validación visual (2026-12-20)

Sesión r501-diagnostico-complex · solo lectura, sin compilar ni ejecutar · capturas y JSON de `%TEMP%\r498run1` (escenarios de `tests/visual/escenarios.jsonc` en `sesion/r498-caminos-064`), código de `main` (`0355adbb`).

## Antes de nada: la ejecución no terminó
`resumen.md`: **21 de 21 escenarios en TIMEOUT**, también los simples (`bend_030`…). Todas las capturas dicen «Calculando…», todas las piezas salen `Unknown` y ningún JSON trae motivo: **la evaluación nunca llegó** (con el juego en pausa, día 1 06:00). Por eso «sin motivo» en (1) es del arnés, no del juego. Además los JSON pueden ser de **otro corte** que la imagen: `complex_grid.json` da 12 piezas, que es justo el recuento del plano **sin la diagonal** (9 tiras + 3 uniones), mientras la imagen sí la dibuja. Lo de abajo se apoya en la imagen y en el código. **No verificado** por qué no responde el evaluador en pausa: es de la 064 (propuesta abajo).

## (1) `complex_figure_eight`: trazo cerrado que se cruza a sí mismo → 0 piezas
**Causa (dos defectos que se suman):**
1. **El cruce consigo mismo no se busca.** `SectionResolver.PlanCrossings` (`src/Simulation/Roads/RoadPlanTopology.cs:264-281`) solo recorre `_otherAxes`, que excluye el propio eje (`:131`). El trazo no tiene nodo en su cruce (≈(1000; 999,6) m). Aunque se buscara, `.DistinctBy(stop => stop.Stop.Identity)` (`:146`) borraría la segunda pasada por el mismo nodo.
2. **Lo que no es construible por anillo no se dibuja.** Cerrado sobre su inicio, inicio y fin tienen la misma identidad (`NewNode`, misma posición), así que la única pieza va de un nodo a sí mismo: `Ring` da `min_ring` (`:458-463`), y `Edges` excluye las piezas con anillo (`:418-419`). `RoadPlanPieces.Partition` solo hace tiras de `set.Edges` (`RoadPlanPieces.cs:164-168`): **cero piezas**, sin fallo de corte (no hay excepción, `PlanMarkModel.cs:261-273`). El evaluador sí da `min_ring` (No verificado en juego, por el TIMEOUT).

**Encaje:** la regla 1 (`docs/10-sistemas/logistica/caminos/especificacion.md:78`) pide 3 nodos en un anillo, así que el 8 **no es construible por diseño**; el defecto es que **desaparece**. Contradice **CA-H040-1** (cada parte del plano da sus piezas con su clase) y **CA-H038-2/I9** (la unión de las piezas es la de las bandas). El cruce propio es **caso no cubierto**: CA-H038-4 solo habla de «dos trazos que se cruzan»; la 057 trata la vuelta sobre sí mismo al construir, no el plano. Consecuencia más grave fuera del 8: un trazo **abierto** que se cruza (forma α) hoy es **una sola pieza construible**, sin nodo en el cruce, con un contorno no simple (cae en la 065).
**Entrada mínima (mm, ancho 4000, sin red):** un solo trazo `(0,0)→(40000,20000)→(40000,0)→(0,20000)→(0,0)` (pajarita cerrada; ángulos interiores ≈63°, sin `TooSharp`), cruce en `(20000,10000)`. Variante abierta α: `(0,0)→(40000,20000)→(40000,0)→(0,20000)`.
**Corrección mínima:** (a) en `PlanCrossings`, cruzar también el eje propio con cuerdas no contiguas (`j > i+1`, sin la pareja que comparte `axis[0]==axis[^1]` en uno cerrado), dando la parada en las dos cuerdas; y cambiar el `DistinctBy` global de `:146` por quitar solo **paradas consecutivas** iguales (las que salen dos veces de un cruce justo en un vértice). (b) Las piezas con anillo se dibujan: tira con extremos en escuadra (como un `TooSharp`), sin entrar en las uniones (`BranchesAt` ya ignora `From == To`, `RoadPlanJunctions.cs:247`).

## (2) `complex_loop_chords`: el lazo cerrado desaparece, quedan las cuerdas
**Causa:** la misma que (1).2. Los extremos de las cuerdas caen **dentro** del lazo a menos de su anchura sin cortarlo (calculado de los clics: `(952;985)` a ≈1,5 m del eje, `(980;1036)` ≈1,4 m, `(1048;1015)` ≈1,9 m, `(1025;965)` ≈0,4 m), así que el lazo no recibe ningún nodo de cruce: una sola pieza de su nodo a sí mismo → `min_ring` → fuera de `Edges` → sin tira. Las cuerdas sí se cruzan entre sí (X correcta en la imagen).
**Encaje:** mismo CA contradicho (CA-H040-1, I9). Que las cuerdas no se unan al lazo **no es defecto de esto**: no hay imán al propio plano (`ToolOptions.Magnet` no se lee en ningún sitio); es la **043** (CA-H043-1, «punto del propio plano»), bloqueada. Hoy esas puntas solapan el lazo y, si el lazo se dibujara, el evaluador debería dar `overlap` (No verificado).
**Entrada mínima (mm):** cuadrado cerrado `(0,0)→(30000,0)→(30000,30000)→(0,30000)→(0,0)`, ancho 4000. Hoy: `RoadPlanPieces.Of(...).Pieces` vacío. Esperado: tiras y quiebros que cubren el anillo, y `min_ring` en la evaluación.
**Corrección mínima:** la (1)(b).

## (3) `complex_grid`: hueco sin relleno donde se cruzan tres trazos
**Causa probable:** el trazo E-O de arriba, el N-S y la diagonal se cortan dos a dos en tres nodos a ≈4-6 m (≈(976,6;981,3), (981;982,6), (977;977,4), sin contar el redondeo), que se funden en una **unión compuesta** (`CompoundJunction.Groups`, `src/Simulation/Geometry/CompoundJunction.cs:242-268`). Si esa unión queda **sin piezas** (`Pieces == null`: `PlanOf` con `OverlapReason`, `:419-423`, o `CoversEveryNode` falso, `:331-334`), entonces:
- `AddJunction` no añade plataforma (`RoadPlanPieces.cs:219-222`);
- pero `IsUnderOnePlatform` (`:263-264`) mira solo `_junctionOf`, **no** si hay piezas, y **quita las tres tiras interiores** (el triángulo entre los nodos);
- y las tiras exteriores acaban en escuadra en su nodo (`CutAt` → null, `:364-367`).
El resultado es justo la imagen: un hueco **sin contorno** (la 065 deja contorno sin relleno; aquí no hay ni borde), con el E-O, el N-S y la diagonal cortados ahí. **No verificado** cuál de las dos causas deja `Pieces` nulo (un anillo de 3 nodos dentro de una unión compuesta no está en los tests de la 038: `lateral` tiene 2 nodos).
**Encaje:** contradice **CA-H038-4** (dos uniones a menos de `union_distancia_min_m` → un solo polígono) y **CA-H038-2/I9**. Caso no cubierto (anillo dentro de una compuesta) que rompe un invariante declarado.
**Entrada mínima (mm, ancho 4000):** tres trazos rectos `(0,0)→(40000,0)`, `(18000,-20000)→(18000,20000)`, `(9000,-16000)→(30000,12000)`: nodos en `(18000,0)`, `(21000,0)` y `(18000,-4000)` (triángulo 3-4-5 m).
**Corrección mínima:** `IsUnderOnePlatform` exige `start.Pieces is not null` (sin plataforma las tiras interiores se dibujan, como un X sin plataforma); el evaluador ya rechaza la unión con su causa. Que la compuesta con anillo **sí** tenga plataforma es diseño de la geometría de uniones (otra historia, solo si el test muestra que falla `PlanOf`).

## Lo que el usuario ve en su juego («no hace cruces», «uniones mal»)
- **No hace cruces:** con un trazo de varios tramos que se cruza a sí mismo no hay nodo — (1)(a). Entre trazos distintos el cruce sí se hace (`PlanCrossings`), pero solo si los ejes **se cortan**: una punta que acaba cerca sin llegar no se une (043).
- **Uniones mal:** cruces a pocos metros se funden; si la compuesta falla, hueco — (3). Si la unión sale con contorno sin relleno, es la 065. No verificado sin su captura.

## Historias propuestas (`Lista`; numeración a confirmar por la principal)
**066 — Un trazo que se cruza a sí mismo hace nodo** · Simulación · Lógica · S
- Archivos de producción (1): `src/Simulation/Roads/RoadPlanTopology.cs` (`PlanCrossings` y el filtro de `:146`).
- CA-1: la α abierta da 4 paradas `[S, X, X, E]` con `X=(20000,10000)` y el evaluador la rechaza con `min_ring` (el lazo X→X tiene un nodo). Aserción que falla hoy: 2 paradas.
- CA-2: un cruce de dos trazos justo en un vértice del eje sigue dando una sola parada (regresión de la deduplicación).
- CA-3: los tests de `RoadPlanEvaluator` y `RoadPlanPieces` siguen en verde; hash del día 1 sin cambios (`b8dd4e089ab7259d`).
**067 — Nada del plano desaparece del dibujo** · Simulación · Lógica + Visual · M
- Archivos de producción (2): `src/Simulation/Roads/RoadPlanTopology.cs` (`RoadPlanGraph` expone las piezas con anillo como aristas para dibujar, fuera de `Edges`), `src/Simulation/Roads/RoadPlanPieces.cs` (`Partition` las dibuja en escuadra; `IsUnderOnePlatform` exige plataforma).
- CA-1: el cuadrado cerrado y la pajarita dan tiras que cubren todo el eje (I9, `AssertNoEdgesMeet` entre piezas distintas) y `min_ring` en la evaluación. Falla hoy: 0 piezas.
- CA-2: el triángulo 3-4-5 da plataforma o, sin ella, las tiras interiores (ninguna zona del eje sin pieza). Falla hoy (No verificado: depende de que `Pieces` sea nulo; si no lo es, el test lo dice y se anota hallazgo para la geometría de uniones).
- CA-3: hash del día 1 sin cambios. CA-4 (captura, escenario de la 064): `complex_figure_eight`, `complex_loop_chords` y `complex_grid` sin huecos.
**Orden y dependencias:** 058 → 065 → 066 → 067, una sola sesión: 066 y 067 comparten `RoadPlanTopology.cs`; 067 y 065 comparten `RoadPlanPieces.cs`. La 066 podría ir en paralelo a la 058 (no comparte archivos), pero **antes** de la 065: si no, el 8 abierto lo atrapa la 065 como «se solapa consigo mismo» en vez de hacer nodo.

## Solape con la 065
- **No duplicar:** la tira que pasa **cerca** de sí misma sin cortarse (contorno no simple, corte de orejas silencioso) es solo de la 065. La 066 cubre el cruce **real** y lo convierte en nodo; la 067 cubre piezas que **faltan** (sin contorno), no contornos sin relleno.
- La 065 CA-H065-4 («ojo», unión de 3+ ramas sin plataforma) toca lo mismo que (3): si la 065 ve ese caso, que remita a la 067 CA-2 en lugar de arreglarlo.

## Para la 064 (arnés)
Antes de usar estas capturas como referencia: averiguar por qué 21/21 se quedan en «Calculando…» en pausa (la evaluación no llega; quizá solo avanza con el juego en marcha) y que el JSON se escriba del mismo corte que la imagen. No verificado.
