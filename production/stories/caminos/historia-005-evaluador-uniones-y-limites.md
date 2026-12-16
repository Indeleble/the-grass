# Historia 005: Evaluador: uniones y sus límites

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r102-caminos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 1 (límites, uniones cercanas, plataforma, huella)
**Pruebas**: `pruebas.md` (en borrador), CA-94, CA-95, CA-98
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (aprobado), D4
**Resumen del ADR**: la forma de la unión es determinista y de la simulación; límites en datos.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: usar `JunctionBuilder` y `JunctionElevation`.
- Prohibido: geometría duplicada.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] (`Tee_WithABranchBelowTheMinimumAngle_…`, `PlanJoiningAnExistingNode_AtANarrowAngleToItsRoad_…`, `Junction_WithMoreBranchesThanTheMaximum_…`) Ángulo menor que `junction_min_angle_deg` (`junction_narrow_min_angle_deg` con las dos ramas ≤ `narrow_road_max_width_m`) o más de `max_junction_branches` ramas: no construible, con su motivo (`junction_angle`, `junction_branches`).
- [x] (`TwoCrossingsOfAnExistingRoad_…`, `NewCrossing_NearAnExistingOne_FusesWithIt`) Dos uniones a menos de la distancia mínima de fusión se fusionan en una compuesta, que cumple los mismos límites.
- [x] (`PrototypeCase_IsBuildable`, `Ring_IsBuildable`) CA-94: los casos de `prototypes/geometria-uniones` (T a 90° y 30°, X a 60°, Y a 120°, anchos 4 m + 2 m, 5 ramas, anillo) trazados como plano son construibles con `JunctionBuilder`.
- [x] (`TwoCrossingsOfAnExistingRoad_CloserThanTheFusionDistance_AreOneJunction`) CA-95: dos uniones a 8 m con ramas de 3 m se fusionan en una compuesta (un polígono, un nodo); a 12 m, no.
- [x] (`TwoSectionsOfThePlan_ThatCross_…`, `CrossingInThePlan_DoesNotDependOnTheOrderOfItsSections`, `TwoSectionsOfThePlan_ThatTouchWithoutACommonNode_Overlap`) Deuda de la 004: dos tramos del mismo plano que se cruzan comparten un nodo nuevo en el cruce; dos que se tocan sin nodo común no son construibles (`overlap`).
- Movido a la 006 (ver «Comprobado contra main»): la plataforma en ladera no supera la pendiente máxima del tipo.
- Cubierto por geometría compartida (sin código aquí): CA-98, la huella en celdas (`PolylineCellsTests`, `PathFootprint`).

## Comprobado contra main (2026-12-13, f4e97e0b)
- Caminos 028 está integrada: `RoadJunctionParameters` da `Shape`, `Angles`, `MaxBranches`, `MinDistance` y `RampMm`. Los nombres reales son los de `junctions.jsonc` (`junction_min_angle_deg`, `max_junction_branches`…), no los antiguos `union_*`.
- Las reglas del evaluador (`IRoadRulesReader`) siguen sin cargador desde `data/`: lo monta la historia del manejador (nota 7 de la 004). Aquí solo crecen con la forma y los límites de las uniones.
- **Pendiente de la plataforma:** `JunctionElevation` (geometría compartida 012) ya recorta el plano a la pendiente máxima del tipo; el evaluador no calcula alturas hasta la 006 y la 007, y `PlanEvaluation` no lleva la plataforma. `[PREGUNTA: aplicada la recomendada: el criterio pasa a la 006, que calcula alturas con el lector del terreno; aquí no se toca IWorldReaders ni el tipo del tramo]`
- Los motivos `junction_angle`, `junction_branches` y `overlap` ya están en el glosario; no hace falta `junction_slope`.
- La deuda de la 004 (solapes y cruces dentro del plano) se recoge aquí.

## Notas de implementación
- TD-245 (tira absorbida que no casa) y TD-305 (vértice compartido por dos tiras) ya están resueltas por geometría compartida 018 y 019 (implementadas).
- La plataforma de la unión en ladera la construye terraformación (su CA-96, historia 014a).
- `RoadPlanEvaluator` usa `RoadPlanChecks`, que resuelve con `RoadPlanTopology.Resolve` (`RoadStop`: nodo nuevo, existente o sobre tramo). Las uniones parten de esas paradas.
- `IRoadNetworkReader` no tiene «tramos de un nodo»: se sacan de `SectionsNear` filtrando por `Start` y `End`.
- Geometría disponible: `CompoundJunction.Merge` (fusión, ramas, ángulos y solape de la unión), `JunctionLimits`. `Merge` no comprueba la separación de nodos: la sigue comprobando la 004 (`node_spacing`, TD-243).

## Fuera de alcance
- Malla de la unión (render). Alturas del trazado y pendiente de la plataforma (006, 007). Montaje en la raíz (montaje 019). Cargador de las reglas desde `data/` (manejador).

## Archivos
- src/Simulation/Roads/RoadPlanJunctions.cs (nuevo)
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlan.cs (forma y límites de las uniones en `IRoadRulesReader`)
- src/Simulation/Roads/RoadPlanTopology.cs (cruces dentro del plano)
- src/Simulation/Roads/RoadPlanReasons.cs (`junction_angle`, `junction_branches`)
- tests/Simulation.Tests/Roads/RoadPlanJunctionsTests.cs (nuevo; también `RoadRulesOfData`, las reglas con los límites de `junctions.jsonc`)
- tests/Simulation.Tests/Roads/RoadPlanTopologyTests.cs (reglas nuevas)

5 archivos de 6, sin contar los de test.

## Decisiones propias
- Una rama sale del nodo por la primera cuerda de su eje muestreado, no por el arco (`RoadPlanJunctions.BranchesAt`). `[PREGUNTA: aplicada la recomendada]`
- Parámetros de los motivos: `junction_angle` lleva los dos tramos (id del tramo existente, 0 si es del plano); `junction_branches`, las ramas y el máximo; `overlap` de una unión o entre tramos del plano, 0. `[PREGUNTA: aplicada la recomendada; 0 = un tramo del propio plano]`
- El motivo de una unión va a todos los tramos del plano que son rama de alguno de sus nodos.
- Entran en las uniones los nodos del plano, los nodos de los tramos existentes que el plano parte o a los que se une, y todos los tramos de esos nodos. Más allá, no.
- Un anillo de menos de tres nodos no entra en las uniones: ya lo rechaza `min_ring` (sin `overlap` repetido).
- Un cruce entre tramos del plano que cae justo sobre un tramo existente es el nodo `OnSection` de ese tramo, no uno nuevo.
- El cruce entre tramos del plano se redondea con las cuerdas en orden canónico: sale igual sea cual sea el orden de los tramos. Los cruces con la red (004) no cambian.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-13): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads.RoadPlan"` → 9 fallan, 32 pasan (las 004 siguen en verde con las reglas nuevas):
- `Tee_WithABranchBelowTheMinimumAngle_IsNotBuildable(4000, 25)` y `(3000, 15)`, `Junction_WithMoreBranchesThanTheMaximum_IsNotBuildable(6)`, `TwoCrossingsOfAnExistingRoad_…(8000)`, `NewCrossing_NearAnExistingOne_FusesWithIt(6000)`, `TwoSectionsOfThePlan_ThatTouchWithoutACommonNode_Overlap(2000)` — `Expected: NotBuildable · Actual: Buildable`.
- `PlanJoiningAnExistingNode_AtANarrowAngleToItsRoad_IsNotBuildable` — `Expected: NotBuildable · Actual: Adjusted`.
- `TwoSectionsOfThePlan_ThatCross_ShareANewNodeAtTheCrossing` y `CrossingInThePlan_DoesNotDependOnTheOrderOfItsSections` — el tramo solo tiene sus dos extremos (`Actual: … X = 120001, Z = 80003`).
**Verde final** (2026-12-13): build con 0 advertencias y `dotnet format --verify-no-changes` limpio; `Roads` entera (rápidas y lentas) 127; rápidas de la solución 1231 (Presentation) y 7079 (Simulation). 0 fallos. Sin soak (orden de la principal). La batería completa queda para la principal al integrar.
**Test corregido tras el rojo:** el límite de `TwoSectionsOfThePlan_ThatTouchWithoutACommonNode_Overlap` era 2 m / 3 m; pasa a 3 m / 3,001 m, el mismo de CA-05c en la 004 (dos superficies que solo se tocan ya se solapan).

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/caminos/historia-028-datos-de-las-uniones.md (integrada); geometría compartida 011, 018 y 019 (implementadas)
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin soak por orden de la principal; desviación anotada.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: RoadPlanJunctions.cs, RoadPlanEvaluator.cs, RoadPlanTopology.cs, RoadPlan.cs, RoadPlanReasons.cs y sus tests (`git diff main...HEAD`). Revisión hecha por la misma sesión que implementó. Comprobaciones automáticas en verde (las de arriba). ADR-0016 D4 y D8: COMPLIANT (la forma y los límites salen de `CompoundJunction.Merge`, sin geometría duplicada; reglas solo de lectura). Arquitectura: CLEAN (sin Godot, sin azar, `Dictionary` solo para buscar, orden por listas y `Sorted*`). TDD: test (aa1e43a2) antes que feat (b162d91b).
1. Un tramo existente que el plano parte acorta la rama de la unión vecina; si esa unión vecina no se fusiona con la nueva y por eso queda mal (solape), el motivo no llega a ningún tramo del plano. — Consecuencia: un plano raro se ve construible y lo rechazaría la construcción. — Propuesta: deuda (disparador: caminos 010, confirmar y construir).
2. Las ramas en arco se aproximan por su primera cuerda; con una flecha grande, el ángulo y el núcleo pueden desviarse algo de los de la malla. — Consecuencia: el ángulo cerca del límite puede decidirse distinto que en la malla. — Propuesta: deuda (disparador: la malla de la unión o el primer tramo curvo en el playtest).
3. TD-242 (tramo interior curvo de una unión compuesta) sigue abierta: aquí solo se usa `Merge`.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
