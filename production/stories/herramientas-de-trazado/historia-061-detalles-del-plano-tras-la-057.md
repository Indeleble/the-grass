# Historia 061: Detalles del plano que dejó la 057

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (criterios revisados por r507, 2026-12-20; espera a la 066 integrada y va en serie con la 065)
> **Capa**: Simulación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20 (r507: CA-H061-3 pasa a no regresión por premisa falsa; entradas concretas)

## Contexto
**Origen**: previa de la 057 (`production/informes/revisiones/previa-r459-caminos-057.md`, «Fuera de la rama», líneas 51-54), deuda TD-478 (`production/informes/deuda-tecnica.md:484`) y TD-468 (`:474`).
1. **Rampa (latente)**: `RoadPlanRamps.Over` (`RoadPlanRamps.cs:50-56`) sitúa cada pieza con `ClosestOn`, que se queda con la primera pasada. Una pieza que acaba donde su tramo ya pasó recibe un `To` ≤ `From` y se queda sin rampa.
2. **Separación**: `NodeSpacing` (`RoadPlanEvaluator.cs:291-305`) compara con `_newStops` (`:162`, `:299`), que incluye paradas en las que la construcción no pone nodo (`BuiltStops`, `RoadPlanJunctions.cs:145-151`). El plano puede rechazar lo que la construcción aceptaría.
3. **Rama en arco (TD-478)**: **premisa falsa, comprobada por r507.** TD-478 decía que el ángulo «puede decidirse distinto que en la malla». Desde la 040, la malla de la unión sale de las mismas `JunctionBranch` que el límite: `BranchesAt` (`RoadPlanJunctions.cs:243-258`) pasa la primera cuerda muestreada, sin flecha (`SagittaMm = 0`, `JunctionPieces.cs:7`), y `JunctionBuilder.HeadingOf` (`JunctionBuilder.cs:733-750`) usa esa misma dirección. Límite y malla ya coinciden. Lo que queda es otra pregunta: si la rama debería salir por la tangente del arco (pasando la flecha a `JunctionBranch`, que `HeadingOf` ya admite). Eso cambia a la vez el límite, la plataforma y su borde con la tira, que sigue las cuerdas, así que no es un arreglo S. `[PREGUNTA: aplicada la recomendada: no se cambia aquí; CA-H061-3 fija que límite y malla usan la misma dirección (no regresión) y TD-478 se cierra como «no se da». Si el usuario quiere salida por tangente, es otra historia (M)]`
4. **Cruces y solapes en el mismo plano (TD-468)**: según el código, ya está cubierto. `PlanCrossings` (`RoadPlanTopology.cs:264-280`, de la 057) pone nodo donde se cruzan dos tramos del plano, y `PlanOverlaps` (`RoadPlanEvaluator.cs:333-344`) rechaza dos piezas del plano que se tocan. CA-H061-5 pasa a no regresión: si su test pasa, TD-468 se cierra.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada) y `logistica/caminos`. **Ensamblado**: Simulation.

## Criterios de aceptación
Unidades en metros; `min_node_spacing_m` = 2 (`data/logistics/roads/limits.jsonc:7`).
- [ ] CA-H061-1: tramo del plano C(80;100)→A(120;100)→B(120;120)→E(100;100), en rasante fija y con un desnivel entre sus extremos. E cae sobre su propio cuerpo, a 20 m de C sobre C→A, y el eje mide 88,28 m (40 + 20 + 28,28). La pieza que acaba en E recibe su rampa por la misma regla que el resto, situada por el largo recorrido (`AxisWalk`) y no por `ClosestOn`.
  - Aserción: el nivel de `LevelAt` a `junction_ramp_m`/2 (4 m) antes del final de la pieza es igual al de la pieza equivalente de una sola pasada. Esa referencia es el mismo tramo con el último vértice desplazado 3 m fuera del cuerpo, de modo que no pase junto a sí mismo.
  - Hoy falla: el `To` de esa pieza sale a 20 m (la primera pasada por E) en vez de a 88,28 m, y en su tramo final no hay rampa. Con la 066 integrada, E es además un nodo del propio trazo, y la pieza E→E tiene `From` = `To` = 20 m.
  - Si el evaluador no deja confirmar este plano (la previa no lo comprobó), el criterio se prueba sobre `RoadPlanRamps.Over` directamente, con las piezas y los largos de este caso.
- [ ] CA-H061-2: red con un camino S (0;0)→(100;0). Plano que empieza con imán en P (40;0) sobre S, sigue S hasta Q (41,5;0) y sale por (41,5;20). P solo lo alcanza la pieza que reutiliza S, así que la construcción no pone nodo en P (`BuiltStops`).
  - Aserción: el evaluador no da `node_spacing` para Q. Hoy lo da con 1500 mm (P está en `_newStops` a 1,5 m < 2 m).
  - Además, la construcción del mismo plano (`BuildRoadHandler`) pone un solo nodo nuevo, en Q.
- [ ] CA-H061-3 (no regresión, ver Contexto 3): para una rama en arco (flecha de 2 m sobre una cuerda de 10 m) que llega a una T, la dirección con la que `CompoundJunction.Merge` comprueba el ángulo es la misma con la que se dibuja la plataforma: el mismo `JunctionBranch.End`. Hoy pasa. Se escribe para que un cambio futuro no los separe.
- [ ] CA-H061-5 (TD-468, no regresión): dos tramos del mismo plano, (0;10)→(20;10) y (10;0)→(10;20), se cruzan sin unión. El plano pone un nodo en (10;10) y es confirmable, y la construcción hace lo mismo. Dos tramos solapados en línea, (0;10)→(20;10) y (5;10)→(30;10), dan `overlap`.
  - Si pasa, TD-468 se cierra y `RoadPlanTopology.cs` no se toca.
  - Si falla, se arregla en `RoadPlanTopology.cs` y el informe dice cuál de los dos casos fue.
- [ ] CA-H061-4 (no regresión: el evaluador no entra en el hash): el punto del día 1 12:00 no cambia en la partida base (`b8dd4e089ab7259d` el 2026-12-20). El test de propiedad de la 057 (`BuildRoadTests`, `Random(457)`) sigue en verde.

## Archivos
Producción: 2 seguros y hasta 4, recontados contra `main` (r507).
- src/Simulation/Roads/RoadPlanRamps.cs (`Over`, `:50-56`: recibe los largos de cada pieza en vez de buscarlos con `ClosestOn`; la previa avisa de que no basta con cambiar la función)
- src/Simulation/Roads/RoadPlanEvaluator.cs (`NodeSpacing`, `:291-305`: compara con las paradas que se construyen. Con la deuda TD-493, EXACTA de esfuerzo M: leer su disparador y decir en el informe si se cumple; no se paga aquí)
- src/Simulation/Roads/RoadPlanJunctions.cs (solo si `RampsOf` tiene que dar los largos de cada pieza a `Over`; `RampedPiece` hoy solo lleva el eje)
- src/Simulation/Roads/RoadPlanTopology.cs (solo si CA-H061-5 falla)

## Fuera de alcance
El largo en rasante fija y la partición por índice (057); el encargo al partir (060, descartada); el área contada dos veces (TD-493); la salida de una rama en arco por la tangente (ver Contexto 3).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla (práctica 7) en CA-H061-1 y CA-H061-2, y **Verde final**. CA-H061-3, CA-H061-4 y CA-H061-5 son de no regresión: se anota que pasan desde el primer momento.

## Dependencias
- Depende de: 057 (Implementada, en `main`) y **066 integrada**: la 066 cambia `PlanCrossings` y el filtro de `RoadPlanTopology.cs:146`, que es lo que comprueba CA-H061-5.
- **En serie con la 065**, porque las dos tocan `RoadPlanEvaluator.cs`. `[PREGUNTA: aplicada la recomendada: la 065 primero, porque es el defecto que ve el usuario (caminosmal4); la 061 después, sobre main con la 065 integrada]`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Basta el punto del día 1 12:00: el plano no entra en el hash.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
