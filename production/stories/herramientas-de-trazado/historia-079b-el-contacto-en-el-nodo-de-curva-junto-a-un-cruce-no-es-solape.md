# Historia 079b: El contacto en el nodo de curva junto a un cruce no es solape

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (r691, 2026-12-23: la regla de la ficha no basta para CA-1 a 2 m ni CA-1b, y la unión en X tampoco cabe; ver «Bloqueo» en Evidencias. Decide la principal con el usuario). La excepción a la regla 11 está en la especificación desde `25ba069d`. Diseñada por r624 el 2026-12-22: sustituye a la 079b-1 y la 079b-2 por decisión del usuario del 2026-12-22 («la alternativa simple»).
> **Rama**: sesion/r691-079b
> **Capa**: Núcleo (evaluación del plano)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23

## Contexto
**Origen**: CA-H079-7c. Con los tramos partidos (079), un trazo que cruza otro camino en X y tiene un nodo de curva N poco después queda así: el tramo P de X a N comparte X con la rama cruzada B, pero el tramo A que sale de N no comparte nodo con B, y `Touch` (`RoadPlanEvaluator.cs:469-476`, usado en `:364` con la red y en `:381` con el plano) da `overlap` si N queda a menos de la semisuma de anchos del eje de B. Con el camino de tierra (1,5 m): a 2 m de X, en cruces de menos de unos 48° (asin(1,5/2) ≈ 48,6°). Antes de la 079, P y A eran un solo tramo que compartía X con B y ese contacto no se miraba.
**Decisión del usuario (2026-12-22):** el nodo generado se mantiene; la simulación no cuenta como solape ese contacto. Si N queda a menos de `s` de X sigue siendo `node_spacing` (`NodeSpacing`, `RoadPlanEvaluator.cs:329-343`, no cambia), como junto a un nodo construido (CA-H079-7).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:251`); necesita la excepción que propone el informe de r624.
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva») y D8.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Regla (qué contacto se exime)
Sean A y B dos piezas que hoy se comparan con `Touch` (no comparten extremo: `:363` con la red, `:378` con el plano). El contacto entre ellas **no es solape** solo si se cumplen las tres condiciones, en cualquiera de los dos órdenes (A, B) o (B, A):
1. **Nodo de curva sin ancla.** Un extremo N de A es nodo de curva (`_set.IsCurveNode(Normal(N))`, el mismo de `IsJoinedByACurveNode`, `:417-422`) y A está unida en N a una pieza P (la anterior o la siguiente en `_pieces`, con `IsJoinedByACurveNode`).
2. **Solo ese nodo y el cruce.** El otro extremo X de P es un extremo de B, o bien (solo en el plano) B está unida por un nodo de curva N′ a una pieza P′ del plano cuyo otro extremo es X (la condición 1 aplicada a B; las dos ramas del cruce redondeadas, como en el lazo de CU-11). En el plano, «X es extremo» es `Normal(X)` igual a `Normal` de un extremo de la pieza; con la red, `Shares(X, B)` (`:461-466`: X es `OnSection` de B o un nodo construido de B). X puede ser un cruce (P pasa por B) o una T (el trazo **nace** en B en X y se redondea poco después): las dos se eximen, como antes de la 079, cuando el tramo entero compartía X. Si entre X y A hay dos nodos de curva (P no llega a X), no se exime nada; lo mismo en el lado de B.
3. **Solo el contacto en N (y en N′).** De las pruebas de `Touch`, se quitan solo las que tocan en N: el vértice N de A contra el eje de B, y los vértices de B cuyo punto más cercano en A es el vértice extremo N de A (`RoadPlanTopology.ClosestOn(A, v).Position` igual a `Piece(A).Span[0]` o `Span[^1]`, el que corresponde a N; igualdad exacta en mm enteros, comparada con el vértice de la pieza y no con la posición del `RoadStop`, para que no dependa de cómo se normaliza el nodo). En el caso simétrico se quitan además, con la misma regla, las que tocan en N′ (el vértice N′ de B contra el eje de A y los vértices de A cuyo punto más cercano en B es el vértice extremo N′). Las demás pruebas (los otros vértices de A contra B y los de B cuyo punto más cercano está dentro de A) se hacen igual, con la misma desigualdad `4·d² ≤ (w + w')²`, frontera incluida.

Por qué no abre solapes reales: lo eximido es la banda de A en su extremo N, que está dentro de la de P, y P ya comparte X con B (como antes de la 079 el tramo entero). Si la curva de A vuelve hacia B, lo hace en otros vértices, que se siguen mirando. En el caso simétrico, lo eximido en N está dentro de la banda de P y lo eximido en N′ dentro de la de P′, y P y P′ comparten X (antes de la 079, los dos tramos enteros compartían X y no se comparaban); además, el contacto de N con el interior de B se sigue mirando al comparar P con B (pareja que entra por la condición 2 simple, con N′ como único extremo eximido), y el de N′ con el interior de A al comparar P′ con A. No cambian `NodeSpacing`, `Ring` ni `RunOverlaps`. Todo en enteros: igualdades de `RoadStop` normalizados y de `Mm2`, y la desigualdad de `Touch`.

## Criterios de aceptación
Camino de tierra (1,5 m, `s` = 2 m de `data/`; los tests leen los valores, no los escriben). Planos escritos a mano y ya partidos como los parte la 079 (un tramo por par de nodos), así que esta historia no depende de ella. Salvo donde se dice, el redondeo gira hacia el lado contrario de B, para que el punto de A más cercano a B sea N.
- [ ] CA-H079b-1 (a favor, 35°, cruce con el propio plano, el lazo de CU-11): N a 2 m de X (2 m · sen 35° ≈ 1,15 m, toca) → **Construible**, sin `overlap`, `node_spacing` ni `min_ring`. A 2,6 m (≈ 1,49 m, toca): Construible. La T: el trazo **nace** en B en X (clic sobre B), sale a 35° y se redondea con N a 2 m de X → Construible. Test antes que la implementación (aserción que falla hoy: `overlap`).
- [ ] CA-H079b-1b (a favor, las dos ramas redondeadas, en el plano): dos ramas del plano de 4 m (el `max_width_m` del camino de tierra en `data/`) que se cruzan en X a 90°, cada una con su nodo de curva a 2,5 m de X (N y N′, |N N′| ≈ 3,54 m ≥ `s`; A toca B′ en N–N′, d ≈ 3,54 ≤ 4) → **Construible**, sin `overlap` ni `node_spacing`. El mismo con 1,5 m a 35° y N, N′ a 2 m → no `overlap` (puede dar `node_spacing` entre N y N′: el test comprueba solo que `overlap` no está).
- [ ] CA-H079b-2 (a favor, 90°): N a 2 m de X → Construible (hoy ya lo es: 2 m > 0,75 m; protege que la regla no cambia este caso). N a `s − 1` mm de X → `node_spacing` y no `overlap` (decisión del usuario: sigue siendo `node_spacing`). El mismo a 35° y `s − 1` mm: `node_spacing`.
- [ ] CA-H079b-3 (a favor, camino construido): el caso de 35° y 2 m con X sobre un camino construido R a más de `s` de sus nodos → Construible; al construirlo, R se parte en X y la red tiene nodo en N (el nodo de curva se mantiene).
- [ ] CA-H079b-4 (en contra, la curva vuelve hacia B): a 35°, N a 2,7 m de X (≈ 1,55 m, no toca en N) y el redondeo gira **hacia** B hasta que un vértice interior de A queda a 1 m del eje de B → `overlap`. Y el mismo con N a 2 m (N toca, eximido; el vértice interior también toca) → `overlap`: la exención no alcanza a otros vértices.
- [ ] CA-H079b-4b (en contra, caso simétrico): el plano de CA-1b (4 m, 90°, N y N′ a 2,5 m) con el redondeo de B′ girando **hacia** A hasta que un vértice interior de B′ queda a 1 m del eje de A → `overlap`. Y el de CA-1b con B′ unida a X por dos nodos de curva (X → N′1 → N′2, B′ sale de N′2) → `overlap`.
- [ ] CA-H079b-5 (en contra, otro camino): A toca en N a un camino C (del plano o construido) que no tiene extremo en X (pasa al lado sin cruzarse con P) → `overlap`. Y A toca en N a una rama de un cruce X' que no es el extremo de P → `overlap`.
- [ ] CA-H079b-6 (en contra, no es nodo de curva o hay dos): (a) N con ancla (clic anclado, CA-H079-2) o en esquina (giro no suave, no es `IsCurveNode`) → `overlap` como hoy; (b) X → N1 → N2 con dos nodos de curva y A saliendo de N2, que toca B en N2 → `overlap`.
- [ ] CA-H079b-7 (simétrico y determinista): evaluar el mismo plano (el de CA-1 y el simétrico de CA-1b) con el orden de sus secciones invertido (B antes que A) da la misma clase y los mismos motivos; dos evaluaciones dan lo mismo.

## Archivos
Producción: 2 (a contar por la sesión de desarrollo contra `main` antes de empezar; ≤ 5).
- src/Simulation/Roads/RoadPlanEvaluator.cs (`Overlaps`, `:356-368`, y `PlanOverlaps`, `:371-384`, llaman a la prueba con la exención; ya pasa de 300 líneas, así que la lógica nueva no va aquí)
- src/Simulation/Roads/CurveNodeContact.cs (nuevo, `internal static`: `Touch` con el extremo eximido; la condición 3)

Tests: `tests/Simulation.Tests/Roads/CurveNodeBesideACrossingTests.cs` (nuevo).

## Qué cambia en el hash, la huella, los vectores y el soak
- Hash y guardado: nada; solo cambia la clase de planos que hoy salen `overlap` (con la 079 en la rama, esos planos llegan a construirse).
- Huella de `BuildRoad`: mismo formato y mismo contenido; puede cambiar el resultado de la consulta para esos planos.
- Soak: el hash del día 1 12:00 no cambia (`b8dd4e089ab7259d`; SimCli no construye caminos).

## Fuera de alcance
Quitar o mover el nodo generado (decidido que se mantiene); `node_spacing` junto al cruce (se mantiene, como CA-H079-7); el ensamblador y la herramienta (no cambian); los cruces de menos de `junction_narrow_min_angle_deg` (siguen con su motivo).
- **El caso simétrico con un camino construido** (decisión aplicada en r624, `[PREGUNTA: aplicada la recomendada, simetría solo en el plano]`): si la rama cruzada es un camino **construido** que ya tiene un nodo de curva N′ junto a X (construido tras la 079 y la 079b, CA-H079b-3), X cae en la sección construida P′ y no en B′, y la exención no se aplica: no se ha comprobado que `IsCurveNode` reconozca los nodos construidos (`_curveCuts` se calcula para el plano, `RoadPlanJunctions.cs:157-158`). **Consecuencia:** cruzar cerca de un camino construido redondeado junto al punto de cruce, con anchos que se toquen en N–N′, da `overlap` donde antes de la 079 era Construible; con tierra de 1,5 m lo tapa casi siempre `node_spacing`. **Deuda propuesta** (la anota la principal): «Exención simétrica con la red: la 079b solo exime N′ en el plano» · archivos `src/Simulation/Roads/CurveNodeContact.cs`, `src/Simulation/Roads/RoadPlanEvaluator.cs` · disparador: un plano Construible antes de la 079 que da `overlap` junto a un camino construido redondeado, o el primer tipo de camino de más de 1,5 m en uso · esfuerzo S.

## Dependencias
- Depende de: 078 (integrada: `IsCurveNode`, `IsJoinedByACurveNode`) y de la excepción en la regla 11 (la escribe la principal). No depende de la 079: va **antes**, en su propia rama.
- Desbloquea: 079 (CA-H079-7c espera «Construible» con ella integrada).
- **Criterio de núcleo:** la principal decide si estos criterios pasan por `qa-tester` antes de repartirla (regla de especialistas de `sesiones.md`).

## Evidencias
**Fallo inicial** (r691, 2026-12-23, `CurveNodeContact.Touch` como firma con `NotImplementedException` y el evaluador sin tocar):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CurveNodeBesideACrossingTests" -m:1`
```
Con error NodeOfACurveBesideACrossing_At35Degrees_HasNoContactOverlap(tee: False, beyondTwoMetresMm: 0)
   NotBuildable: overlap(0), NotBuildable: overlap(0;0), NotBuildable: overlap(0), Buildable:
Con error BothBranchesRounded_AtRightAngles_HasNoContactOverlap
   NotBuildable: overlap(0), NotBuildable: overlap(0), Buildable: , NotBuildable: overlap(0), NotBuildable: overlap(0), Buildable:
Con error NodeOfACurve_UnderTheSpacing_IsNodeSpacingAndNotAContactOverlap(degrees: 35, underMm: 3)
   NotBuildable: node_spacing(1996) overlap(0), ...
Con error CurveNodeContact_LeavesOutOnlyTheEndVertex
   System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error: 11, Superado: 10, Omitido: 1, Total: 22
```
La aserción que falla es `AssertNoContactOverlap`: hay `overlap` de contacto (un parámetro, `Touch`). También fallan así los otros dos de CA-1, el de CA-1b a 35°, el de CA-3 y el de CA-7.

**Hallazgo al escribir los tests (bloquea «Construible»):** el código `overlap` sale de dos sitios: el contacto de dos bandas (`Touch`, un parámetro: 0 o la sección de la red) y la plataforma de una unión que no cabe en sus ramas (`JunctionBuilder`/`CompoundJunction`, `overlap(0;0)`). Medido el 2026-12-23 con el camino de tierra: la unión en X no cabe cuando N está más cerca que su esquina, porque la rama X→N acaba en N (antes de la 079 seguía por la curva). A 90° y 1,5 m cabe desde N a 2,8 m; a 35°, desde 6 m; a 90° con 4 m y N a 2,5 m, no. Así que ningún plano de CA-1, CA-1b, CA-2 (90° a 2 m, que la historia daba por «hoy ya lo es») ni CA-3 es Construible solo con esta regla. Las uniones y el ensamblador están en «Fuera de alcance»: los tests de esta historia comprueban que no queda `overlap` de contacto, y `PlansOfThisStory_AreBuildable` (omitido, con el motivo) guarda el «Construible» para la historia que deje seguir la rama de la unión más allá de un nodo de curva. `[PREGUNTA: aplicada la recomendada]` Decide la principal.

**Tras implementar la regla tal como la escribe la ficha** (`120ea32a`: `CurveNodeContact.Touch` quita el vértice N y los vértices cuyo punto más cercano es N; `CurveNodeEnds` aplica las condiciones 1 y 2, también la simétrica):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation.Tests.Roads&Category!=Slow" -m:1` → 847 pasan, 6 fallan, 2 omitidos. Los 6 son de esta historia; nada más del módulo se rompe.
- Pasan: las tres pruebas de ejes (condición 3, frontera incluida), CA-1 a 2,6 m, CA-2 (90° a 2 m; bajo `s`, a 90°), CA-3 (sin `overlap` con R construido), CA-4, CA-4b, CA-5, CA-6 (esquina y dos nodos).
- Fallan con `overlap(0)` de contacto: CA-1 a 2 m (cruce y T), CA-1b (4 m a 90° y 1,5 m a 35°), CA-2 a 35° bajo `s` y CA-7 (los mismos planos).

**Bloqueo (dos causas, ninguna dentro de la historia):**
1. **La regla 3 exime demasiado poco.** A 35° con N a 2 m, N está a 1,15 m del eje de B y el arco de A se aleja despacio: sus primeros vértices tras N siguen a menos de 1,5 m de B, y la ficha manda mirarlos («las demás pruebas se hacen igual»). Lo mismo en CA-1b, con 4 m. El «por qué no abre solapes reales» de la ficha supone que solo N toca. A 2,6 m ya pasa.
2. **La unión en X no cabe** (`overlap(0;0)`, el de `JunctionBuilder`): la rama X→N acaba en N, y antes de la 079 seguía por la curva. Medido: a 90° con 1,5 m cabe desde N a 2,8 m; a 35°, desde 6 m; con 4 m a 90° y N a 2,5 m, no. Así que con el camino de tierra la exención no cambia la clase de ningún plano: donde quita el contacto, la unión lo rechaza igual. CA-2 a 90° y 2 m, que la ficha daba por «hoy ya lo es», hoy da `overlap(0;0)`.

**Propuesta para la principal** `[PREGUNTA: aplicada la recomendada, parar aquí]`: el problema es de la unión, no del contacto. Opciones: (a) que la rama de la unión siga por el nodo de curva hasta donde llegue la plataforma (toca `RoadPlanJunctions.cs` y el ensamblador; la plataforma cubriría también el contacto en N, y esta exención sobraría); (b) que `StrokeNodes` no ponga el nodo de curva dentro del alcance de la plataforma de un cruce (contradice «el nodo generado se mantiene», decisión del usuario del 2026-12-22); (c) ampliar la regla 3 a los vértices de A que están dentro de la banda de P (sigue chocando con la unión). Recomendada: (a). Esta rama no se integra así: tiene 6 tests en rojo a propósito.

**Decisiones propias:** el `overlap` de contacto se distingue del de la unión por el número de parámetros (1 frente a 2); «2 m» es `s` + 3 mm y «`s` − 1» a 35° es `s` − 3 mm, por el redondeo; CA-4 vuelve hacia B en el arco siguiente (con radio mínimo 3 m un solo arco desde N no vuelve a 1 m sin cruzar B) y el vértice interior se prueba sobre los ejes; CA-4b igual, y en el plano solo la variante de dos nodos; CA-6a sin la variante anclada (un nodo construido a 1,15 m de B une B a él, `joined_node`); CA-5 con N a 3 m y 90°, donde la unión cabe, y C pasando a 1,25 m con sus extremos lejos de todo eje (un extremo cerca de otro eje se une como T).

**Sin hacer por el bloqueo:** batería rápida de la solución, soak y revisión de código (no hay nada que integrar).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No toca el hash: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
