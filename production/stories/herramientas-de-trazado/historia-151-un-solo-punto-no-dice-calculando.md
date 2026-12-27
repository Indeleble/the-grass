# Historia 151: Con un solo punto, el panel no se queda en «Calculando…»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: informe r951-097 (2026-12-27), defecto anterior: con un solo punto, `RoadToolFeed.cs:92` lo da por «calculando» y `RoadPlanController.cs:214` no pide nada sin un tramo
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada)

## Criterios de aceptación
- [x] CA-H151-1: con un plano de caminos sin ningún tramo (un solo punto), el panel no dice «Calculando…» ni muestra un resumen; con el segundo punto se calcula como hoy. Test antes, con aserción que falla. (`APlanOfASinglePoint_IsNotCalculating_AndHasNoSummary_UntilTheSecondPoint`)
- [x] CA-H151-2: lo mismo si el plano se queda sin tramos al deshacer. (`APlanUndoneToASinglePoint_IsNotCalculating_AndLosesItsSummary`)
- [x] CA-H151-3: comprobar si Terreno tiene el mismo caso y, si lo tiene, arreglarlo aquí. No lo tiene. (`TerrainToolFeedTests.APlanOfASinglePoint_IsNotCalculating_AndHasNoSummary`)

## Archivos (≤ 3)
`src/Presentation/Tools/RoadToolFeed.cs` y, si hace falta, `RoadPlanController.cs` o el de terreno, con sus tests.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~SinglePoint"`):
```
RoadToolFeedTests.APlanOfASinglePoint_IsNotCalculating_AndHasNoSummary_UntilTheSecondPoint: Assert.False() Failure  Expected: False  Actual: True
RoadToolFeedTests.APlanUndoneToASinglePoint_IsNotCalculating_AndLosesItsSummary: Assert.False() Failure  Expected: False  Actual: True
Con error: 2, Superado: 3, Total: 5
```
CA-H151-3: `TerrainToolFeedTests.APlanOfASinglePoint_IsNotCalculating_AndHasNoSummary` pasa sin cambiar código: Terreno no tiene el caso (`TerrainPlanController.HasEvaluatedPlan` ya exige dos puntos).

**Verde final** (commit `fc6179c7a`): `dotnet build TheGrass.sln` 0 advertencias; `dotnet format --verify-no-changes` sin cambios; `dotnet test tests/Presentation.Tests` (todas) 3020 pasan, 0 fallan; `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3007 y Simulation 10730 pasan, 1 omitida, 0 fallan. Sin cambios en simulación ni `data/`: sin soak. Después, `ea83a23eb` quita un `using` sin uso de `TerrainToolFeedTests` (sus 16 tests pasan).

**Decisión propia:** `[PREGUNTA: aplicada la recomendada]` sin reglas de caminos no se evalúa nada, así que el panel tampoco dice «Calculando…» (`RoadPlanController.HasSections`).

## Revisión de código
Autorrevisión sobre `fc6179c7a`: **APROBADA**, sin hallazgos. Revisión independiente r959 (`previa-r958-151.md`, punta `4301d896a`): CON DEFECTOS, un hallazgo menor (sin test para «sin reglas no se calcula»); arreglado por la vía corta con `Assert.False(HasSections)` en `Confirm_WithNoRules_IsAFailedQuery_AndSendsNothing` (`RoadPlanControllerTests`, 29 pasan). El repaso queda pendiente. Solo presentación; `HasSections` usa el mismo ensamblado que la consulta, guardado por versión del plano (un fotograma sin cambios sigue sin reservar memoria: `AFrameWithNothingNew_ChangesNothing_AndAllocatesNothing`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
