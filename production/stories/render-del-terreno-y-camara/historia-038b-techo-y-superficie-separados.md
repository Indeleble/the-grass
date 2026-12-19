# Historia 038b: La cámara separa el techo del agua de la superficie bajo el cursor

> **Épica**: render-del-terreno-y-camara · **Estado**: Implementada · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: segunda mitad de la 038, partida por el recuento de la sesión r405 (7 archivos de producción contra `main`). Hallazgo 2 (medio) de `2026-12-19-render-hecho-revision-independiente.md` (r363).
> **Especificación**: `interfaz/camara-y-controles` (aprobada), reglas 1 y 5 · **ADR**: ADR-0017 D12 (aprobado)

## Criterios de aceptación
- [x] CA-H038b-1: el puerto separa el techo (`CeilingAt`, para `LineOfSight`) de la superficie bajo un punto (`SurfaceAt`, la del trozo propio, o nula mientras no haya agua por celda); `GroundUnder` usa la segunda. `LineOfSight` pasa de `SurfaceHeightAt` a `CeilingAt`.
- [x] CA-H038b-2: test de gestos: con agua más alta en un trozo vecino, el punto elegido por el arrastre, la rueda y la marca de la órbita está en el suelo, no flotando sobre la orilla.
- [x] CA-H038b-3: los dobles de test (`DryGround`, `FakeWater` en `CameraConstraintsTests.cs`; `Dry` en `CameraControllerTests.cs`) se adaptan a la interfaz nueva.

## Archivos
Producción: 4 (`src/Presentation/Camera/IWaterSurfaceView.cs`, `src/Presentation/View/WaterCeilingMirror.cs`, `src/Presentation/Camera/LineOfSight.cs`, `src/Presentation/Camera/CameraGestures.cs`). Los tests no cuentan. Reclamo: `src/Presentation/Camera/*`, `src/Presentation/View/WaterCeilingMirror.cs`, `tests/Presentation.Tests/*`. Nota de la r405: las rutas reales son `src/Presentation/`, no `src/Game/`.

## Dependencias
Depende de: 038 (alimenta el espejo). Antes de render 026 (lámina). Registro: `hallazgos-abiertos.md` (r363).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
- **Fallo inicial** (commit `ee1bf9c2`, firmas que compilan: `CeilingAt` y `SurfaceAt` en el puerto, dobles adaptados): `CaH038b2_RightDrag_WithHigherWaterNextDoor_GrabsTheGround` falla con `Assert.Equal() Failure: Values are not within tolerance 1 · Expected: 900 · Actual: 875,22` (agarra un punto flotando a 10 m) y `CaH038b2_OrbitMark_WithHigherWaterNextDoor_IsOnTheGround` con `Expected: 0 · Actual: 10`.
- **Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation.Tests 1875/1875, Simulation.Tests 8752/8752; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos.
- **Capturas**: PENDIENTES de revisión del usuario (orilla con agua más alta en el trozo vecino: agarrar, orbitar y hacer zoom sobre la orilla).
- Nota sobre la rueda (CA-H038b-2): no hay test propio. Probé uno (rueda con techo vecino frente a tierra seca) y no discrimina: el techo del rig altera la altura del pivote en ambas escenas. La rueda comparte `GroundUnder` con el arrastre y la órbita, que sí lo cubren.
- Decisión: `WaterCeilingMirror.SurfaceAt` devuelve siempre null (no hay agua por celda); mientras tanto el cursor coge el suelo también sobre el agua (regla 1 queda a la espera del agua por celda).

## Revisión de código
Autorrevisión (sin subagentes): 4 archivos de producción, el puerto separa dos preguntas distintas y cada consumidor usa la suya (`LineOfSight` el techo, `GroundUnder` la superficie). Sin números de diseño, sin Godot, sin asignaciones nuevas. Hallazgos: ninguno. Falta la revisión independiente previa a la integración.
