# Revisión previa de sesion/r647-023b1 (historia 023b-1)

> **Revisor**: sesión r649-previa-023b1 (solo lectura, Opus) · **Fecha**: 2026-12-22 · **Diff**: `main...sesion/r647-023b1` (4 commits, `be375702..09da1d5a`)

## Filtro sin modelo
- `comprobar-premisas.ps1 -Rama sesion/r647-023b1`: sin hallazgos. `comprobar-deuda.ps1 -Rama sesion/r647-023b1`: no toca deuda abierta.
- Batería: no ejecutada aquí (solo lectura); la ficha anota la rápida en verde, build sin avisos y el hash del día 1 sin cambios (`b8dd4e089ab7259d`).

## Lo que está bien
- TDD: `test` (firmas vacías + 14 casos) antes que `feat`; el fallo inicial anota aserciones reales. El `fix` posterior es del camino de motor, sin test posible sin Godot.
- Criterios: CA-2 cubierto de sobra por `RoadTileSlotsTests`; CA-1, -3 y -5 se comprueban leyendo el código; CA-4, a medias con test (ver menor 3).
- Godot 4: `Rgh` de 65 × 65 (R = m, G = tipo) y `Rh` de `ChunksX × ChunksZ` con `capa + 1`; `UpdateLayer` con una imagen del mismo formato y tamaño y sin mipmaps; `ImageTexture.Update` solo si cambió. El tope de 2047 es correcto (un medio flotante es exacto hasta 2048) y el esquema lo repite (`maximum: 2047`).
- Reservas: ninguna reserva gestionada por tesela. `SetData(byte[])` copia a memoria nativa, igual que el resto del adaptador. El diagnóstico solo se formatea si hay descartes.
- Coste sin medir, **aceptable**: unos 17 KB por tesela (4225 muestras), un `texture_2d_update` por tesela y una subida de indirección por commit, con el tope por fotograma de `RoadFieldUploadPump`. La medida de 2 ms p99 queda en la ficha para la 023b-2 y la 023c. VRAM: unos 17 MB con 1024 capas, reservados en `Build`.
- `Terrain3DIsolationTests`: el cambio de nombre a `RoadTileTextures` está justificado (la expresión `\bTerrain3D\w*` marca cualquier archivo fuera del adaptador). La clase no usa tipos de Terrain3D.
- Decisiones propias (pila de capas libres, `GD.PushWarning`, imagen en blanco repetida, `TerrainRoadLook` con `init`): razonables y anotadas.

## Hallazgos
1. **Menor** — `src/Game/Terrain/Terrain3DView.cs:93` (`_roads = roads;`): al reconstruir, el almacén anterior (`Texture2DArray` de unos 17 MB en la tarjeta más la indirección) se suelta sin `Dispose()`. Los `RefCounted` de C# no liberan la memoria nativa hasta que el GC finaliza su envoltorio, que puede tardar mucho con poca presión gestionada. *Escenario*: `ValleyView` vuelve a construir el valle → 17 MB de VRAM retenidos por cada reconstrucción hasta un GC. *Arreglo*: hacer `RoadTileTextures : IDisposable` (que libere `Layers`, `Indirection` y las imágenes) y llamar a `_roads?.Dispose()` antes de cambiarlo.
2. **Menor** — `src/Game/Terrain/RoadTileTextures.cs:30`: el `<exception>` dice que rechaza un mapa que no sea de trozos enteros, pero no lo comprueba (lo hace `ValidateSource`). Además, no comprueba que `roads.Field.ChunkSideMm` coincida con el trozo de la vista (`ChunkSideCells × CellSideMetres × 1000`), y esta clase es el único sitio donde se juntan los dos tamaños. *Escenario*: si los datos o la composición de la 023b-2 dan un campo con otro lado de trozo, los índices de `RoadFieldUploadPump` caen en trozos equivocados de la indirección, sin aviso (o dan `IndexOutOfRangeException`). *Arreglo*: corregir el comentario y lanzar `ArgumentException` en el constructor si los tamaños no coinciden.
3. **Menor** — `src/Presentation/View/RoadTileSlots.cs:96`: `NotBuiltError` dice «built without roads» también cuando la vista no se ha construido nunca (`WriteTile` antes de `Build`). El criterio CA-4 pide «como `UploadChunk` antes de `Build`». Además, poner el error de la vista en el repartidor de capas solo para poder probarlo resta cohesión. *Arreglo*: un mensaje que cubra los dos casos («not built, or built without roads») o distinguirlos en `RoadsBuilt()`.
4. **Menor** — `src/Presentation/View/RoadTileSlots.cs:44,50,72`: con un `chunkIndex` fuera de rango, `LayerOf`, `TryAssign` y `Release` lanzan `IndexOutOfRangeException` en vez de `ArgumentOutOfRangeException`. La autorrevisión lo anotó y lo dejó sin arreglar, pero la norma pide arreglarlo o descartarlo con motivo. *Arreglo*: comprobar el rango, con un test.

## Veredicto
## Repaso de los arreglos (`26460084..84612a14`)
Test antes (`26460084`), arreglo después (`d2463dca`).
1. **Cerrado**: `RoadTileTextures : IDisposable` libera `Layers`, `Indirection` y las dos imágenes; `Build` llama a `_roads?.Dispose()` antes de cambiarlo.
2. **Cerrado**: `RoadTileSlots.ForView` (en la parte sin motor, con test) comprueba trozos enteros y que el lado del trozo coincida con el del campo; el constructor lo usa y el `<exception>` ya es veraz. La constante 1000 está justificada como conversión universal.
3. **Cerrado**: `NotBuiltError(viewBuilt)` distingue «no construida» de «sin caminos»; `Terrain3DView` pasa `_data is not null`. Con test de cada mensaje.
4. **Cerrado**: `CheckChunk` lanza `ArgumentOutOfRangeException` en `LayerOf`, `TryAssign` y `Release`, con test de -1 y del límite.
Sin hallazgos nuevos. La batería no se ha pasado aquí (solo lectura).

Veredicto: APROBADA
Hallazgos abiertos: 0
