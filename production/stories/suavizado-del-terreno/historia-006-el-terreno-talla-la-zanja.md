# Historia 006: El terreno talla la zanja por píxel

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: En curso
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: M-L
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 6 (`godot/shaders/terrain_game.gdshader`).

## Criterios de aceptación
- [ ] El terreno recibe el campo de lo excavado por teselas y el sombreador recorre el rayo hasta el talud o el fondo, y escribe la profundidad.
- [ ] Sin teselas de excavación, el terreno se dibuja igual que hoy.
- [ ] La subida de teselas respeta el tope por fotograma y no reserva sin cambios. Test antes en lo que no es sombreador.
- [ ] No se conecta al valle (historia 007): en el juego no cambia nada.
- [ ] Una escena de prueba enseña la zanja tallada; captura revisada por el usuario.
- [ ] Revisión de `godot-shaders-specialist` antes de pasar a `Implementada`.

## Archivos (hasta 5)
`terrain_surface.gdshader`, `Terrain3DView`, `ITerrainView`, texturas y enlace nuevos.

## Dependencias
005.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DugFieldUploadPumpTests" -m:1`, con la bomba en firmas): 7 de 7 fallan.
- `UploadFrame_WithMoreTilesThanTheCap_UploadsTheCapAndTheRestLater`: `System.NotImplementedException : The method or operation is not implemented.`
- `Constructor_WithoutChunksOrCap_IsRejected(chunkCount: 16, tilesPerFrameMax: 0)`: `Expected: typeof(System.ArgumentOutOfRangeException) Actual: typeof(System.NotImplementedException)`

