# Historia 143: Al borrar una rama, los dos tramos que quedan se unen

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Borrador (falta `qa-tester`, es núcleo) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: previa r865, H10: `DeleteSegmentHandler` no lo hace
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 15, penúltimos puntos · **ADR**: ADR-0003, ADR-0016 (aprobados)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## Criterios de aceptación
- [ ] CA-H143-1: tras eliminar un tramo (o un nodo, 137) queda un nodo con dos tramos terminados del mismo tipo y ancho: el nodo se quita y los dos se unen en uno, conservando sus primitivas y cotas.
- [ ] CA-H143-2: con tipos o anchos distintos, el nodo se queda.
- [ ] CA-H143-3: un nodo de curva no se une.
- [ ] CA-H143-4: mismo hash en dos ejecuciones y tras guardar y cargar.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Con la obra de alguno sin terminar el nodo se queda (una orden de obra no se funde con otra, D78).

## Archivos (≤ 3, recontar al empezar)
`src/Simulation/Roads/EditRoadHandlers.cs`, `DeleteNodeHandler.cs`, `RoadNetwork.cs`.
Tests: `tests/Simulation.Tests/Roads/DeleteMergeTests.cs` (nuevo).

## Dependencias
137. No bloquea el borrado en pantalla: sin ella queda un nodo de más.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
