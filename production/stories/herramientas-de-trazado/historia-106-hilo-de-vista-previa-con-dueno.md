# Historia 106: El hilo de la vista previa tiene dueño obligatorio

> **Épica**: herramientas-de-trazado · **Estado**: Bloqueada (por la rama `sesion/r747-errores-herramientas`, que toca `PlanMarkModel.cs`, y por la 105, mismos controladores) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A4 de `triaje-deuda-y-errores-2026-12-24.md` (S3, P63-1). **Paga**: sin TD (hallazgo)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Consulta de la vista previa» · **ADR**: ADR-0016 (aprobado), D7
> **Cambia la simulación**: no.

## Defecto comprobado en el código
`PreviewWorker.Shared` sigue siendo el valor por defecto: `ThreadPreviewExecutor.cs:72` y `:278-281` (constructor sin parámetros), `PlanMarkModel.cs:86` (`worker ?? PreviewWorker.Shared`), y `RoadPlanController.cs:20` y `TerrainPlanController.cs:26` (`NewExecutor` por defecto `new ThreadPreviewExecutor()`).

## Criterios de aceptación
- [ ] CA-H106-1: crear `PlanMarkModel(plan, rules)` sin hilo lanza una excepción. Hoy falla: usa `Shared`.
- [ ] CA-H106-2: construir una herramienta sin `NewExecutor` lanza. Hoy falla: usa el constructor sin parámetros.
- [ ] CA-H106-3: no queda `PreviewWorker.Shared` ni constructor sin parámetros; `PreviewQueryTests` usa un hilo propio.

`ValleyView.cs:230,255,301` ya da el ejecutor o el hilo: `HostedGame.cs` (lista del triaje) no cambia.

## Archivos (4)
`Presentation/Tools/ThreadPreviewExecutor.cs`, `Presentation/Tools/PlanMarkModel.cs`, `Presentation/Tools/RoadPlanController.cs`, `Presentation/Tools/TerrainPlanController.cs`.

## Dependencias
r747 integrada y 105 hecha.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
