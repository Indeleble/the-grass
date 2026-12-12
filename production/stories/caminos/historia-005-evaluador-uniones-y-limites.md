# Historia 005: Evaluador: uniones y sus límites

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-005-uniones
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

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
- TD-245 (tira absorbida que no casa) y TD-305 (vértice compartido por dos tiras) se resuelven **antes**, en `src/Simulation/Geometry/` (geometría compartida), no dentro de esta historia: con ellas dentro pasa de 6 archivos. `[PREGUNTA: aplicada la recomendada: una historia de corrección de geometría compartida antes de la 005; la escribe la principal, que es quien tiene esa épica]`
- La plataforma de la unión en ladera la construye terraformación (su CA-96, historia 014a); aquí solo se valida su pendiente.

## Fuera de alcance
- Malla de la unión (render).

## Archivos
- src/Simulation/Roads/RoadPlanJunctions.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- tests/Simulation.Tests/Roads/RoadPlanJunctionsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/geometria-compartida/historia-012-cota-de-las-uniones.md; la corrección de TD-245 y TD-305 (historia de geometría compartida sin escribir)
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
