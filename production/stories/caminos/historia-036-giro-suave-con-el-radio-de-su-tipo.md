# Historia 036: El giro suave usa el radio mínimo de su tipo

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: partida de la historia 033 (TD-532): no cabe en sus dos archivos.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 2 y 4 (F2) · **ADR**: ADR-0016 (aprobado), D2 y D3
> **Cambia la simulación**: no con los datos de hoy (todos los tipos tienen 3 m).

## Defecto
`Roads/RoadPlanJunctions.cs` (`AddCurveCuts`) usa el radio mínimo más grande de todos los tipos. `PlanEdge` no lleva el tipo de su sección y lo crea `Roads/RoadPlanTopology.cs` (`EdgeOf`). Latente: se nota solo con un tipo de `min_curve_radius_m` distinto (datos o mod).

## Criterios de aceptación
- [ ] CA-H036-1: con dos tipos de radio mínimo distinto, el corte del giro de cada uno usa el suyo, en secciones del plano y en caminos ya construidos (test con datos de prueba).
- [ ] CA-H036-2: con todos los tipos a 3 m, ningún plano cambia.

## Archivos (2)
`Roads/RoadPlanJunctions.cs` (`PlanEdge` y `AddCurveCuts`), `Roads/RoadPlanTopology.cs` (`EdgeOf`). El tipo de un camino ya construido no necesita nada nuevo: `JunctionEdge.ExistingId` lo da con `IRoadNetworkReader.Section`, como ya hace `RoadPlanJunctions` para sus plataformas; el de una sección del plano está en `Plan.Sections[...].TypeId`, que `EdgeOf` tiene a mano.

## Dependencias
La 033 integrada. La 090 y la 079b tocan `RoadPlanJunctions.cs`: en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
