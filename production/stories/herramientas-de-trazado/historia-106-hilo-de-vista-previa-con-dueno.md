# Historia 106: El hilo de la vista previa tiene dueño obligatorio

> **Épica**: herramientas-de-trazado · **Estado**: Bloqueada (por la 105, rama `r774-herramientas-105-104` sin integrar, que toca los dos controladores; r747 ya está en `main`) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A4 de `triaje-deuda-y-errores-2026-12-24.md` (S3, P63-1). **Paga**: sin TD (hallazgo)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Consulta de la vista previa» · **ADR**: ADR-0016 (aprobado), D7
> **Cambia la simulación**: no.

## Defecto comprobado en el código
`PreviewWorker.Shared` sigue siendo el valor por defecto: `ThreadPreviewExecutor.cs:72` y `:278-281` (constructor sin parámetros), `PlanMarkModel.cs:63` (`worker ?? PreviewWorker.Shared`), y `RoadPlanController.cs:20` y `TerrainPlanController.cs:26` (`NewExecutor` por defecto `new ThreadPreviewExecutor()`). Comprobado por r788 contra `af97825f`, sin ejecutar.

## Criterios de aceptación
- [ ] CA-H106-1: crear `PlanMarkModel(plan, rules)` con reglas con tipos y sin hilo lanza `ArgumentNullException`. Hoy falla: usa `Shared`. Sin reglas (`new PlanMarkModel(plan)`, que no corta piezas) sigue sin pedir hilo.
- [ ] CA-H106-2: `new RoadPlanController` (con reglas con tipos) y `new TerrainPlanController` con un mundo sin `NewExecutor` lanzan `ArgumentException`. Hoy falla: usan el constructor sin parámetros. `NewExecutor` pasa a ser anulable y se comprueba en el controlador, no `required`: `HostedGame.cs` crea el mundo de caminos sin él y `ValleyView.cs` lo añade con `with`.
- [ ] CA-H106-3: no queda `PreviewWorker.Shared` ni el constructor sin parámetros de `ThreadPreviewExecutor`; los tests que lo usaban (`PreviewQueryTests`, y los que montan un controlador con `game.RoadWorld`, como `PausedRoadToolFeedTests`) dan el suyo.

`ValleyView.cs:257, 282, 330` ya da el ejecutor o el hilo: `HostedGame.cs` (lista del triaje) no cambia.

## Archivos (4)
`Presentation/Tools/ThreadPreviewExecutor.cs`, `Presentation/Tools/PlanMarkModel.cs`, `Presentation/Tools/RoadPlanController.cs`, `Presentation/Tools/TerrainPlanController.cs`.

## Dependencias
105 integrada (r747 ya lo está).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
