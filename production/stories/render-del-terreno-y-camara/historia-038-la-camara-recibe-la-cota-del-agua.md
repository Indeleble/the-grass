# Historia 038: La cámara recibe la cota del agua y elige el suelo bajo el cursor

> **Épica**: render-del-terreno-y-camara · **Estado**: Hecha (2026-12-25) · **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Origen**: hallazgos 1 y 2 (medios) de `2026-12-19-render-hecho-revision-independiente.md` (r363). (1) `CameraNode.cs:44-46` crea `WaterCeilingMirror` y no lo guarda; nadie llama a `WaterCeilingMirror.Apply` (`ValleyTerrainFeed.cs:93` solo aplica la publicación al relieve y al sustrato): las reglas «nunca bajo el agua» no actúan en el juego y ninguna ficha lo tiene asignado. (2) `CameraGestures.cs:254-263` (`GroundUnder`) usa `IWaterSurfaceView.SurfaceHeightAt`, que devuelve la mayor de 3 × 3 trozos (`WaterCeilingMirror.cs:38-56`): un techo, no la superficie bajo el cursor.
> **Especificación**: `interfaz/camara-y-controles` (aprobada), reglas 1 y 5 · **ADR**: ADR-0017 D12 (aprobado)

## Criterios de aceptación
- [x] CA-H038-1: el valle aplica cada publicación también al `WaterCeilingMirror` de la cámara; test del feed: tras una publicación con cota, `SurfaceHeightAt` la da (hoy no la recibe nunca).
- [ ] ~~CA-H038-2~~ y ~~CA-H038-3~~: movidos a la 038b (separar techo y superficie; el recuento de la r405 dio 7 archivos).
- [x] CA-H038-4: cerca de un embalse, `LowestPivotM` e `IsClear` ven la lámina y la cámara no baja por debajo (con el test que corresponda al espejo alimentado).

## Archivos
Producción: 3 (`src/Game/Valley/ValleyView.cs` crea el `WaterCeilingMirror`, se lo pasa al feed con un parámetro opcional y a `CameraNode.Attach`; `src/Game/Valley/CameraNode.cs`; `src/Presentation/View/ValleyTerrainFeed.cs`). Reclamo: `src/Game/Valley/*`, `src/Presentation/View/ValleyTerrainFeed.cs`, `tests/Presentation.Tests/*`. Nota de la r405: `Camera/` y `View/` están en `src/Presentation/`, no en `src/Game/`.

## Dependencias
Depende de: 021, 011, 019b-3 (hechas). Antes de render 026 (lámina). Registro: `hallazgos-abiertos.md` (r363).

## Evidencias
- **Fallo inicial** (`83934f70`, test con la firma opcional ya compilando): `ValleyTerrainFeedTests.Frame_APublicationWithWater_ReachesTheWaterMirrorOfTheCamera` falla por aserción: `Assert.Equal() Failure: Values differ · Expected: 0,000500000024 · Actual: null`.
- **Verde final** (`5d14eda4`, tras el refactor de la previa: `CameraNode.Attach` pide `IWaterSurfaceView`; con `main` fusionado):
  ```
  dotnet test TheGrass.sln --filter "Category!=Slow" -m:1
  Presentation.Tests: Correctas, 1873 superadas, 0 con error (Camera: 248, ValleyTerrainFeed: 9)
  Simulation.Tests:   Correctas, 8752 superadas, 0 con error
  dotnet build src/Game: 0 advertencias · dotnet format --verify-no-changes: limpio
  comprobar-premisas (src/Presentation/View, src/Game/Valley): sin hallazgos
  ```
- CA-H038-4: el comportamiento de `LowestPivotM`/`IsClear` con el espejo alimentado ya lo cubren `WaterCeilingMirrorTests.Camera_OverWater_StaysAboveTheSurfaceAndItsPivotIsOnIt` y `Camera_OverWaterThatRises_StaysAboveItInEveryFrame` (en verde); lo que faltaba era alimentarlo en el juego, que hace CA-H038-1 (un solo espejo, compartido por el feed y la cámara).
- **Capturas: PENDIENTES de revisión del usuario** (no hechas). Qué mirar: con un embalse, la cámara no baja por debajo de la lámina. Hoy la lámina aún no se dibuja (render 026).

## Revisión de código
Autorrevisión (la independiente previa a la integración queda para la principal). Cambio mínimo: `ValleyTerrainFeed` recibe un `WaterCeilingMirror?` opcional y le aplica cada publicación (sin reservas por fotograma); `ValleyView` crea un único espejo y lo reparte al feed y a `CameraNode.Attach`, que deja de crear el suyo. Sin lógica de juego en `src/Game`, sin números de diseño, sin Godot en `Presentation`. Sin hallazgos. Pendiente en la 038b: el espejo sigue devolviendo el techo 3 × 3 (CA-2 y CA-3).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
