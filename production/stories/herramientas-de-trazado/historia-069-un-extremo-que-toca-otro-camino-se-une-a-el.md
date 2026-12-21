# Historia 069: Un extremo que toca otro camino se une a él

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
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
- [ ] CA-H069-1 (red): red con A (0,0)→(20,0) m; plano con B (10; 0,5)→(10; 10). B empieza en `OnSection` de A en (10; 0) (o en su nodo si está a < 2 m), sin `overlap`. Hoy: `NewNode` y `overlap`.
- [ ] CA-H069-2b (previa r563 de la 043): un trazo que empieza en el pie del imán sobre un tramo **propio oblicuo** (el tramo de la ficha 043, (1000, 1000) → (31000, 8000)) se une a él: hoy no, porque el evaluador no ve un extremo sin ancla frente a un tramo del propio plano (`RoadPlanTopology.cs:196-203` y `:287-305`). Es un defecto previo de Simulación, no de la 043; se cubre aquí con un caso oblicuo además del ortogonal de CA-H069-2.
- [ ] CA-H069-2 (plano, caso mínimo): A y B como en CA-H069-1, ninguno en la red. Hoy: 2 × `overlap` (B a 500 mm del eje de A, 4·500² ≤ (1500+1500)² = 3000²). Esperado: una parada nueva compartida en el pie (10; 0) en los dos ejes, calculada igual desde los dos lados (orden canónico, como `SameFromEitherSide`), sin `overlap`.
- [ ] CA-H069-3: caso de `complex_branch`: un trazo que cruza el eje del otro y termina a < 2 m más allá deja **una** unión (el extremo se funde con el cruce, como `IsTheEnd` con `OnSection`, `RoadPlanTopology.cs:179-182`), sin `node_spacing`.
- [ ] CA-H069-4: a d > 1,5 m sigue siendo `NewNode` y, si no se toca, construible (frontera en los dos lados).
- [ ] CA-H069-5 (captura): `end_on_node`, `complex_grid` (T) y `complex_branch` del arnés salen sin `overlap` ni `node_spacing` en esas uniones.
- [ ] CA-H069-6: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (≤ 2, comprobado en el diagnóstico): `src/Simulation/Roads/RoadPlanTopology.cs` (`ResolveEnd` y la parada de la otra sección); opcional uno nuevo `src/Simulation/Roads/RoadPlanEndJoins.cs` si `SectionResolver` pasa de ~300 líneas. La franja del fantasma sigue el eje de la topología, así que no se toca la presentación. Reclamar también `RoadPlanTopology.cs` frente a 065a (que toca `RoadPlanPieces.cs` y `RoadPlanEvaluator.cs`): empezar tras integrar 065a.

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

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
