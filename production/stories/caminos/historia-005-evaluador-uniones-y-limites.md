# Historia 005: Evaluador: uniones y sus límites

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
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
- [ ] Ángulo menor que `junction_min_angle_deg` (`junction_narrow_min_angle_deg` con las dos ramas ≤ `narrow_road_max_width_m`) o más de `max_junction_branches` ramas: no construible, con su motivo (`junction_angle`, `junction_branches`).
- [ ] Dos uniones a menos de la distancia mínima de fusión se fusionan en una compuesta, que cumple los mismos límites.
- [ ] CA-94: los casos de `prototypes/geometria-uniones` (T a 90° y 30°, X a 60°, Y a 120°, anchos 4 m + 2 m, 5 ramas, anillo) trazados como plano son construibles con `JunctionBuilder`.
- [ ] CA-95: dos uniones a 8 m con ramas de 3 m se fusionan en una compuesta (un polígono, un nodo); a 12 m, no.
- [ ] Deuda de la 004: dos tramos del mismo plano que se cruzan comparten un nodo nuevo en el cruce; dos que se tocan sin nodo común no son construibles (`overlap`).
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
- tests/Simulation.Tests/Roads/RoadPlanJunctionsTests.cs (nuevo)
- tests/Simulation.Tests/Roads/RoadPlanTopologyTests.cs (reglas nuevas)

5 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-13): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads.RoadPlan"` → 9 fallan, 32 pasan (las 004 siguen en verde con las reglas nuevas):
- `Tee_WithABranchBelowTheMinimumAngle_IsNotBuildable(4000, 25)` y `(3000, 15)`, `Junction_WithMoreBranchesThanTheMaximum_IsNotBuildable(6)`, `TwoCrossingsOfAnExistingRoad_…(8000)`, `NewCrossing_NearAnExistingOne_FusesWithIt(6000)`, `TwoSectionsOfThePlan_ThatTouchWithoutACommonNode_Overlap(2000)` — `Expected: NotBuildable · Actual: Buildable`.
- `PlanJoiningAnExistingNode_AtANarrowAngleToItsRoad_IsNotBuildable` — `Expected: NotBuildable · Actual: Adjusted`.
- `TwoSectionsOfThePlan_ThatCross_ShareANewNodeAtTheCrossing` y `CrossingInThePlan_DoesNotDependOnTheOrderOfItsSections` — el tramo solo tiene sus dos extremos (`Actual: … X = 120001, Z = 80003`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/caminos/historia-028-datos-de-las-uniones.md (integrada); geometría compartida 011, 018 y 019 (implementadas)
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
