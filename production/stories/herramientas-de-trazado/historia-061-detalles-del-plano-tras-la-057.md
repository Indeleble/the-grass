# Historia 061: Tres detalles del plano que dejó la 057

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Simulación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: previa de la 057 (`production/informes/revisiones/previa-r459-caminos-057.md`, m2 y m3) y deuda TD-478 (disparador cumplido: la 040 ya dibuja las plataformas de las uniones).
1. **Rampa (m2, latente)**: `RoadPlanRamps.cs:54-55`: una pieza que acaba donde su tramo ya pasó se queda sin rampa.
2. **Separación (m3, anterior a la rama)**: `RoadPlanEvaluator.cs`: el control de separación entre nodos cuenta paradas en las que la construcción ya no pone nodo; el plano puede rechazar lo que la construcción aceptaría.
3. **Rama en arco (TD-478)**: `RoadPlanJunctions.cs`: una rama en arco sale del nodo por su primera cuerda; con una flecha grande, el ángulo cerca del límite puede decidirse distinto que en la malla.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada) y `logistica/caminos`. **Ensamblado**: Simulation.

## Criterios de aceptación
- [ ] CA-H061-1: una pieza cuya parada cae donde su tramo ya pasó recibe su rampa por la misma regla que el resto, situada por índice (`AxisWalk`); test que falla antes.
- [ ] CA-H061-2: el control de separación del evaluador solo cuenta las paradas en las que la construcción pone nodo; un plano construible por la construcción no se rechaza por separación; test con el caso del revisor.
- [ ] CA-H061-3: el ángulo de una rama en arco se decide con la tangente del arco y no con su primera cuerda, igual que en la malla de la unión; test en el límite (ángulo justo en el umbral y 1 mm/1 grado por debajo, según la unidad del límite).
- [ ] CA-H061-5 (deuda TD-468, EXACTA de esfuerzo S, del revisor de la 057): el plano busca solapes y cruces entre tramos del mismo plano (`RoadPlanTopology.cs`) con el mismo criterio que la construcción; test con dos tramos del plano que se cruzan sin unión.
- [ ] CA-H061-4: el hash del día 1 (SimCli) no cambia en la partida base; el test de propiedad de la 057 sigue en verde.

## Archivos
Producción: 4, recontados contra `main` (r494, 2026-12-20): no se parte. Sin choque por archivo con 058 (`RoadPlanLimits.cs`, `Presentation/Tools/*`) ni con 018b-1b (`RoadToolFeed`, `ValleyView`): puede ir en paralelo a ellas.
**Aviso para quien la ejecute**: `RoadPlanTopology.cs` ya tiene `PlanCrossings` (línea 264, de la 057), que cruza dos tramos del plano con el mismo criterio que la construcción. El primer paso de CA-H061-5 es escribir su test: si ya pasa, el criterio queda cumplido por la 057, TD-468 se cierra y la ficha baja a 3 archivos; si falla (solapes, no cruces), se arregla ahí. En el informe se dice cuál de los dos casos fue.
- src/Simulation/Roads/RoadPlanRamps.cs (líneas 54-55: `Over` situa la pieza con `ClosestOn`, que no distingue un tramo que pasa dos veces; CA-H061-1 lo pasa a `AxisWalk`)
- src/Simulation/Roads/RoadPlanEvaluator.cs (`NodeSpacing`, línea 291: compara con `_newStops`, que incluye paradas sin nodo; con la deuda TD-493 EXACTA de esfuerzo M: leer su disparador y decir en el informe si se cumple; no pagarla aquí)
- src/Simulation/Roads/RoadPlanJunctions.cs
- src/Simulation/Roads/RoadPlanTopology.cs (TD-468)

## Fuera de alcance
El largo en rasante fija y la partición por índice (057), el encargo al partir (060), el área contada dos veces (TD-493).

## Dependencias
- Depende de: 057 integrada (comparte `RoadPlanJunctions.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
