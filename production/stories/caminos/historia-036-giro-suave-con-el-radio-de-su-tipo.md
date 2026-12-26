# Historia 036: El giro suave usa el radio mínimo de su tipo

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-26) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: partida de la historia 033 (TD-532); hecha en su misma rama. **Paga**: TD-532
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 2 y 4 (F2) · **ADR**: ADR-0016 (aprobado), D2 y D3
> **Cambia la simulación**: no con los datos de hoy (todos los tipos tienen 3 m).

## Defecto
`Roads/RoadPlanJunctions.cs` (`AddCurveCuts`) usa el radio mínimo más grande de todos los tipos. `PlanEdge` no lleva el tipo de su sección y lo crea `Roads/RoadPlanTopology.cs` (`EdgeOf`). Latente: se nota solo con un tipo de `min_curve_radius_m` distinto (datos o mod).

## Criterios de aceptación
- [x] CA-H036-1: con dos tipos de radio mínimo distinto, el corte del giro de cada uno usa el suyo, en secciones del plano y en caminos ya construidos (test con datos de prueba). Si las dos ramas del nodo son de tipos distintos, manda el radio mayor. — `RoadPlanJunctionsTests.CurveNodeOfThePlan_TakesTheMinimumRadiusOfItsTypes`, `CurveNodeOfTheNetwork_TakesTheMinimumRadiusOfItsTypes`
- [x] CA-H036-2: con todos los tipos a 3 m, ningún plano cambia. — tests de `Roads` anteriores sin cambios y el caso `(0, 0)` de los dos de arriba

## Archivos (2)
`Roads/RoadPlanJunctions.cs` (`PlanEdge` y `AddCurveCuts`), `Roads/RoadPlanTopology.cs` (`EdgeOf`). El tipo de un camino ya construido no necesita nada nuevo: `JunctionEdge.ExistingId` lo da con `IRoadNetworkReader.Section`, como ya hace `RoadPlanJunctions` para sus plataformas; el de una sección del plano está en `Plan.Sections[...].TypeId`, que `EdgeOf` tiene a mano.

## Evidencias
**Fallo inicial** (test en `82fb41ff`): `CurveNodeOfThePlan_…` y `CurveNodeOfTheNetwork_…(0, 0, True)`: `Assert.Equal() Failure: Expected: True, Actual: False`. Los casos con tipos distintos ya pasaban, porque mandaba el mayor de todos.

**Verde final** (`53ae9198`): rápidas de la solución, Simulation 9336 pasan y 1 omitido, Presentation 2385 pasan, 0 fallan. CA-H036-2: los tests de caminos de antes, con los dos tipos a 3 m, sin cambios.

## Revisión de código
Autorrevisión (2026-12-24); falta el repaso del revisor. `PlanEdge` lleva `TypeId`; el de un camino construido sale de `IRoadNetworkReader.Section`. Orden estable y sin valores de diseño en el código. Sin defectos conocidos.

## Dependencias
La 033 integrada. La 090 y la 079b tocan `RoadPlanJunctions.cs`: en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio; en la 033 acepta la excepción del orden de TDD
