# Historia 106: El hilo de la vista previa tiene dueño obligatorio

> **Épica**: herramientas-de-trazado · **Estado**: En curso (r980-106; r856: 105 y r747 en `main`; en serie con 079b-5, que también toca `RoadPlanController.cs`) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A4 de `triaje-deuda-y-errores-2026-12-24.md` (S3, P63-1). **Paga**: sin TD (hallazgo S3, P63-1); de TD-368, solo la parte del `global using` (CA-H106-4). TD-368 sigue `Abierta` en «Espera», con el falso fallo por un `using` como único disparador
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Consulta de la vista previa» · **ADR**: ADR-0016 (aprobado), D7
> **Cambia la simulación**: no.

## Defecto comprobado en el código
`PreviewWorker.Shared` sigue siendo el valor por defecto: `ThreadPreviewExecutor.cs:72` y `:278-281` (constructor sin parámetros), `PlanMarkModel.cs:63` (`worker ?? PreviewWorker.Shared`), y `RoadPlanController.cs:23` y `TerrainPlanController.cs:26` (`NewExecutor` por defecto `new ThreadPreviewExecutor()`). Comprobado por r788 contra `af97825f` y de nuevo por r856 contra `42b37fe0`, sin ejecutar.

## Criterios de aceptación
- [ ] CA-H106-1: crear `PlanMarkModel(plan, rules)` con reglas con tipos y sin hilo lanza `ArgumentNullException`. Hoy falla: usa `Shared`. Sin reglas (`new PlanMarkModel(plan)`, que no corta piezas) sigue sin pedir hilo.
- [ ] CA-H106-2: `new RoadPlanController` (con reglas con tipos) y `new TerrainPlanController` con un mundo sin `NewExecutor` lanzan `ArgumentException`. Hoy falla: usan el constructor sin parámetros. `NewExecutor` pasa a ser anulable y se comprueba en el controlador, no `required`: `HostedGame.cs` crea el mundo de caminos sin él y `ValleyView.cs` lo añade con `with`.
- [ ] CA-H106-3: no queda `PreviewWorker.Shared` ni el constructor sin parámetros de `ThreadPreviewExecutor`; los tests que lo usaban (`PreviewQueryTests`, y los que montan un controlador con `game.RoadWorld`, como `PausedRoadToolFeedTests`) dan el suyo.
- [ ] CA-H106-4 (TD-368, solo test): `ArchitectureTests` falla si algún archivo de `src/Game` declara un `global using`. Hoy no hay ninguno: se comprueba que falla con uno temporal y se anota.

`ValleyView.cs:258, 283, 331` ya da el ejecutor o el hilo: `HostedGame.cs` (lista del triaje) no cambia.

## Archivos (4)
`Presentation/Tools/ThreadPreviewExecutor.cs`, `Presentation/Tools/PlanMarkModel.cs`, `Presentation/Tools/RoadPlanController.cs`, `Presentation/Tools/TerrainPlanController.cs`.

## Dependencias
Ninguna abierta. En serie con 079b-5 (`RoadPlanController.cs`).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMarkModelTests|FullyQualifiedName~PreviewQueryTests|FullyQualifiedName~PlanControllerTests"`, 4 fallan y 120 pasan:
- `PlanMarkModelTests.AModelThatCutsPieces_IsRefusedWithNoWorker`: `Assert.Throws() Failure: No exception was thrown` (`ArgumentNullException`).
- `RoadPlanControllerTests.AWorldWithRoadTypesAndNoExecutor_IsRefused` y `TerrainPlanControllerTests.AWorldWithNoExecutor_IsRefused`: `No exception was thrown` (`ArgumentException`).
- `PreviewQueryTests.NoWorker_IsSharedByDefault`: `Assert.Null() Failure`, `Actual: PreviewWorker Shared`.
- CA-H106-4, con un `src/Game/TempGlobalUsing106.cs` temporal (`global using System.Text;`, borrado después): `ArchitectureTests.Game_DeclaresNoGlobalUsingInItsSources`, `Collection: ["TempGlobalUsing106.cs"]`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
