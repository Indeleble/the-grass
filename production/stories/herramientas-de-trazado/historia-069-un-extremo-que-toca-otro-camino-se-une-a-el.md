# Historia 069: Un extremo que toca otro camino se une a él

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: `sesion/r566-069`
> **Historial del estado**: Lista (condición previa cumplida el 2026-12-21: ADR-0016 D10 y la regla 11 ampliadas en modo admin, commit `19e461e9`; el umbral queda como `4·d² ≤ (w₁+w₂)²` en enteros con el ancho **guardado** del tramo existente y el del tipo del trazo nuevo, la igualdad cuenta como unión; un extremo en ángulo rasante se rechaza con `union_angulo`; cerca de un nodo manda la regla del nodo; casos en `pruebas.md` CU-21)
> **Capa**: Simulación (topología del plano)
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: diagnóstico `production/informes/diagnosticos/diagnostico-escenarios-visuales-2026-12-21.md` (r515, con previa APROBADA). Un extremo de trazo solo se une a otro camino si cae en su eje al milímetro (`RoadPlanTopology.cs:196-203`, `:288-305`, `:371-384`). El redondeo de esquinas (039) saca del eje los clics intermedios, y el extremo queda a unos milímetros o centímetros del camino: nodo suelto y `overlap` en las dos piezas. Contradice la regla 1 de caminos («toca o cruza → nodo de unión»).
**Decisión del usuario (2026-12-21)**: el umbral de unión es el de las superficies que se tocan (el mismo criterio que `Touch`: d ≤ (w₁+w₂)/2; con 1,5 m, hasta 1,5 m). Todo extremo que hoy daría `overlap` da una unión.
**Qué hace**: un extremo de trazo cuya superficie toca el camino de otro trazo (del plano o de la red) se une a él con un nodo en el pie, sin `overlap` ni `node_spacing`.

## Condición previa
El umbral va más allá de la regla 11 de la herramienta (`herramientas/especificacion.md:231`, «dentro de la banda») y de ADR-0016 D10 (`adr-0016-geometria-compartida.md:147`). Antes de implementar, la principal amplía ambos en modo admin con `/propagate-design-change` («extremo dentro de la superficie de otro camino»). Sin eso, un clic a 1,4 m de un camino movería el extremo sin respaldo en un documento aprobado.

## Criterios de aceptación
- [x] CA-H069-1 (red) — `End_TouchingARoadOfTheNetwork_IsATOnItsFoot`. Con el pie a < 2 m de un nodo se une a ese nodo (decisión 1, confirmada por el usuario el 2026-12-21; `End_TouchingWithItsFootNearANode_JoinsTheNode`): red con A (0,0)→(20,0) m; plano con B (10; 0,5)→(10; 10). B empieza en `OnSection` de A en (10; 0) (o en su nodo si está a < 2 m), sin `overlap`. Hoy: `NewNode` y `overlap`.
- [x] CA-H069-2b — `End_OnTheFootOfAnObliqueSectionOfThePlan_SharesANewNodeThere` (pie (16269, 4563) de `ClosestPointOnAxis`) (previa r563 de la 043): un trazo que empieza en el pie del imán sobre un tramo **propio oblicuo** (el tramo de la ficha 043, (1000, 1000) → (31000, 8000)) se une a él: hoy no, porque el evaluador no ve un extremo sin ancla frente a un tramo del propio plano (`RoadPlanTopology.cs:196-203` y `:287-305`). Es un defecto previo de Simulación, no de la 043; se cubre aquí con un caso oblicuo además del ortogonal de CA-H069-2.
- [x] CA-H069-2 — `End_TouchingASectionOfThePlan_SharesANewNodeAtItsFoot` (los dos órdenes del plano) (plano, caso mínimo): A y B como en CA-H069-1, ninguno en la red. Hoy: 2 × `overlap` (B a 500 mm del eje de A, 4·500² ≤ (1500+1500)² = 3000²). Esperado: una parada nueva compartida en el pie (10; 0) en los dos ejes, calculada igual desde los dos lados (orden canónico, como `SameFromEitherSide`), sin `overlap`.
- [x] CA-H069-3 — `End_JustPastTheCrossingOfARoad_IsThatSingleJunction` (red, plano recto y plano en arco de flecha 3 m): caso de `complex_branch`: un trazo que cruza el eje del otro y termina a < 2 m más allá deja **una** unión (el extremo se funde con el cruce, como `IsTheEnd` con `OnSection`, `RoadPlanTopology.cs:179-182`), sin `node_spacing`.
- [x] CA-H069-4 — `End_NearARoadOfTheNetwork_JoinsItWhileTheirSurfacesTouch` (1749/1750/1751 mm, 2 m guardado + 1,5 m) y `End_NearASectionOfThePlan_JoinsItWhileTheirSurfacesTouch` (1500/1501 mm). CU-21: `End_TouchingWithItsFootNearANode_JoinsTheNode` (pie a 1,4 m, 1 mm y 0 del eje: el mismo nodo, ajustado, sin salto), `End_TouchingWithItsFootNearTheEndOfASectionOfThePlan_SharesThatEnd`, `End_TouchingAtAGrazingAngle_IsRejectedByTheJunctionAngle`, `Stroke_AlongARoadWithBothEndsTouchingIt_IsRejectedByTheJunctionAngle`; el paralelo que no toca, CA-05c de caminos: a d > 1,5 m sigue siendo `NewNode` y, si no se toca, construible (frontera en los dos lados).
- [ ] CA-H069-5 (captura, pendiente: sesión sin ventana; la revisa el usuario): `end_on_node`, `complex_grid` (T) y `complex_branch` del arnés salen sin `overlap` ni `node_spacing` en esas uniones.
- [x] CA-H069-6 — SimCli Release `--seed 1 --days 1`: `day=1 time=12:00 total=b8dd4e089ab7259d`: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (4): `src/Simulation/Roads/RoadPlanTopology.cs` (`Resolve` en dos pasadas), `src/Simulation/Roads/RoadPlanEndJoins.cs` (nuevo: `PlanEndJoin` y la prueba entera `4·d² ≤ (w₁+w₂)²` en `Int128`), y tras la previa r567 (m3, commit `refactor` aparte) `src/Simulation/Roads/SectionResolver.cs` (nuevo, sacado de `RoadPlanTopology.cs`: paradas interiores, `JoinedEnds`, cruces del plano fundidos con un extremo unido) y `src/Simulation/Roads/SectionEnds.cs` (nuevo: `SectionContext` y `SectionEnds`, los dos extremos resueltos en orden explícito, sin estado compartido). Tests: `tests/Simulation.Tests/Roads/RoadPlanEndJoinTests.cs` (nuevo), `RoadPlanTopologyTests.cs` (CA-18 y CA-05c), `BuildRoadTests.cs` (CA-H061-5), `RoadTestWorld.cs` (la red de prueba admite un tramo en arco).

**Huella de órdenes:** el cambio rechaza o acepta planos distintos (un extremo que toca ya no da `overlap`, otros pasan a construibles o a `separacion_nodos`/`union_angulo`/`min_ring`), así que entra en la huella de `BuildRoad`/`MoveNode`, como la 072 y la 073: un registro de órdenes grabado antes no se reproduce igual. Comprobado que no hay registros de órdenes con caminos en `tests/` ni `data/` (solo tests de código en `tests/Simulation.Tests/Commands/`).

**Escenarios visuales que cambian** (`tests/visual/escenarios.jsonc`, no editados ni aprobados): `end_on_node` (el 2.º trazo empieza en el clic redondeado del 1.º: ahora T en su pie), `complex_grid` (la T) y `complex_branch` (una unión en vez de dos nodos a 0,66 m). Cualquier otro escenario con un extremo a menos de la semisuma de anchos de otro camino cambia igual.

## Fuera de alcance
Que las marcas del fantasma sigan el eje redondeado en vez de los clics crudos (afecta a todos los arcos; otra historia). Renombrar `end_on_node` y añadir un escenario que sí termine en un nodo (principal, `tests/visual/escenarios.jsonc`).

## Dependencias
- Depende de: ampliación de ADR-0016 D10 y regla 11 (hecha el 2026-12-21, `19e461e9`); 065a integrada (mismo módulo, hecho).
- La 043 (imán) debe citarla en CA-H043-6.

## Premisa (reproducida en `main` `8d1bd606` con el evaluador real, lección TD-496/060)
Todas las «Hoy:» se dan (prueba de usar y tirar con `RoadPlanEvaluator`, anchos 1,5 m, borrada antes del commit):
- CA-H069-1: B empieza en `NewNode` (10; 0,5) → `NotBuildable[overlap]`.
- CA-H069-2: los dos tramos `NotBuildable[overlap]`; ninguna parada compartida.
- CA-H069-2b: pie del imán (16269, 4563) sobre (1000, 1000) → (31000, 8000): `NewNode` suelto, 2 × `NotBuildable[overlap]`.
- CA-H069-3: en la red, cruce `OnSection` (10; 0) y extremo `NewNode` (10; −0,66) → `node_spacing` y `reused_road` (el trozo de 0,66 m va «por» el eje); en el plano (recto y en arco de flecha 3 m), dos `NewNode` a 0,66 m → `node_spacing` y `overlap` en los dos tramos.

## Evidencias
**Fallo inicial** (`test(herramientas-de-trazado-069)`): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanEndJoinTests|FullyQualifiedName~RoadPlanTopologyTests" -m:1` → `Con error: 12, Superado: 29, Total: 41`. Pasan solo las fronteras sin unión (1751 mm en la red, 1501 mm en el plano) y la CA-18 reescrita.
```
End_TouchingARoadOfTheNetwork_IsATOnItsFoot: Expected RoadStop { Kind = OnSection, Position = (110000, 100000), EntityId = 1 } Actual { Kind = NewNode, Position = (110000, 100500) }
End_TouchingASectionOfThePlan_SharesANewNodeAtItsFoot(False|True): Expected NewNode (110000, 100000) Actual NewNode (110000, 100500)
End_OnTheFootOfAnObliqueSectionOfThePlan_SharesANewNodeThere: Assert.Equal() Expected: 3 Actual: 2
End_JustPastTheCrossingOfARoad_IsThatSingleJunction(network|plan, 0|plan, 3000): Expected: 2 Actual: 3
End_NearARoadOfTheNetwork_JoinsItWhileTheirSurfacesTouch(1749|1750): Expected: OnSection Actual: NewNode
End_NearASectionOfThePlan_JoinsItWhileTheirSurfacesTouch(1500): Expected: 3 Actual: 2
End_TouchingWithItsFootNearANode_IsNotBuildableByTheSpacing: Assert.Contains() Failure: Filter not matched in collection
End_TouchingAtAGrazingAngle_IsRejectedByTheJunctionAngle: Expected: OnSection Actual: NewNode
```

**Verde final**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads" -m:1` → 825 pasan (antes del ajuste de CA-H061-5 fallaba solo esa); `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 9002 y Presentation 2073 pasan, 0 fallan; lentas `Category=Slow&FullyQualifiedName~Roads` → 3 pasan; `dotnet format --verify-no-changes` de los archivos tocados sin cambios; build sin avisos; `comprobar-premisas.ps1` sin hallazgos. Hash del día 1 a las 12:00 `b8dd4e089ab7259d` (sin cambios).
**Test añadido tras el primer verde** (`6832c21b`, antes del `feat`): `Stroke_AlongARoadWithBothEndsTouchingIt_IsRejectedByTheJunctionAngle`. Fallo comprobado anulando la regla del tramo único: `(network, 3000, 2500)` → `Expected: NotBuildable Actual: Adjusted`; `(plan, 1500, 1400)` → `Assert.Contains() Failure` (sin `junction_angle`).
**Arreglos de la previa r567** (`git show sesion/r567-previa-069:production/informes/revisiones/previa-r566-069.md`):
- Refactor m3 (`b5195da2`, Roads en verde: 825 antes y después).
- Fallo inicial (`7ac029f1`, `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanEndJoinTests" -m:1` → `Con error: 5, Superado: 19, Total: 24`):
```
End_TouchingWithItsFootNearANode_JoinsTheNode(1400|1): Expected (ExistingNode, (100000, 100000), True) Actual (NewNode, (101900, 100000), False)
End_TouchingWithItsFootNearTheEndOfASectionOfThePlan_SharesThatEnd: Expected (NewNode, 0, (100000, 100000)) Actual (NewNode, 0, (101900, 100000))
Stroke_AcrossTheArcOfACurvedRoad_JoinsItAtBothEnds(network|plan): Assert.NotEqual() Failure: Values are equal (129866, 93029): el final queda crudo dentro del arco (M1)
```
  Pasan desde el primer momento (m1, fijan decisiones ya aplicadas): `End_TouchingTheNetworkAndThePlan_JoinsTheNetwork`, `End_BetweenTwoSectionsOfThePlanAtTheSameDistance_JoinsTheFirst` (los dos órdenes) y `End_TouchingWithItsFootNearANode_JoinsTheNode(0)`. `f65193b6` añade al test del arco que da `min_ring` (antes del `feat`, falla con el código viejo porque el final queda en `overlap`).
- Verde final tras `4f79bb02`: `FullyQualifiedName~Roads` → 833 pasan; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 9010 y Presentation 2073, 0 fallan; lentas `Category=Slow&FullyQualifiedName~Roads` → 3 pasan; `dotnet format --verify-no-changes` de la solución sin cambios; `comprobar-premisas.ps1` sin hallazgos; SimCli Release `--seed 1 --days 1`: `hash day=1 time=12:00 step=360 total=b8dd4e089ab7259d`.
- **m4 del repaso r567** (extremo del otro tramo del plano resuelto en la red). Fallo inicial (`6edc7ac4`, `FullyQualifiedName~RoadPlanEndJoinTests` → `Con error: 5, Superado: 24, Total: 29`): `End_TouchingWithItsFootNearAnEndOfThePlanOnTheNetwork_SharesThatEnd(magnet|on_axis|touching, los dos órdenes)` → `Expected (OnSection (110000,100000) 1, OnSection …) Actual (OnSection …, NewNode (110000,100000) 0)` en (a) y (b), y `NewNode (110000,100500)` en (c). Arreglo `f58e1b1d`. Verde final: `FullyQualifiedName~Roads&Category!=Slow` → 835 pasan; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 9015 y Presentation 2073, 0 fallan; lentas de Roads → 3 pasan; `dotnet format --verify-no-changes` de los tocados sin cambios; `comprobar-premisas.ps1` sin hallazgos; hash del día 1 a las 12:00 `b8dd4e089ab7259d`.

**Tests existentes ajustados a la regla nueva** (mismo commit): CA-18 de caminos (`Section_OverlappingAnotherWithoutCommonNodes_IsNotBuildable`) usaba un extremo a 1 m de un camino de 3 m, que ahora se une: pasa a un nodo de la red a 2,1 m del lateral del trazo; CA-05c (`Stroke_AlongARoadFurtherAway_OverlapsItWhileTheirSurfacesTouch`) tenía los extremos a 3,0 m (tocan, igualdad): el trazo pasa a ir más allá de los dos extremos del camino; CA-H061-5 (`Preview_OfTwoSectionsOfAPlanInLine_*`) pasa de `overlap` a `min_ring` (cada extremo se une al otro tramo y el trecho común junta dos veces los mismos nodos), sigue no construible.

## Decisiones propias
1. **Pie a menos de `separacion_nodos_min_m` de un nodo: se une a ese nodo** (decisión del usuario, 2026-12-21, sobre la recomendación de la previa r567). Red: el nodo más cercano de los dos del tramo, ajustado (`IsJoinedNearby`), igual que el extremo exactamente en el eje (CA-05b) y que el imán: sin salto entre 0 y 1 mm. Plano: el extremo del tramo tocado, que comparten, tal como ese tramo lo resuelve en la red: anclado a un nodo, ese nodo; anclado con el imán a un tramo, exactamente en un eje o tocando un camino de la red, su parada en ella (previa r567 m4). Se resuelve solo con las reglas que no dependen del plano, así que no importa el orden de los tramos; si ninguna se aplica, `NewNode` en su posición dibujada [PREGUNTA: aplicada la recomendada]. Contradice la letra de CU-21 fila 4 y de la regla 11 («manda la regla anterior»): la propuesta de texto para la principal va en el informe de la sesión.
2. [PREGUNTA: aplicada la recomendada] **Red antes que plano**: si el extremo toca un camino de la red y otro del plano, se une al de la red (como el imán). Entre varios del mismo tipo, el más cercano; en empate, el primero (orden de la red o del plano).
3. [PREGUNTA: aplicada la recomendada] **Tramo de una sola cuerda con los dos pies en la misma cuerda recta del mismo camino** (previa r567 M1: antes bastaba el mismo camino, y un atajo sobre un arco dejaba el final dentro de su superficie): solo se une el inicio. Si los pies caen en cuerdas distintas (camino curvo), se unen los dos y el atajo da `min_ring` (anillo de dos nodos), no `overlap`; si se unieran los dos, el trazo quedaría encima del camino («reutiliza», ajustado) en vez de rechazarse. Así lo rechaza `union_angulo` (CU-21, ángulo rasante). En la red, a menos de 2 m del eje, sigue mandando la reutilización de caminos CA-05c.
4. [PREGUNTA: aplicada la recomendada] **Ángulo rasante**: no se decide en la topología. El extremo se une y la comprobación de uniones existente da `union_angulo` (sin `overlap`, porque comparten nodo). La ficha del fantasma mostrará el extremo en el pie aunque la pieza no sea construible.
5. La parada del extremo unido conserva la altura del punto del trazo (`HeightTenthMm`) y la del tramo tocado va sin altura, como los cruces del plano. Los pasos a dos niveles (pasarela y camino) no se unen por contacto (`_onItsLevel`), como los cruces.
7. **CA-H061-5 da `min_ring`, no `overlap`** (previa r567 m2): se mantiene. Los dos tramos en línea comparten ahora sus dos nodos, y el texto de `overlap` («Toca otro camino sin compartir un nodo») sería falso; `min_ring` es exacto (el tramo común une dos veces los mismos nodos). La ficha 061 se ha actualizado. Que el jugador entienda «Un anillo necesita al menos tres nodos» para dos caminos superpuestos queda como propuesta en el informe.
6. Un cruce entre el tramo de un extremo unido y el tramo tocado a menos de la separación de ese pie es el propio extremo (en los dos lados, condición simétrica), igual que `IsTheEnd` con la red.

## Revisión de código
Autorrevisión (misma sesión; la revisión independiente previa a integrar la reparte la principal). Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos; batería rápida en verde.
- Determinismo: todo en enteros (`Int128` en el umbral), orden de las uniones = orden de secciones; sin `double`, sin colecciones sin orden en decisiones.
- Datos: sin números de diseño nuevos; anchos de lo guardado y del tramo del plano; separación de `data/`.
- Tamaño (previa r567 m3, cerrado): `SectionResolver.cs` 290 líneas y `SectionEnds.cs` 215 (`SectionContext` + `SectionEnds`); `RoadPlanTopology.cs` queda con `RoadPlanTopology` y `RoadPlanGraph`. El orden de relleno de `_planJoins` desaparece: cada extremo devuelve su unión y su contacto, y el final recibe el contacto del inicio como argumento.
- Riesgo conocido: decisión 3 (regla de cuerda única, solo para trazos de dos vértices: un trazo de varias cuerdas casi paralelo con los dos extremos tocando el mismo camino se une por los dos y suele dar `min_ring`).
- **Previa independiente r567** (CON DEFECTOS, 4 hallazgos): M1, m1, m2 y m3 arreglados en la rama (ver Evidencias y decisiones 1, 3 y 7). Repaso del revisor: los cuatro cerrados y un menor nuevo, m4 (el extremo compartido de otro tramo del plano usaba su punto dibujado y no su parada en la red: `separacion_nodos` a 0 m), arreglado en `f58e1b1d` (decisión 1). Falta el segundo repaso del revisor.
- Riesgo residual de m4: si el extremo del otro tramo no se une a la red pero sí a un tercer tramo del plano, se sigue usando su punto dibujado. No se resuelve con el plano para no crear dependencias de orden ni ciclos entre tramos; el resultado es un rechazo seguro (`separacion_nodos`).
- Deuda: `comprobar-deuda.ps1 -Rama` → EXACTA TD-467 (M, reutilización por trozo entero): no la toca esta historia; las CARPETA de `Roads` no se disparan con este cambio.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
