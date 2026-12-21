# Revisión previa: sesion/r566-069 (historia 069, unión de extremos)

> **Revisor**: r567-previa-069 (solo lectura, Opus) · **Fecha**: 2026-12-21 · **Diff**: `main...sesion/r566-069` (4 commits, `ab12f8de..a5bdff57`)

## Filtro sin modelo
- Premisas: las líneas añadidas en `src/` no contienen Godot, `DateTime`, `Random`, `GetHashCode`, `double`, `float` ni `Math.` (grep del diff; `comprobar-premisas.ps1` lee el árbol de `main`, no la rama).
- Batería: último registro `baterias/2026-12-19-bateria-b.md` (PASS, anterior a la rama). Rápidas y `Roads` en verde según la ficha; no se repiten (sesión sin `dotnet`).
- `comprobar-deuda.ps1 -Rama sesion/r566-069`: EXACTA TD-467 (reutilización por trozo entero): no la toca ni la empeora. Las CARPETA de `Roads` no se disparan.
- TDD: `test` (`ab12f8de`, `6832c21b`) antes del `feat` (`6756c393`). El fallo inicial se ve en las aserciones (12 fallos con «Expected/Actual»).

## Comprobado sin hallazgo
- Umbral `4·d² ≤ (w₁+w₂)²` en `Int128` (`RoadPlanEndJoins.cs:58-63`), con el ancho guardado del tramo (`road.Section.WidthMm`) y el del trazo. La igualdad une. Hay frontera en los dos lados: red 1749/1750/1751 mm (2 m + 1,5 m) y plano 1500/1501 mm.
- CA-H069-1, -2 (los dos órdenes), -2b (oblicuo), -3 (red, plano recto y arco de 3 m) y -4 tienen su test. Hay test de ángulo rasante → `junction_angle`, sin `overlap`.
- Simetría: las uniones del plano se reúnen antes de resolver ninguna sección (`RoadPlanTopology.cs:57-61`), en orden de sección. El pie es el mismo valor `Mm2` en los dos ejes y `IsAJoinedEnd` es simétrica (`IsBetween`). El empate lo gana el primero, en el orden estable de la red o del plano.
- «Cruce cerca del extremo = el extremo»: `IsAJoinedEnd` para el plano y `IsTheEnd` para la red, con test `complex_branch` (red, plano recto y plano en arco).
- Tests antiguos: **CA-05c** pasa el trazo más allá de los dos extremos del camino. Sigue probando la frontera del solape de un paralelo que no toca, como pide la regla 11 enmendada y CU-21 fila 6. **CA-18** sigue siendo un solape sin nodos comunes: el nodo del camino queda a 2,1 m del eje (más que la separación), con las superficies solapadas (2,1 < 2,25) y `[overlap]` como único motivo. No se debilitaron. Para CA-H061-5, ver m2.
- Huella: el cambio afecta a `BuildRoad`/`MoveNode` y la ficha lo declara. No hay registros de órdenes con caminos en `data/` ni en `tests/` (grep de `build_road|BuildRoad` en json/jsonc/log/txt: nada).
- Hash del día 1: la ficha anota `b8dd4e089ab7259d` sin cambios con SimCli Release. No lo he repetido; es coherente, porque el cambio solo actúa al evaluar o construir planos.
- Sin números de diseño: separación y anchos salen de `data/` y de lo guardado.

## Hallazgos
**M1 (medio): la regla de cuerda única no mira la forma del camino tocado.** `RoadPlanTopology.cs:264-265` (`IsNotTheRoadOfTheStart`), usada en `:238` y `:247`. Escenario: en la red hay un tramo en arco (por ejemplo (0;0)→(40;0) con flecha de 10 m). Un trazo recto de una sola cuerda va de un punto a 1 m del arco, cerca de x=10, a otro a 1 m, cerca de x=30: un atajo entre dos puntos del mismo tramo, con los pies a más de 2 m de sus nodos. El inicio se une. El final no se une porque el camino es el del inicio, y queda como `NewNode` en su posición cruda, dentro de la superficie. Previsiblemente da `overlap`, justo lo que la regla 11 suprime («todo extremo que hoy daría overlap da una unión»). Lo mismo pasa con un tramo del plano en arco y con el inicio anclado por el imán (`:151`). La regla solo es correcta si el camino es recto entre los dos pies: el trazo quedaría encima. Arreglo propuesto: aplicarla solo si los dos pies caen en la misma cuerda recta del eje tocado (o si el segmento entre los pies está sobre ese eje). Test con un arco antes del arreglo.

**m1 (menor): faltan tests de dos decisiones aplicadas.** `RoadPlanEndJoinTests.cs`.
- Decisión 2 (red antes que plano, el más cercano y el primero en el empate): ningún caso con un extremo que toque a la vez un camino de la red y uno del plano, ni dos del plano a igual distancia.
- Pie a < 2 m del extremo de un tramo **del plano** (`RoadPlanTopology.cs:249-253`): no hay ninguna prueba de que `separacion_nodos` lo rechace; solo se prueba el caso de la red.
Las dos son reglas de decisión discreta y no tienen ningún test que las fije.

**m2 (menor): CA-H061-5 cambia de motivo.** `BuildRoadTests.cs:442-455`. La ficha 061 (CA-H061-5, línea 36) sigue diciendo «dan `overlap`», y ahora dos tramos del plano colineales y solapados dan `min_ring`. Sigue sin ser construible (CU-20 se cumple), pero el jugador vería «anillo mínimo» para dos tramos uno encima del otro, un motivo que no describe lo que ve. Cerrar: anotarlo en la ficha 069 (decisión 7) y pedir a la principal que actualice la 061. Otra opción, si el usuario lo prefiere: que la unión de extremos no se aplique entre dos tramos del plano colineales, para que vuelva `overlap`.

**m3 (menor): tamaño y orden oculto de `SectionResolver`.** `RoadPlanTopology.cs:114-520`: 407 líneas (antes 327) y 18 campos. El constructor tiene efectos que dependen del orden: `_roadOfTheStart` (`:151-152`) lee `_planJoins[0]` entre las dos llamadas a `ResolveEnd`, que la rellenan. Se vería al invertir el orden de las dos líneas. No es un defecto hoy. Cerrar: anotar una deuda EXACTA (archivo `RoadPlanTopology.cs`, disparador: la próxima historia que lo toque) o partir el resolutor en un commit `refactor` aparte.

## Decisiones para el usuario (no son hallazgos; quedan en la ficha)
1. **Pie a < 2 m de un nodo.** El código sigue CU-21 fila 4 (`pruebas.md:378`, «No construible: `separacion_nodos`») y la letra de la regla 11 (`especificacion.md:253`, «manda la regla anterior»: la viñeta anterior, extremo cerca de un nodo sin imán → `separacion_nodos`). No sigue la ficha («o en su nodo»).
   - La nota de ADR-0016 del 2026-12-21 (`adr-0016…:348`) dice «se aplica la regla de ese nodo», que admite las dos lecturas. D10 original incluye en el enganche del dominio la «unión cerca del extremo de un tramo» (caminos, regla 1: unir al nodo).
   - Hay incoherencia. Con el extremo exactamente en el eje (`:222`) o con el imán, se une al nodo y queda ajustado. A 1 mm del eje se rechaza. Además, la viñeta «anterior» habla del **extremo** cerca del nodo, y aquí solo lo está el pie (el extremo está a 2,36 m en el test).
   - Recomendación: unir al nodo, como con d = 0 y con el imán. Exige cambiar en modo admin CU-21 fila 4 y la frase de la regla 11. Si el usuario prefiere el rechazo, basta con aclarar la regla 11 («el pie», no «el extremo»).
2. **Red antes que plano.** Es razonable y coherente con el imán. Le falta su test (m1).
3. **Tramo recto con los dos extremos en el mismo camino → solo se une el inicio.** Es correcto en un camino recto. En un camino curvo da M1.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
