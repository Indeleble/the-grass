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

## Repaso de los arreglos (2026-12-21, `a5bdff57..d221a301`, 5 commits; solo lo cambiado, sin `dotnet`)
- **m3, cerrado.** `b5195da2` es `refactor` puro. Lo he comprobado con `git diff --color-moved`: aparte de lo movido, solo cambian el acceso a los campos (`_section.X`) y `PassedNodes`, que pierde dos parámetros que no usaba. La rama de red de `TouchedEnd` pasa a llamar a `OnSectionOrNode`, y da el mismo `OnSection` con `HeightAt`, porque antes ya se había descartado el caso cerca de un nodo. El orden oculto desaparece: cada extremo devuelve su `Touch` y su unión, y el final recibe el contacto del inicio como argumento (`SectionEnds.cs:94-99`). Tamaños: 293 y 218 líneas.
- **Decisión 1, cerrada en la red.** `OnTheNetwork` (`SectionEnds.cs:152-157`) usa el mismo `OnSectionOrNode` que el extremo en el eje y que el imán: el nodo más cercano, y en el empate el de inicio, todo en enteros (determinista). El imán (`AnchorKind.Segment`) y CA-05b (`ClosestOn == 0`) siguen por el camino de antes. El test usa 1,4 m, 1 mm y 0, y con los tres comprueba el mismo `ExistingNode`, `IsJoinedNearby` y `Adjusted`. El fallo inicial es de aserción.
- **M1, cerrado.** `IsAlongTheStart` (`SectionEnds.cs:186-188`) solo deja sin unir el final si los dos pies comparten una cuerda del eje muestreado. Un camino recto (2 vértices) sigue como antes. En un arco, los pies caen en cuerdas distintas y se unen los dos. Además el contacto se registra también cuando el inicio cae en el nodo, así que la regla ya no depende de lo cerca que quede el pie de ese nodo. Hay test de red y de plano: el fallo inicial (`7ac029f1`) es de aserción («el final queda crudo») y `f65193b6` añade `min_ring` antes del `feat`. `min_ring` es correcto: el atajo une dos veces los mismos dos nodos.
- **m1, cerrado.** Red antes que plano (con el plano más cerca), empate entre dos tramos del plano en los dos órdenes, y pie cerca del extremo de un tramo del plano (identidad compartida, sin `overlap` ni `node_spacing`).
- **m2, cerrado.** Las fichas 061 y 069 anotan `min_ring` con su motivo. Es razonable: los dos tramos comparten sus dos nodos, así que el texto de `overlap` sería falso. El texto que ve el jugador es una pregunta de la principal al usuario, no un hallazgo.
- **Tests antiguos.** Solo cambia `..._IsNotBuildableByTheSpacing`, por decisión del usuario, y el que lo sustituye es más estricto: tres distancias y la clase `Adjusted`. `RoadTestWorld.Axis` muestrea como la red (`SampleAxis`). Para los tramos rectos da el mismo eje y es más fiel, y el arco opcional no afecta a los demás tests.

**m4 (menor, abierto): el pie cerca del extremo de un tramo del plano usa el punto dibujado de ese extremo, no su parada resuelta.** `SectionEnds.cs:178-180` (`EndOf`), llamado en `:170`. `EndOf` solo trata bien un extremo anclado a un nodo. Si ese extremo del otro tramo se resolvió de otra forma, `EndOf` da `NewNode` en la posición dibujada y la identidad no coincide. Pasa en tres casos: (a) anclado a un tramo de la red con el imán, que resuelve a `OnSection`; (b) exactamente en un eje de la red; (c) tocando un camino de la red, porque se mueve al pie.
- Escenario (a): red S de 1,5 m (`Path`) de (100;100) a (140;100). Plano A de (110;100), con el imán sobre S, a (110;120). Plano B termina en (110,5; 101,8): está a 1,8 m del eje de S, sin tocarlo (umbral 1,5 m), y toca A con el pie (110; 101,8), a 1,8 m del inicio de A.
- Resultado: B termina en `(NewNode, 0, (110;100))` y A empieza en `(OnSection, S, (110;100))`. `NodeSpacing` (`RoadPlanEvaluator.cs:318-331`) compara identidades distintas a 0 m y da `separacion_nodos` 0 m: no construible.
- Es un rechazo seguro, sin red corrupta, y no es peor que antes del arreglo. Pero incumple la decisión 1 del usuario («se une a ese nodo»), y el motivo en pantalla («0 m») no se entiende.
- En el caso (c) el rechazo se da a menos de 1,5 m.
- Arreglo propuesto: `EndOf` resuelve el extremo del otro tramo con las reglas que no dependen del plano (ancla, eje de la red, contacto con la red), que son deterministas y sin orden entre tramos. Solo si no hay ninguna queda `NewNode` en la posición dibujada. Hace falta antes un test del escenario (a) con fallo por aserción (identidades distintas o `node_spacing`), y otro de (c).
- Si el usuario prefiere no arreglarlo ahora, se puede descartar con motivo escrito en la ficha 069 («rechazo seguro, sin regresión») y una deuda EXACTA en `SectionEnds.cs`.

## Segundo repaso (2026-12-21, `6edc7ac4..74a8d32f`, 2 commits + el test `6edc7ac4`; sin `dotnet`)
- **m4, cerrado.** `EndOf` (`SectionEnds.cs:186-192`) resuelve el extremo del otro tramo con un `SectionEnds` sin plano (`_withThePlan`, `:151`). Sin plano no se llega a `OnThePlan` y, por tanto, tampoco a `EndOf`. No puede haber recursión: la profundidad es 1. El resultado depende solo de la red, las reglas, el plano y el índice del otro tramo. No depende del orden de resolución ni de ningún estado mutable, y todo se calcula en enteros.
- **Coincide con la resolución propia del otro tramo cuando este acaba en la red.** El ancla y el eje no miran el plano. En `Touched`, la red va antes que el plano. `IsAlongTheStart` da `false` en las dos resoluciones, aunque el inicio completo se una al plano (`OnThePlan` distinto) o el inicio sin plano no tenga contacto. Por tanto, la parada en la red es idéntica.
- **Test.** `End_TouchingWithItsFootNearAnEndOfThePlanOnTheNetwork_SharesThatEnd` tiene 5 casos: (a) y (c) en los dos órdenes, y (b). Compara la tupla de las dos paradas con el mismo `OnSection` esperado y además excluye `overlap` y `node_spacing`. He comprobado las cotas: B queda a 1,8 m del eje de S (no toca: umbral 1,5 m), a 0,5 m del de A (toca) y a 1,8 m o 1,3 m de su inicio (< 2 m). El fallo inicial anotado es de aserción en los 5 casos (`Expected/Actual`). (b) solo se prueba en un orden, pero sigue el mismo camino que (a): menor aceptable, sin hallazgo.
- Coste: cada `EndOf` rehace `Near` del otro tramo, una vez por extremo como mucho. Es despreciable frente a la evaluación.

### Riesgo residual (el extremo del otro tramo se une a un tercer tramo del plano): alcanzable, se propone como deuda
- **Alcanzable con el imán activo.** C es un tramo oblicuo del plano. A termina sobre C (el imán da el pie en el tramo propio, sin ancla: CA-H043-6) y B termina en el extremo de A (el imán da el punto exacto). Así se dibuja un cruce en X con dos trazos sobre una calle nueva oblicua.
- La 043 anota que el pie sobre un tramo propio oblicuo puede no caer al milímetro en el eje. A se resuelve entonces como `NewNode` en el pie F, y B como `NewNode` en el punto dibujado P, con |PF| ≈ 1 mm. Resultado: `separacion_nodos` a 0 m.
- **Sin imán.** Dos extremos del plano a menos de 1,5 m entre sí y cada uno cerca del extremo del otro se intercambian las posiciones dibujadas: rechazo por `separacion_nodos` a unos 1 m.
- **Por qué no bloquea la integración.** Es un rechazo seguro: no hay red corrupta ni comando aplicado. No es una regresión, porque antes de la 069 los mismos casos daban `overlap` o `separacion_nodos`. Además, el arreglo cambia la topología del plano entero y sale del alcance de m4.
- **Arreglo determinista y sin orden entre tramos.**
  1. Se resuelve cada extremo sin plano, como ya hace `EndOf`.
  2. Los extremos unidos entre sí se agrupan con unión de conjuntos: X se une a Y cuando el pie de X cae a menos de la separación del extremo Y.
  3. A cada grupo se le asigna una sola parada, con prioridad fija: (1) la de la red, si algún miembro la tiene; (2) el nodo nuevo en el pie sobre un tramo del plano; (3) el punto dibujado. En el empate gana el menor (sección, extremo), como en la decisión 2.
  
  Al ser una clausura, no hay ciclos ni dependencia del orden de resolución.

Veredicto: APROBADA
Hallazgos abiertos: 0
