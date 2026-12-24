# Historia 033: La rampa de unión se mide por el borde, y el giro por su tipo

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A10 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-530, TD-532
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 2 y 4 (F2) · **ADR**: ADR-0016 (aprobado), D2 y D3
> **Cambia la simulación**: sí (algún plano en curva cerrada pasa a no construible).

## Defectos comprobados en el código
- `Roads/RoadPlanRamps.cs:139-154` (`IsSteeper`) divide el desnivel de las líneas de borde por la distancia del eje (`pair.Second.At - pair.First.At`): en curva cerrada el borde interior es más corto y puede ser hasta 3 veces más empinado.
- `Roads/RoadPlanJunctions.cs:241-250` (`AddCurveCuts`) usa el radio mínimo más grande de todos los tipos (`MaxBy`). Latente: hoy todos son 3 m.

## Criterios de aceptación
- [ ] CA-H033-1: una rampa de unión en curva de radio 3 m y camino de 4 m, cuyo borde interior pasa del límite aunque el eje no, no es construible. Hoy falla: se acepta (`RoadPlanRamps.cs:139-154`).
- [ ] CA-H033-2: con dos tipos de radio mínimo distinto, el corte del giro de cada uno usa el suyo (test con datos de prueba). Hoy falla (`RoadPlanJunctions.cs:241-250`).
- [ ] CA-H033-3: los planos rectos de hoy no cambian.

## Archivos (2)
`Roads/RoadPlanRamps.cs`, `Roads/RoadPlanJunctions.cs`. La sección no llega con su tipo en `JunctionBranch`; se toma de las aristas (`_edges`). Si no cabe en los dos archivos, se para y se parte TD-532 aparte.

## Dependencias
Ninguna sin integrar que la bloquee. La 090 y la 079b tocan `RoadPlanJunctions.cs`: en serie, no en paralelo.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
