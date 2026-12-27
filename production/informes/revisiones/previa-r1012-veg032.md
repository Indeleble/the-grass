# Revisión previa: sesion/r1012-veg032 (historia vegetación 032, el verdor en la tarjeta)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1013-previa-r1012 (solo lectura, Opus) · **Diff**: `main...sesion/r1012-veg032` (`f2bd943a7` test → `e5ad52b5c` feat → `6cca81e4f` docs)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

Dos hallazgos medios y dos menores; los cuatro se pueden arreglar ahora. El reparto de celdas es correcto y las llamadas a Godot son válidas. Los medios son de coste: hoy no se notan porque nadie da `TerrainBuildSource.Greenery`, pero saldrían en la 032b, que es la que mide.

## Filtro sin modelo
- `comprobar-premisas.ps1`, `comprobar-deuda.ps1 -Rama` y `comprobar-historia.ps1 -Rama`: sin hallazgos. `git diff --check`: limpio. La fusión con `main` no da conflictos.
- No se ha compilado, ni pasado tests, ni abierto Godot. Las firmas se han comprobado en el `GodotSharp.xml` 4.7.2. Lo que se dice del interior del motor sale de conocer su código, no de ejecutarlo.

## Hallazgos
1. **[MEDIO] Cada commit reserva y copia 2 MB por región tocada, aunque solo cambie un trozo de 512 bytes.**
   - **Dónde**: `src/Game/Terrain/GreeneryTextures.cs:53` (`_scratchLayer.SetData(…, TexelsOf(layer))`), llamado desde `Commit` (línea 38). El comentario de las líneas 10-11 y el tercer criterio dicen que imágenes y búferes se crean al construir.
   - **Qué pasa**: `SetData` crea un `PackedByteArray` nativo del tamaño de la capa y copia en él todo el `byte[]`. La región es de 1024 celdas (`ValleyView.cs:21`): 1024 × 1024 × 2 = 2 MB. No es basura de .NET, así que `GC.GetAllocatedBytesForCurrentThread` no lo ve, y el test de cero reservas solo cubre `GreeneryTextureSlots`.
   - **Escenario**: con la cuota de `data/` (2 regiones y 32 trozos), hasta 4 MB reservados y copiados por fotograma para llevar 16 KB de cambios, durante los unos 489 fotogramas de cada vaciado diario. Se suma a la subida de la capa entera, que es inevitable y que ADR-0017 D3 ya cuenta (≈ 0,5 ms por región), dentro de los mismos 2 ms.
   - **Arreglo**: una `Image` `Rg8` por capa, creada al construir y conservada. Cada bloque de 16 × 16 se escribe en ella con `BlitRect` desde una imagen pequeña, y el commit hace `UpdateLayer` con la imagen de esa capa. Es la vía de ADR-0017 («escribir con `Image.BlitRect` en la imagen de la región») y la que ya usa `Terrain3DView.BlitBlock`: queda una copia nativa de 512 bytes por bloque. Además sobran las copias `byte[]` de las capas (8 MB a 4 km, 32 MB a 8 km). `GreeneryTextureSlots` pasa a dar capa, celda y bytes del bloque, y sigue con test sin motor.
   - **Sin confirmar**: los milisegundos. Los mide la 032b.
2. **[MEDIO] Al empezar la partida, todo el verde se sube dos veces.**
   - **Dónde**: `GreeneryTextures.cs:21` (`WriteAll` en el constructor) frente a `src/Presentation/View/ValleyTerrainFeed.cs:53` (la cola se suscribe antes de la instantánea) y `:110` (`Frame` construye y no vacía la cola del verde).
   - **Qué pasa**: la instantánea completa marca todos los trozos en `GreeneryFeed`. Después `Build` ya sube a la tarjeta la réplica entera. La cola sigue llena y repite lo mismo. El relieve lo evita con `_pump.Clear()` (`TerrainUploader.cs:42`); `GreeneryFeed` no tiene equivalente. La 031 contaba con que la cola hiciera la carga inicial; la decisión de esta rama la vuelve redundante.
   - **Escenario**: montada la 032b, tras cargar a 4 km hay unos 489 fotogramas subiendo hasta 2 capas de 2 MB cada uno sin que cambie un píxel, y `HasPendingWork` retrasa lo mismo el calentamiento de la sonda.
   - **Arreglo**: `GreeneryFeed.Clear()` (otro `UploadScheduler`, como `TerrainUploadPump.cs:64`), llamado en `Frame` justo tras `UploadSnapshot()`. No pierde nada: réplica y construcción van en la misma llamada. Test: tras construir, `HasPendingWork` es falso y un trozo que cambia después sí sube. Hay que corregir el comentario de `ValleyTerrainFeed.cs:50` y los tests de la 031 que esperen la subida inicial.
   - **Tamaño**: suma 2 archivos de producción a los 5 de la rama. Pasa de 6, así que toca una historia de arreglo en esta misma rama o que la principal lo autorice.
3. **[MENOR] Las imágenes iniciales no se liberan al construir, aunque el código parece hacerlo.**
   - **Dónde**: `GreeneryTextures.cs:60` y `:70-73`.
   - **Qué pasa**: `image.Dispose()` suelta la referencia de C#, pero `images` (`Godot.Collections.Array<Image>`) conserva la suya y nadie la libera.
   - **Escenario**: tras cada `Build` quedan retenidos 8 MB nativos a 4 km (32 MB a 8 km) hasta que el recolector finalice el array, y el recolector no ve esa presión.
   - **Arreglo**: `using var images = …`. Con el hallazgo 1 las imágenes se conservan a propósito; aun así el array debe llevar `using`, y `Dispose` liberar todas las imágenes de capa.
4. **[MENOR] Si la construcción falla a medias, lo recién creado no se libera.**
   - **Dónde**: `src/Game/Terrain/Terrain3DView.cs:80-81`; `GreeneryTextures.cs:23-24` y `:75-78`.
   - **Escenario**: con una réplica de otro mapa, `GreeneryTextures` lanza cuando `RoadTileTextures` ya existe: su array (unos 17 MB según el propio archivo) queda hasta el recolector. Igual si falla `CreateFromImages`: quedan `layers` y `_scratchLayer`. El suelo viejo sí se conserva, como dice el comentario.
   - **Arreglo**: crear el verde antes que los caminos no basta, porque también pueden fallar ellos; soltar lo ya creado en un `catch` y relanzar, y liberar `layers` antes del `throw`.

## Camino del motor, comprobado por lectura
| Punto | Resultado |
|---|---|
| Firmas | `CreateEmpty`, `CreateFromData`, `SetData`, `CreateFromImages` y `UpdateLayer` existen en 4.7.2 con esos parámetros. |
| `Rg8` | Dos canales de 8 bits, 2 bytes por texel: coincide con `BytesPerTexel`. La documentación solo avisa de conversión sRGB en `Rgb8` y `Rgba8`, no en `Rg8`. |
| `UpdateLayer` | Exige el mismo lado, formato y mipmaps que la creación: se cumple (`false` en todos los sitios). |
| Capas | Una por región, por filas, igual que `Terrain3DView.RegionIndex`: 4 a 4 km y 16 a 8 km. |
| Hilo | `project.godot` no cambia el modelo de hilos y `Commit` va en el hilo principal: reutilizar la imagen entre dos capas es seguro. Con hilo de render separado, las dos capas podrían recibir la última; una imagen por capa (hallazgo 1) quita también ese riesgo. |
| Reconstruir | La textura vieja se libera después de montar la nueva. En la 032b el material nuevo debe recibir `Layers` antes de ese `Dispose`, como los caminos. |
| Terrain3D 1.1.0 | La rama no usa ninguna API suya nueva ni toca su imagen de color. |

## Criterios y tests
- **Reparto**: correcto. El test recorre todos los texeles en tres mapas, con margen y varias regiones. El margen nunca sale de la región del trozo.
- **Sin fuente de verdor**: cumple; no se crean texturas y el error lo dice.
- **Escribir sin reservar**: cumple en .NET, no en el lado nativo (hallazgo 1).
- **TDD**: el test va antes, con fallo por aserción. `FillBlock<T>` pasa a `internal` sin cambiar comportamiento.
- **Captura**: pendiente del usuario, no cuenta como hallazgo. No probaría las texturas: hasta la 032b no se crean.

## Lo que queda apuntado porque no se puede ahora
- Ejecutar `GreeneryTextures` en el motor y medir la subida: criterio de rendimiento de la 032b, con la revisión de `godot-shaders-specialist` de las dos historias.
