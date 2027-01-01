# Historia 106: El hilo de la vista previa tiene dueño obligatorio

> **Épica**: herramientas-de-trazado · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A4 de `triaje-deuda-y-errores-2026-12-24.md` (S3, P63-1). **Paga**: sin TD (hallazgo S3, P63-1); de TD-368, solo la parte del `global using` (CA-H106-4). TD-368 está `Cerrada` (la pagó la 147); CA-H106-4 se mantiene como norma: prohíbe todo `global using` en `Game`, no solo los de la Simulación
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Consulta de la vista previa» · **ADR**: ADR-0016 (aprobado), D7
> **Cambia la simulación**: no.

## Defecto comprobado en el código
`PreviewWorker.Shared` sigue siendo el valor por defecto: `ThreadPreviewExecutor.cs:72` y `:278-281` (constructor sin parámetros), `PlanMarkModel.cs:63` (`worker ?? PreviewWorker.Shared`), y `RoadPlanController.cs:23` y `TerrainPlanController.cs:26` (`NewExecutor` por defecto `new ThreadPreviewExecutor()`). Comprobado por r788 contra `af97825f` y de nuevo por r856 contra `42b37fe0`, sin ejecutar.

## Criterios de aceptación
- [x] CA-H106-1: crear `PlanMarkModel(plan, rules)` con reglas con tipos y sin hilo lanza `ArgumentNullException`. Hoy falla: usa `Shared`. Sin reglas (`new PlanMarkModel(plan)`, que no corta piezas) sigue sin pedir hilo.
- [x] CA-H106-2: `new RoadPlanController` (con reglas con tipos) y `new TerrainPlanController` con un mundo sin `NewExecutor` lanzan `ArgumentException`. Hoy falla: usan el constructor sin parámetros. `NewExecutor` pasa a ser anulable y se comprueba en el controlador, no `required`: `HostedGame.cs` crea el mundo de caminos sin él y `ValleyView.cs` lo añade con `with`.
- [x] CA-H106-3: no queda `PreviewWorker.Shared` ni el constructor sin parámetros de `ThreadPreviewExecutor`; los tests que lo usaban (`PreviewQueryTests`, y los que montan un controlador con `game.RoadWorld`, como `PausedRoadToolFeedTests`) dan el suyo.
- [x] CA-H106-4 (TD-368, solo test): `ArchitectureTests` falla si algún archivo de `src/Game` declara un `global using`. Hoy no hay ninguno: se comprueba que falla con uno temporal y se anota.

`ValleyTools.cs` (antes `ValleyView.cs`; comprobado por r980-106 contra `cf08dc6bd`, tras la 089b2) ya da el ejecutor o el hilo en los dos mundos y en `PlanMarkModel`: `HostedGame.cs` (lista del triaje) no cambia.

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
**Verde final** (lo rellena /dev-story), sobre `db236dd28`: `dotnet build TheGrass.sln` sin avisos; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3090 de Presentation y 10804 de Simulation pasan, 1 omitido, 0 fallan; lentas de `Tools` y `Hosting` de Presentation en Release: 13 pasan. Sin SimCli ni soak: no cambia la simulación.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión de r980-106; falta la revisión independiente) · Archivos: los 4 de `## Archivos` y sus tests, commits `608e70037` y `db236dd28`
Sin cambios obligatorios ni sugerencias.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
