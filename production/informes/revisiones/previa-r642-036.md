# Revisión previa: sesion/r642-036 (historia 036, refactor de `Terrain3DView`)

> **Revisor**: r643-previa-036 (Opus, solo lectura) · **Fecha**: 2026-12-22
> **Diff**: `main...sesion/r642-036` (`245785ed..6cafecd9`, 6 commits; 4 archivos de producción, 2 de test, la ficha)

## Filtro sin modelo
- `tools/comprobar-deuda.ps1 -Rama sesion/r642-036`: sin deuda abierta en lo que toca.
- `tools/comprobar-premisas.ps1 -Ruta src/Game/Terrain`: sin hallazgos. Además, grep del diff: sin `DateTime`, `Random` ni `GetHashCode`; los únicos `new T[]` están en el constructor de `TerrainBlockImages`.
- Batería: no la paso yo (no ejecuto dotnet). Me fío de la ficha: el filtro de 62 tests en verde tras cada commit y la batería rápida en verde.

## Comprobado
- **Refactor sin cambio de comportamiento** (`6870ff40`, `3503dd36`): `BlitBlock` hace lo mismo, y en el mismo orden, que hacían `WriteBlock` y `WriteColourBlock`: `BlitRect` sobre el rectángulo entero en `(CellX, CellZ)`, después `edited = true`, después `_pending.Add`. En los colores siguen `_coloursWritten` y `_stale.MarkWritten`. La conversión `/ 10 000` a `Rf` y RGB con alfa 128 a `Rgba8` se ha movido a `TerrainBlockImages` sin cambios. Las tres guardas son ahora una sola, `EnsureBuilt`, con `[MemberNotNull]`, y el mensaje de error no cambia. La comprobación de longitud de `UploadChunk` compara ahora con `_scratchBlock.Length`, que mide lo mismo (16 × 16).
- **`UploadLayout`**: `TerrainUploader.Layout` sale de `UploadLayoutOf(source)`, que hace la misma cuenta que la copia que se ha quitado de `ValleyView.ProbeSetupOf`: `source.RegionSizeCells` es la constante `RegionSizeCells` que `ValleyView` le pasa al `TerrainBuildSource` (`ValleyView.cs:125`). `_uploader!` es seguro, porque se asigna en la línea 127, antes de llegar a `ProbeSetupOf` (línea 151).
- **Reservas por fotograma**: ninguna nueva. Las dos imágenes y los tres búferes se crean una sola vez. Las conversiones de `byte[]` que hace `Image.SetData` ya pasaban antes, así que no las introduce esta rama.
- **`Image`**: las imágenes que devuelve `TerrainBlockImages` pertenecen al objeto y se sobrescriben en cada llamada, y la documentación lo dice. Quien las usa las copia con un `BlitRect` antes de pedir el siguiente bloque. Es correcto.
- **R1 `RemoveChild` + `QueueFree`** (`27560ef3`): es la forma idiomática de Godot 4 para soltar un hijo durante un fotograma. `_terrain` pasa a `Node?` y `_data` se reasigna enseguida al nodo nuevo. Que no tenga test es aceptable: Godot no carga en `Presentation.Tests` y el caso es latente (un solo `Build` por partida). Lo anota la ficha.
- **`Terrain3DIsolationTests`**: `TerrainBlockImages.cs` solo nombra `Image`, `Rect2I` y `PaintColour`, ningún `Terrain3D*`, así que cumple la regla de que solo el adaptador nombra Terrain3D.
- **Fusión de tests** (`f55da2d1`): los 6 métodos del archivo borrado (`Terrain/`), con todos sus `InlineData`, están en `View/TerrainRenderGridTests.cs`, junto a los 2 que ya había. El espacio de nombres es el de `TerrainRenderGrid` y los usos de `ViewFakes` siguen. Nada se ha perdido.

## Pendientes anotados: ¿pendiente o hallazgo?
- **CA-H036-3 (pico vertical)**: es un **pendiente válido** según la regla 3 de «Revisión independiente antes de integrar». Pide una captura en el valle revisada por el usuario y el prompt de r642 limitaba la sesión a refactor. Está bien anotado: casilla sin marcar, CA-H036-4 en `[~]` y la historia en `Implementada`, no `Hecha`. Para la principal: necesita una sesión con ventana antes del cierre.
- **Medida de `UploadFrame`**: es un **pendiente válido**, porque es una medida en reposo. El código no añade reservas, así que se espera 0 B por fotograma; queda por confirmar el p99.
- **322 líneas frente a 295**: **no es un defecto**. Se escribió el criterio con 295 líneas, después la 037-2/037-3 subió la clase a 349, y ahora se queda en 322 sin la duplicación. La cuarta escritura (023b) cuesta una sola llamada a `BlitBlock`. Bajar de 300 obliga a partir la clase (sacar el material o los mipmaps), y eso es una decisión de diseño. Ya está marcada como `[PREGUNTA]` para la principal en CA-H036-1.

## Hallazgos
Ninguno serio, medio ni menor.
- Observación, no es hallazgo: `HeightsOf` recorre `_heights.Length` y `ColoursOf` recorre `CellCount`. Es el mismo valor y no tiene efecto. Se puede igualar si alguien vuelve a tocar el archivo.

Veredicto: APROBADA
Hallazgos abiertos: 0
