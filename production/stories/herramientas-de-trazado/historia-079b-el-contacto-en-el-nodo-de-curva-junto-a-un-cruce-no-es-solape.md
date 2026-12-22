# Historia 079b: El contacto en el nodo de curva junto a un cruce no es solape

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista, pendiente de que la principal añada la excepción a la regla 11 (texto propuesto en el informe de r624) antes de repartirla. Diseñada por r624 el 2026-12-22: sustituye a la 079b-1 y la 079b-2 por decisión del usuario del 2026-12-22 («la alternativa simple»).
> **Capa**: Núcleo (evaluación del plano)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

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
2. **Solo ese nodo y el cruce.** El otro extremo X de P es un extremo de B: en el plano, `Normal(X)` es igual a `Normal` de uno de los dos extremos de B; con la red, `Shares(X, B)` (`:461-466`: X es `OnSection` de B o un nodo construido de B). Si entre X y A hay dos nodos de curva (P no llega a X), no se exime nada.
3. **Solo el contacto en N.** De las pruebas de `Touch`, se quitan solo las que tocan en N: el vértice N de A contra el eje de B, y los vértices de B cuyo punto más cercano en A es N (`RoadPlanTopology.ClosestOn(A, v).Position == N`, igualdad exacta en mm enteros). Las demás pruebas (los otros vértices de A contra B y los de B cuyo punto más cercano está dentro de A) se hacen igual, con la misma desigualdad `4·d² ≤ (w + w')²`, frontera incluida.

Por qué no abre solapes reales: lo eximido es la banda de A en su extremo N, que está dentro de la de P, y P ya comparte X con B (como antes de la 079 el tramo entero). Si la curva de A vuelve hacia B, lo hace en otros vértices, que se siguen mirando. No cambian `NodeSpacing`, `Ring` ni `RunOverlaps`. Todo en enteros: igualdades de `RoadStop` normalizados y de `Mm2`, y la desigualdad de `Touch`.

## Criterios de aceptación
Camino de tierra (1,5 m, `s` = 2 m de `data/`; los tests leen los valores, no los escriben). Planos escritos a mano y ya partidos como los parte la 079 (un tramo por par de nodos), así que esta historia no depende de ella. Salvo donde se dice, el redondeo gira hacia el lado contrario de B, para que el punto de A más cercano a B sea N.
- [ ] CA-H079b-1 (a favor, 35°, cruce con el propio plano, el lazo de CU-11): N a 2 m de X (2 m · sen 35° ≈ 1,15 m, toca) → **Construible**, sin `overlap`, `node_spacing` ni `min_ring`. A 2,6 m (≈ 1,49 m, toca): Construible. Test antes que la implementación (aserción que falla hoy: `overlap`).
- [ ] CA-H079b-2 (a favor, 90°): N a 2 m de X → Construible (hoy ya lo es: 2 m > 0,75 m; protege que la regla no cambia este caso). N a `s − 1` mm de X → `node_spacing` y no `overlap` (decisión del usuario: sigue siendo `node_spacing`). El mismo a 35° y `s − 1` mm: `node_spacing`.
- [ ] CA-H079b-3 (a favor, camino construido): el caso de 35° y 2 m con X sobre un camino construido R a más de `s` de sus nodos → Construible; al construirlo, R se parte en X y la red tiene nodo en N (el nodo de curva se mantiene).
- [ ] CA-H079b-4 (en contra, la curva vuelve hacia B): a 35°, N a 2,7 m de X (≈ 1,55 m, no toca en N) y el redondeo gira **hacia** B hasta que un vértice interior de A queda a 1 m del eje de B → `overlap`. Y el mismo con N a 2 m (N toca, eximido; el vértice interior también toca) → `overlap`: la exención no alcanza a otros vértices.
- [ ] CA-H079b-5 (en contra, otro camino): A toca en N a un camino C (del plano o construido) que no tiene extremo en X (pasa al lado sin cruzarse con P) → `overlap`. Y A toca en N a una rama de un cruce X' que no es el extremo de P → `overlap`.
- [ ] CA-H079b-6 (en contra, no es nodo de curva o hay dos): (a) N con ancla (clic anclado, CA-H079-2) o en esquina (giro no suave, no es `IsCurveNode`) → `overlap` como hoy; (b) X → N1 → N2 con dos nodos de curva y A saliendo de N2, que toca B en N2 → `overlap`.
- [ ] CA-H079b-7 (simétrico y determinista): evaluar el mismo plano con el orden de sus secciones invertido (B antes que A) da la misma clase y los mismos motivos; dos evaluaciones dan lo mismo.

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

## Dependencias
- Depende de: 078 (integrada: `IsCurveNode`, `IsJoinedByACurveNode`) y de la excepción en la regla 11 (la escribe la principal). No depende de la 079: va **antes**, en su propia rama.
- Desbloquea: 079 (CA-H079-7c espera «Construible» con ella integrada).
- **Criterio de núcleo:** la principal decide si estos criterios pasan por `qa-tester` antes de repartirla (regla de especialistas de `sesiones.md`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No toca el hash: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
