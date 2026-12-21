# Historia 071: El coste del plano no cuenta dos veces el área de los cruces

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (comprobar el caso mínimo primero)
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
