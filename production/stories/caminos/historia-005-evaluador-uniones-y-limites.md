# Historia 005: Evaluador: uniones y sus límites

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada — los límites de las uniones no están en `data/` (falta una historia previa de datos)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-005-uniones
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
- [ ] Ángulo menor que `union_angulo_min_grados` (20 con anchos ≤ 3 m) y más de `union_ramas_max` ramas: no construible, con su motivo.
- [ ] Dos uniones a menos de `union_distancia_min_m` se fusionan en una compuesta, que cumple los mismos límites.
- [ ] La plataforma en ladera no supera la pendiente máxima del tipo.
- [ ] CA-94: los casos de `prototypes/geometria-uniones` (T a 90° y 30°, X a 60°, Y a 120°, anchos 4 m + 2 m, 5 ramas, anillo) dan la forma esperada con `JunctionBuilder`.
- [ ] CA-95: dos uniones a 8 m con ramas de 3 m se fusionan en una compuesta (un polígono, un nodo).
- [ ] CA-98: la huella en celdas de un camino recto de 1,5 m y de 4 m en diagonal sobre celdas de 2 m es la que dice el criterio.

## Notas de implementación
- TD-245 (tira absorbida que no casa) y TD-305 (vértice compartido por dos tiras) ya están resueltas por geometría compartida 018 y 019 (implementadas).
- La plataforma de la unión en ladera la construye terraformación (su CA-96, historia 014a); aquí solo se valida su pendiente.

## Lo que dejó caminos 004 (comprobado en el código, 2026-12-13)
- `RoadPlanEvaluator` usa `RoadPlanChecks`, que resuelve con `RoadPlanTopology.Resolve` (`RoadStop`: nodo nuevo, existente o sobre tramo). Las uniones parten de esas paradas.
- No se buscan solapes ni cruces entre tramos **del mismo plano** (solo contra la red): deuda con disparador en esta historia, que junta las uniones del plano. El solape contra la plataforma de una unión (TD-442) también es de aquí.
- `IRoadNetworkReader` no tiene «tramos de un nodo»: se sacan de `SectionsNear` filtrando por `Start` y `End`.
- Geometría disponible: `JunctionBuilder`, `CompoundJunction.Merge`, `JunctionLimits` (`junction_angle`, `junction_branches`, `node_spacing`), `JunctionElevation`, `PathFootprint`. `Merge` no comprueba la separación de nodos: llamar a `CheckNodeSpacing` (TD-243). Disparan aquí también TD-242, TD-244 y TD-303.
- **Pendiente en la ladera:** `IWorldReaders` solo expone `Roads` (hace falta el lector del terreno, `ITerrainReader`, para `TerrainAtNode`), y `RoadPlanSection` no lleva el tipo de camino ni las reglas su pendiente máxima. Se añaden aquí.

## Bloqueo: datos de las uniones (historia previa sin escribir)
`data/logistics/roads/junctions.jsonc` solo tiene `min_junction_distance_by_width`. Faltan: ángulo mínimo (30°, 20° en camino estrecho), ancho estrecho (3 m), máximo de ramas (5), radio de esquina, tangente máxima y tolerancia (`JunctionShape`, `JunctionAngleLimits`) y la rampa (TD-307). Con ellos dentro serían 7 archivos o más. `[PREGUNTA: aplicada la recomendada: historia previa «datos de las uniones» (junctions.jsonc, junctions.schema.json, RoadJunctionBinding.cs y su test), con nombres del glosario (`junction_min_angle_deg`, `max_junction_branches`) y revisión de balance (TD-248); la escribe la principal]`

## Fuera de alcance
- Malla de la unión (render). Alturas del trazado (006, 007). Montaje en la raíz (montaje 019).

## Archivos
- src/Simulation/Roads/RoadPlanJunctions.cs (nuevo)
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlan.cs (límites y forma en `IRoadRulesReader`; tipo del tramo y su pendiente máxima)
- src/Simulation/Preview/IWorldReaders.cs (lector del terreno)
- src/Simulation/Roads/RoadPlanReasons.cs (motivo de pendiente de la plataforma, `junction_slope` `[PREGUNTA: aplicada la recomendada; ID nuevo, va al glosario]`)
- tests/Simulation.Tests/Roads/RoadPlanJunctionsTests.cs (nuevo)

5 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/geometria-compartida/historia-012-cota-de-las-uniones.md; geometría compartida 018 y 019 (implementadas); la historia previa de datos de las uniones (**sin escribir**)
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
