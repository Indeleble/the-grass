---
titulo: Revisión independiente previa de r405-render-038
sistema: interfaz/camara-y-controles
estado: borrador
fecha: 2026-12-19
relacionados:
  - production/stories/render-del-terreno-y-camara/historia-038-la-camara-recibe-la-cota-del-agua.md
  - production/informes/revisiones/2026-12-19-render-hecho-revision-independiente.md
---

# Previa de `sesion/r405-render-038` (historia 038)

Revisor: r407-previa-r405 (Opus, solo lectura). Diff `main...sesion/r405-render-038`, 3 commits (83934f70..926cf715). Repaso: r415-repaso-r405 (`5d14eda4`, `2658d0d8`).
Alcance: CA-H038-1 y CA-H038-4. CA-H038-2 y 3 son de la 038b y no cuentan como hallazgo.

## Filtro sin modelo
- `comprobar-premisas.ps1 -Ruta src/Presentation`: sin hallazgos. `-Ruta src/Game/Valley`: sin hallazgos. (Pasado sobre el árbol de `main`; las 7 líneas de producción de la rama no añaden `DateTime`, `Random`, `GetHashCode` ni Godot.)
- `comprobar-historia.ps1 -Rama sesion/r405-render-038`: 1 historia, sin problemas.
- Verde: el de la ficha (`65cce58b`, rápidas en verde, build sin warnings, format limpio). No se ha compilado ni se han pasado tests.

## Comprobaciones
1. **Un único espejo.** `ValleyView.cs:108` crea el único `WaterCeilingMirror` y lo pasa al feed (`:109`) y a `CameraNode.Attach` (`:113`). `CameraNode.cs:46` ya no crea uno propio. `git grep "new WaterCeilingMirror("` en `src/` solo da `ValleyView.cs:108`. No queda ninguna instancia huérfana. Correcto.
2. **Feed.** `ValleyTerrainFeed.cs:95` aplica la publicación al espejo justo después de `_mirror.Apply` y antes de `Release`, dentro del `try`. La publicación todavía es válida en ese momento, así que el orden es correcto. Con `water` nulo, `?.` no hace nada. Los únicos montajes sin espejo son el `_feed` de los tests, que no tiene cámara, así que es inocuo. En cuanto al hilo, `Frame` corre en `ValleyView._Process` y la cámara lee en `CameraNode._Process`: los dos van en el hilo principal. El retraso de un fotograma como mucho es el mismo que ya está documentado en `ValleyView.cs:76` para el foco. `WaterCeilingMirror.Apply` borra todo en cada publicación, y eso es coherente: `WaterCeilingPublisher` publica filas de estado, que salen también en `PublishBetweenSteps` (StateOnly), así que una publicación sin agua significa de verdad que no hay agua.
   El test (`ValleyTerrainFeedTests.cs:148-158`) no es vacuo. La fila `ChunkWaterCeilingRow(2, 5)` del montaje produce 0,0005 m en el centro del trozo 2 (40, 8) de un diseño de 3 × 2 trozos que cuadra con los 6 trozos del montaje. Sin el `Apply`, da `null` (fallo inicial anotado). Los únicos vecinos 3 × 3 del trozo 2 están secos, así que el techo no enmascara nada.
3. **CA-H038-4.** `WaterCeilingMirrorTests.Camera_OverWater_*` (`:100-130`) no rellenan el espejo a mano. Lo alimentan con una `StepPublication` real de `PublisherRegistry` + `WaterCeilingPublisher` mediante `_water.Apply(publication)`, la misma llamada y el mismo tipo de publicación que ahora hace el feed. Pasan por `Resolve`, que usa `LowestPivotM` (`CameraConstraints.cs:91,190`) e `IsClear` (`:219`) a través de `_sight.LevelAt`. La cadena queda cubierta en tres tramos: feed → `Apply` (test nuevo), publicación → espejo → cámara (tests existentes) y la misma instancia compartida (lectura de `ValleyView`, que es cableado Godot y no se puede probar de forma unitaria). **No es hallazgo.** Un test de cruce feed → `CameraConstraints` solo repetiría la composición.
4. **TDD y forma.** `83934f70` (test con la firma opcional que ya compila) va antes que `65cce58b` (`_water?.Apply`), y el fallo inicial es de aserción. Hay 3 archivos de producción. No hay números de diseño. `Camera/` no se toca y `View/` sigue sin Godot. El comentario de `CameraNode.cs:44` explica el porqué.
5. **Ficha.** `Estado: Implementada`, con Evidencias (Fallo inicial y Verde final), `## Revisión de código` y las capturas marcadas PENDIENTES con «qué mirar». La lámina no se dibuja hasta render 026. Está correcta.

## Hallazgos

### 1. Menor: `CameraNode.Attach` pide la clase concreta en vez de la abstracción
- `src/Game/Valley/CameraNode.cs:38`: `Attach(..., WaterCeilingMirror water, ...)`. La cámara solo lo pasa a `CameraWorld`, que pide `IWaterSurfaceView` (`CameraController.cs:12`). Solo el feed necesita la clase concreta (por `Apply`).
- Escenario: en la 038b, `GroundUnder` necesitará la superficie bajo el cursor. Si llega otra implementación (separar techo y superficie) o un doble, `Attach` obliga a cambiar la firma, o a que la cámara vea `Apply` y pueda alimentar el espejo por su cuenta. Incumple «dependencias hacia abstracciones» de `CLAUDE.md`.
- Arreglo: tipar el parámetro como `IWaterSurfaceView`. Es un refactor de firma sin cambio de comportamiento: va en un commit `refactor(...)` aparte y no necesita test nuevo.
- **Estado: CERRADO** (repaso de r415, abajo).

## Repaso (r415-repaso-r405, Opus, solo lectura, sin compilar)
Commits revisados: `5d14eda4` (refactor) y `2658d0d8` (ficha).
- **Solo la firma.** `5d14eda4` cambia una única línea (`CameraNode.cs:38`, `WaterCeilingMirror` → `IWaterSurfaceView`). El cuerpo solo pasa `water` a `CameraWorld` (`:46`), que ya pedía la interfaz, así que no se pierde nada que expusiera solo la clase concreta. `using TheGrass.Presentation.View` sigue haciendo falta por `TerrainHeightSampler`.
- **Llamadores.** `git grep` en la rama: el único llamador de `CameraNode.Attach` es `ValleyView.cs:113`. Le pasa el mismo `water` que crea en `:108` y que comparte con el feed, así que el espejo sigue siendo único. Los demás `Attach` pertenecen a otros tipos y no se ven afectados.
- **Forma.** El commit `refactor(render-038)` va aparte, sin cambios funcionales ni de tests.
- **Ficha.** Tiene un solo **Verde final** (`5d14eda4`, con `main` fusionado): Presentation 1873 y Simulation 8752. Las cifras son coherentes: la subida de 8748 a 8752 viene de la fusión de `main` (`68b377f6`), y Presentation no cambia porque el refactor no añade tests.
- Sin defectos nuevos.

Veredicto: APROBADA
Hallazgos abiertos: 0
