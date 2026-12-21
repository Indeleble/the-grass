# Historia 071: El coste del plano no cuenta dos veces el área de los cruces

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Rama**: sesion/r536-071
> **Capa**: Simulación (superficie y evaluador del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: deuda TD-493 (caminos 010a y 010b-3). El área de los cruces y las celdas compartidas entre partes se cuentan dos veces: el plano muestra más trabajo (`road_work`) del que piden los encargos. **Disparador cumplido** (r527/061, previa r528): el panel de la herramienta muestra `road_work` desde la 017b (`ToolPanel.cs:70`, 2026-12-19).
**Qué hace**: el trabajo que muestra el plano es el que piden los encargos: cada celda se cuenta una vez aunque la compartan dos partes o un cruce.
**Premisa a verificar (lección de la 060)**: un test con dos partes que se cruzan debe mostrar en `main` un trabajo mayor que el de los encargos. Si ya coinciden, se descarta con el motivo escrito.

## Criterios de aceptación
- [ ] CA-H071-1: dos partes que se cruzan dan un `road_work` igual a la suma de los encargos sin doble conteo (fallo inicial: el área del cruce sale dos veces).
- [ ] CA-H071-2: celdas compartidas entre partes contadas una vez.
- [ ] CA-H071-3: un plano sin cruces no cambia.
- [ ] CA-H071-4: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (a recontar contra `main`, ≤ 5): `src/Simulation/Roads/RoadPlanSurface.cs`, `src/Simulation/Roads/RoadPlanEvaluator.cs`.

## Fuera de alcance
La pantalla que muestra el coste (017b, ya hecha).

## Dependencias
- Depende de: 061 integrada (mismo `RoadPlanEvaluator.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Premisa (comprobada en `main`, 9743709b)
Test de prueba con el puerto real de terraformación (`BuildRoadTests.Game`): X de 80 m y 40 m por 4 m sobre una ladera de 10°. El plano muestra 1 137 139 200 ms; el área de la unión (464 m² a 0,5 h/m²) más el trabajo de los encargos confirmados da 1 108 313 280 ms. Sobran 28 825 920 ms:
- **28 800 000 ms (8 h), el área del cruce contada dos veces** (16 m²): llega al jugador, porque el panel suma `road_work` (`ToolPanel.cs:70`), que el evaluador añade por tramo (`RoadPlanEvaluator.cs:51`).
- **25 920 ms (26 s), celdas de terraformación compartidas entre partes**: el segundo encargo de un mismo camino se salta lo que ya planifica el primero (`WorkOrderValidation.OwnCells`), pero el plano pregunta por cada parte como si no hubiera otras.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BuildRoadTests.Preview_OfA" -m:1`), en terreno llano, sin encargos:
```
Preview_OfAJunction_ShowsTheAreaItsPiecesShareOnce(branchStartZ: 80000, areaM2: 464) [FAIL]
Expected: 835200000
Actual:   864000000
Preview_OfAJunction_ShowsTheAreaItsPiecesShareOnce(branchStartZ: 100000, areaM2: 392) [FAIL]
Expected: 705600000
Actual:   720000000
```
La X cobra 480 m² en vez de 464 y la T, 400 en vez de 392. `Preview_OfASectionOnASlope_ShowsItsAreaAndTheWorkOfItsOrder` (CA-H071-3) ya pasa: protege el plano sin cruces.
