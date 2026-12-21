# Historia 069: Un extremo que toca otro camino se une a él

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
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
- [x] CA-H069-1 (red) — `End_TouchingARoadOfTheNetwork_IsATOnItsFoot`. Con el pie a < 2 m de un nodo manda CU-21 (`separacion_nodos`), no «en su nodo»: ver decisión 1: red con A (0,0)→(20,0) m; plano con B (10; 0,5)→(10; 10). B empieza en `OnSection` de A en (10; 0) (o en su nodo si está a < 2 m), sin `overlap`. Hoy: `NewNode` y `overlap`.
- [x] CA-H069-2b — `End_OnTheFootOfAnObliqueSectionOfThePlan_SharesANewNodeThere` (pie (16269, 4563) de `ClosestPointOnAxis`) (previa r563 de la 043): un trazo que empieza en el pie del imán sobre un tramo **propio oblicuo** (el tramo de la ficha 043, (1000, 1000) → (31000, 8000)) se une a él: hoy no, porque el evaluador no ve un extremo sin ancla frente a un tramo del propio plano (`RoadPlanTopology.cs:196-203` y `:287-305`). Es un defecto previo de Simulación, no de la 043; se cubre aquí con un caso oblicuo además del ortogonal de CA-H069-2.
- [x] CA-H069-2 — `End_TouchingASectionOfThePlan_SharesANewNodeAtItsFoot` (los dos órdenes del plano) (plano, caso mínimo): A y B como en CA-H069-1, ninguno en la red. Hoy: 2 × `overlap` (B a 500 mm del eje de A, 4·500² ≤ (1500+1500)² = 3000²). Esperado: una parada nueva compartida en el pie (10; 0) en los dos ejes, calculada igual desde los dos lados (orden canónico, como `SameFromEitherSide`), sin `overlap`.
- [x] CA-H069-3 — `End_JustPastTheCrossingOfARoad_IsThatSingleJunction` (red, plano recto y plano en arco de flecha 3 m): caso de `complex_branch`: un trazo que cruza el eje del otro y termina a < 2 m más allá deja **una** unión (el extremo se funde con el cruce, como `IsTheEnd` con `OnSection`, `RoadPlanTopology.cs:179-182`), sin `node_spacing`.
- [x] CA-H069-4 — `End_NearARoadOfTheNetwork_JoinsItWhileTheirSurfacesTouch` (1749/1750/1751 mm, 2 m guardado + 1,5 m) y `End_NearASectionOfThePlan_JoinsItWhileTheirSurfacesTouch` (1500/1501 mm). CU-21: `End_TouchingWithItsFootNearANode_IsNotBuildableByTheSpacing`, `End_TouchingAtAGrazingAngle_IsRejectedByTheJunctionAngle`, `Stroke_AlongARoadWithBothEndsTouchingIt_IsRejectedByTheJunctionAngle`; el paralelo que no toca, CA-05c de caminos: a d > 1,5 m sigue siendo `NewNode` y, si no se toca, construible (frontera en los dos lados).
- [ ] CA-H069-5 (captura, pendiente: sesión sin ventana; la revisa el usuario): `end_on_node`, `complex_grid` (T) y `complex_branch` del arnés salen sin `overlap` ni `node_spacing` en esas uniones.
- [x] CA-H069-6 — SimCli Release `--seed 1 --days 1`: `day=1 time=12:00 total=b8dd4e089ab7259d`: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (2, recontados contra `main`): `src/Simulation/Roads/RoadPlanTopology.cs` (`Resolve` en dos pasadas, `SectionResolver`: extremos al construir, `TouchedEnd`, `JoinedEnds`, cruces del plano fundidos con un extremo unido) y `src/Simulation/Roads/RoadPlanEndJoins.cs` (nuevo: `PlanEndJoin` y la prueba entera `4·d² ≤ (w₁+w₂)²` en `Int128`). Tests: `tests/Simulation.Tests/Roads/RoadPlanEndJoinTests.cs` (nuevo), `RoadPlanTopologyTests.cs` (CA-18 y CA-05c), `BuildRoadTests.cs` (CA-H061-5).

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
**Tests existentes ajustados a la regla nueva** (mismo commit): CA-18 de caminos (`Section_OverlappingAnotherWithoutCommonNodes_IsNotBuildable`) usaba un extremo a 1 m de un camino de 3 m, que ahora se une: pasa a un nodo de la red a 2,1 m del lateral del trazo; CA-05c (`Stroke_AlongARoadFurtherAway_OverlapsItWhileTheirSurfacesTouch`) tenía los extremos a 3,0 m (tocan, igualdad): el trazo pasa a ir más allá de los dos extremos del camino; CA-H061-5 (`Preview_OfTwoSectionsOfAPlanInLine_*`) pasa de `overlap` a `min_ring` (cada extremo se une al otro tramo y el trecho común junta dos veces los mismos nodos), sigue no construible.

## Decisiones propias
1. [PREGUNTA: aplicada la recomendada] **Pie a menos de `separacion_nodos_min_m` de un nodo** (red: los dos nodos del tramo; plano: los extremos del tramo tocado): el extremo queda como `NewNode` en el pie, sin unir, y `separacion_nodos` lo rechaza (CU-21, fila 4, aprobada). La ficha decía «o en su nodo»; manda `pruebas.md`. El extremo **exactamente** sobre el eje sigue como antes (D10 original, CA-05b: se une al nodo cercano, ajustado). Hay, por tanto, un salto entre d = 0 (se une al nodo) y d ≥ 1 mm (no construible); conviene que el usuario lo confirme.
2. [PREGUNTA: aplicada la recomendada] **Red antes que plano**: si el extremo toca un camino de la red y otro del plano, se une al de la red (como el imán). Entre varios del mismo tipo, el más cercano; en empate, el primero (orden de la red o del plano).
3. [PREGUNTA: aplicada la recomendada] **Tramo de una sola cuerda con los dos extremos tocando el mismo camino**: solo se une el inicio; si se unieran los dos, el trazo quedaría encima del camino («reutiliza», ajustado) en vez de rechazarse. Así lo rechaza `union_angulo` (CU-21, ángulo rasante). En la red, a menos de 2 m del eje, sigue mandando la reutilización de caminos CA-05c.
4. [PREGUNTA: aplicada la recomendada] **Ángulo rasante**: no se decide en la topología. El extremo se une y la comprobación de uniones existente da `union_angulo` (sin `overlap`, porque comparten nodo). La ficha del fantasma mostrará el extremo en el pie aunque la pieza no sea construible.
5. La parada del extremo unido conserva la altura del punto del trazo (`HeightTenthMm`) y la del tramo tocado va sin altura, como los cruces del plano. Los pasos a dos niveles (pasarela y camino) no se unen por contacto (`_onItsLevel`), como los cruces.
6. Un cruce entre el tramo de un extremo unido y el tramo tocado a menos de la separación de ese pie es el propio extremo (en los dos lados, condición simétrica), igual que `IsTheEnd` con la red.

## Revisión de código
Autorrevisión (misma sesión; la revisión independiente previa a integrar la reparte la principal). Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos; batería rápida en verde.
- Determinismo: todo en enteros (`Int128` en el umbral), orden de las uniones = orden de secciones; sin `double`, sin colecciones sin orden en decisiones.
- Datos: sin números de diseño nuevos; anchos de lo guardado y del tramo del plano; separación de `data/`.
- Tamaño: `SectionResolver` pasa de ~320 a ~400 líneas (umbral orientativo 300). Excepción aceptada: la lógica pura del umbral ya va en `RoadPlanEndJoins.cs`; partir el resolutor (p. ej. su propio archivo) es un refactor aparte, propuesto a la principal.
- Riesgo conocido: decisión 1 (salto en d = 0) y decisión 3 (regla de cuerda única, solo para trazos de dos vértices: un trazo de varias cuerdas casi paralelo con los dos extremos tocando el mismo camino se une por los dos y suele dar `min_ring`).
- Deuda: `comprobar-deuda.ps1 -Rama` → EXACTA TD-467 (M, reutilización por trozo entero): no la toca esta historia; las CARPETA de `Roads` no se disparan con este cambio.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
