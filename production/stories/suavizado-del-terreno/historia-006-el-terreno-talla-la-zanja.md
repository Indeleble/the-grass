# Historia 006: El terreno talla la zanja por píxel

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: M-L
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 6 (`godot/shaders/terrain_game.gdshader`).

## Criterios de aceptación
- [x] El terreno recibe el campo de lo excavado por teselas y el sombreador recorre el rayo hasta el talud o el fondo, y escribe la profundidad. (capturas de la escena de prueba)
- [x] Sin teselas de excavación, el terreno se dibuja igual que hoy. (`--dug-none`: 11 vistas, 0 píxeles distintos entre el sombreador y los ajustes de `main` y los de la rama, repetido tras los arreglos de la previa)
- [x] La subida de teselas respeta el tope por fotograma y no reserva sin cambios. Test antes en lo que no es sombreador. (`DugFieldUploadPumpTests`)
- [x] No se conecta al valle (historia 007): en el juego no cambia nada.
- [ ] Una escena de prueba enseña la zanja tallada; captura revisada por el usuario. (escena y capturas hechas en `production/informes/evidencias/suavizado-del-terreno-006/`; **falta que las mire el usuario**)
- [x] Revisión de `godot-shaders-specialist` antes de pasar a `Implementada`.

## Archivos
- Producción (6; la ficha preveía 5): `terrain_surface.gdshader`, `Terrain3DView.cs`, `ITerrainView.cs`, `TerrainBuildSource.cs`, `DugTileTextures.cs` (nuevo), `Presentation/View/DugFieldUploadPump.cs` (nuevo).
- Arreglos de la previa: `FieldTileTextures.cs` (nuevo) y `FieldTileSlots.cs` (antes `RoadTileSlots`), comunes a caminos y excavado; `RoadTileTextures.cs`; `DugFieldTile.cs`; `src/Game/project.godot`; `MirrorLayer.Fill` (solo Debug); el dato y la migración de la 005.
- Escena de prueba (verificación, aparte): `Game/Terrain/Trial/DugTrial.cs` y `.tscn`, `Presentation/View/DugTrialShapes.cs`.
- Tests: `DugFieldUploadPumpTests`, `DugFieldTests`, `FieldTileSlotsTests`, `TerrainViewDugTests`, `TerrainUploaderTests` (doble).

## Dependencias
005.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DugFieldUploadPumpTests" -m:1`, con la bomba en firmas): 7 de 7 fallan.
- `UploadFrame_WithMoreTilesThanTheCap_UploadsTheCapAndTheRestLater`: `System.NotImplementedException : The method or operation is not implemented.`
- `Constructor_WithoutChunksOrCap_IsRejected(chunkCount: 16, tilesPerFrameMax: 0)`: `Expected: typeof(System.ArgumentOutOfRangeException) Actual: typeof(System.NotImplementedException)`

**Fallo inicial de los arreglos de la previa**:
- `UploadFrame_OfATileThatDidNotFit_WritesItOnceALayerIsFreed`: `Assert.Equal() Failure: Collections differ … Expected: [0, 1] Actual: [0]`
- `Update_AheadOfTheEndOfAWideTrench_KeepsTheDistanceToItsEdge(widthMm: 10000)`: `Expected: 4000 Actual: 6000`
- `BaseData_TerrainView_HasTheLookOfWhatIsDug`: `Expected: … RayStepsMax = 32 … Actual: … RayStepsMax = 12`

**Verde final** (2026-12-29, tras los arreglos): `dotnet build` sin avisos, `dotnet format --verify-no-changes` limpio, `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3603 + 11322 superadas, 0 con error, 1 omitida. Sin lentas de simulación ni hash (presentación y datos de presentación).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] 6 archivos de producción más la escena de prueba, en vez de 5: la subida necesita la bomba con tope (con test) aparte del adaptador.
- [PREGUNTA: aplicada la recomendada] La escena de prueba vive en `src/Game/Terrain/Trial/` (solo editor y Debug) y sus formas en `Presentation`, porque `Game` no puede nombrar el estado de la simulación.
- `DEPTH` se escribe en todos los píxeles (se pierde el descarte temprano); se deja hasta medir en la 007. Si no cabe en 2 ms: dos sombreadores y cambio al aparecer la primera tesela.
- La pasada previa de profundidad se desactiva en todo el juego (`project.godot`): ella y la de color no compilan a la misma aritmética y dejaban píxeles sin dibujar. Con fondo magenta (`--dug-gaps`), 0 píxeles sueltos en 11 vistas. Su coste en la escena entera se mide en la 007.
- Caminos y excavado comparten `FieldTileTextures` y `FieldTileSlots`.
- La pared y el borde se pintan e iluminan según lo que el punto visto queda bajo el suelo; la normal de la pared sale de las alturas a una muestra a cada lado, no de la cámara.

## Revisión de código
`godot-shaders-specialist`, solo lectura, sobre `c13a464fb` (2026-12-29): **CON DEFECTOS** (2 serios, 2 medios, 3 menores). Revisión independiente `r1098` sobre `3e5aede64`: CON DEFECTOS (1 medio, 6 menores, 1 deuda), arreglados abajo; **falta su repaso**.

| N.º | Hallazgo | Estado |
|---|---|---|
| 1 serio | Rayo mal en la sombra del sol (cámara ortográfica) | Arreglado |
| 2 serio | Luz y sombra sobre el suelo sin excavar | Arreglado (`LIGHT_VERTEX`) |
| 3 medio | 12 pasos agotados en rayos rasantes | Arreglado (avance largo sobre el fondo plano) |
| 4 medio | Hierba y profundidad hundida donde la forma se corta | Arreglado (pared) |
| 5 menor | Fondos distintos: el rayo puede atravesar la cota interpolada | Cubierto por el 4; capturas `bottoms` y `bottoms-reversed` |
| 6 menor | Sombras de luces puntuales o de foco sin el sesgo de Godot | Pendiente: no hay ninguna en el juego; disparador: la primera |
| 7 menor | La escena no probaba rellenos, zanja honda ni sol bajo | Arreglado, también con fondos distintos |

| Previa r1098 | Arreglo |
|---|---|
| M1 tapón de una fila | Avance horizontal de 1 m como mucho y 32 pasos |
| m1 píxeles sin dibujar | Sin pasada previa ni redondeo |
| m2 luz de la pared | Normal por las alturas vecinas |
| m3 cruce de la escena | Quita las casillas ya cavadas; dos cruces con fondos distintos |
| m4 formas de prueba en Release | `#if DEBUG` |
| m5 tesela que no cabe | Se reintenta al liberarse una capa |
| m6 prueba sin teselas | Repetida con las 11 vistas |
| d1 clase repetida | `FieldTileTextures`, en su commit |

Encontrados al repetir las capturas y arreglados aquí:
- **Campo (003):** justo delante del extremo de una zanja de 10 m o más el campo perdía el alcance (`DugCells.HoldsInNearest`). Era casi todo el extremo roto de `deep`.
- **Franja gris** junto a las zanjas de más de 5,7 m de hondo: rayos que acababan bajo tierra pintados como suelo.

## Pendiente
- **Cruce con fondos distintos** (campo, 003): en las casillas comunes el suelo está en el fondo más hondo, y una forma solo vale donde el suelo está justo en el suyo; la menos honda se cierra ahí, se cavara antes o después (`bottoms`, `bottoms-reversed`). Va en otra historia, antes de la 007 (arreglo propuesto en la previa r1098). Con fondos iguales no pasa: lo que se ve en `near` es el resto normal entre dos taludes en ángulo agudo.
- Zanjas de más de 5,7 m: el campo se corta en el margen de 6 m: queda un escalón en lo alto y las esquinas salen algo dentadas. `[PREGUNTA: aplicada la recomendada, dejar el margen del spike]`.
- Sin probar junto a la zanja: caminos y hierba del sombreador (la escena no los enlaza) y la GPU (007).

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
