# Historia 006: El terreno talla la zanja por píxel

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Implementada
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: M-L
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 6 (`godot/shaders/terrain_game.gdshader`).

## Criterios de aceptación
- [x] El terreno recibe el campo de lo excavado por teselas y el sombreador recorre el rayo hasta el talud o el fondo, y escribe la profundidad. (capturas de la escena de prueba)
- [x] Sin teselas de excavación, el terreno se dibuja igual que hoy. (`--dug-none`: cinco vistas idénticas píxel a píxel al sombreador anterior)
- [x] La subida de teselas respeta el tope por fotograma y no reserva sin cambios. Test antes en lo que no es sombreador. (`DugFieldUploadPumpTests`)
- [x] No se conecta al valle (historia 007): en el juego no cambia nada.
- [ ] Una escena de prueba enseña la zanja tallada; captura revisada por el usuario. (escena y capturas hechas en `production/informes/evidencias/suavizado-del-terreno-006/`; **falta que las mire el usuario**)
- [x] Revisión de `godot-shaders-specialist` antes de pasar a `Implementada`.

## Archivos
- Producción (6; la ficha preveía 5): `terrain_surface.gdshader`, `Terrain3DView.cs`, `ITerrainView.cs`, `TerrainBuildSource.cs`, `DugTileTextures.cs` (nuevo), `Presentation/View/DugFieldUploadPump.cs` (nuevo).
- Escena de prueba (verificación, aparte): `Game/Terrain/Trial/DugTrial.cs` y `.tscn`, `Presentation/View/DugTrialShapes.cs`.
- Tests: `DugFieldUploadPumpTests`, `TerrainUploaderTests` (doble).

## Dependencias
005.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DugFieldUploadPumpTests" -m:1`, con la bomba en firmas): 7 de 7 fallan.
- `UploadFrame_WithMoreTilesThanTheCap_UploadsTheCapAndTheRestLater`: `System.NotImplementedException : The method or operation is not implemented.`
- `Constructor_WithoutChunksOrCap_IsRejected(chunkCount: 16, tilesPerFrameMax: 0)`: `Expected: typeof(System.ArgumentOutOfRangeException) Actual: typeof(System.NotImplementedException)`

**Verde final** (2026-12-29): `dotnet build TheGrass.sln` sin avisos, `dotnet format --verify-no-changes` limpio, `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3599 + 11322 superadas, 0 con error, 1 omitida. Sin lentas de simulación ni hash (presentación y datos de presentación).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] 6 archivos de producción más la escena de prueba, en vez de 5: la subida necesita la bomba con tope (con test) aparte del adaptador.
- [PREGUNTA: aplicada la recomendada] La escena de prueba vive en `src/Game/Terrain/Trial/` (solo editor y Debug) y sus formas en `Presentation`, porque `Game` no puede nombrar el estado de la simulación.
- `DEPTH` se escribe en todos los píxeles (se pierde el descarte temprano); se deja hasta medir en la 007. Si no cabe en 2 ms: dos sombreadores y cambio al aparecer la primera tesela.
- La profundidad se redondea a 1 cm a lo largo del rayo (`DUG_DEPTH_GRID_M`): la pasada previa de profundidad y la de color no compilan a la misma aritmética y dejaban píxeles sin dibujar. Comprobado desactivando la pasada previa.
- Las teselas residentes reutilizan `RoadTileSlots`; el aviso de «no caben» es propio.

## Revisión de código
`godot-shaders-specialist`, solo lectura, sobre `c13a464fb` (2026-12-29): **CON DEFECTOS** (2 serios, 2 medios, 3 menores). Falta la revisión independiente antes de integrar, también de los arreglos (`b1d16ac97`, que el especialista no ha visto).

| N.º | Hallazgo | Estado |
|---|---|---|
| 1 serio | Rayo mal en la sombra del sol (cámara ortográfica) | Arreglado |
| 2 serio | Luz y sombra sobre el suelo sin excavar | Arreglado (`LIGHT_VERTEX`) |
| 3 medio | 12 pasos agotados en rayos rasantes | Arreglado (avance largo sobre el fondo plano) |
| 4 medio | Hierba y profundidad hundida donde la forma se corta | Arreglado (pared) |
| 5 menor | Fondos distintos: el rayo puede atravesar la cota interpolada | Cubierto por el 4; sin captura con fondos distintos |
| 6 menor | Sombras de luces puntuales o de foco sin el sesgo de Godot | Pendiente: no hay ninguna en el juego; disparador: la primera |
| 7 menor | La escena no probaba rellenos, zanja honda ni sol bajo | Arreglado; faltan fondos distintos (hace falta una publicación de relieve) |

## Pendiente
- **Cruce** (campo, 003): la zanja cavada antes pierde dos cuñas junto a la que la cruza. Es la regla «en las casillas de un encargo posterior la forma anterior no vale»; hay que resolverlo antes de la 007.
- Zanjas de más de 5,7 m: el campo se corta en el margen de 6 m y el extremo sale dentado. `[PREGUNTA: aplicada la recomendada, dejar el margen del spike]`.
- Sin probar junto a la zanja: caminos y hierba del sombreador (la escena no los enlaza) y la GPU (007).

