# Render 017: subida de las ediciones del terreno con tope

Fecha: 2026-12-16. Godot 4.7.2 mono con ventana, Terrain3D 1.1.0, compilación Debug, sin sincronía vertical, en el equipo de desarrollo con otras sesiones abiertas.

## Cómo se midió
- Escena temporal (borrada), por el camino real: `PublisherRegistry` → `ViewMirror` → `TerrainUploader` → `Terrain3DView`.
- Mapa de 2048 × 2048 celdas de 2 m (4 km), 4 regiones de 1024, topes 2 regiones y 32 trozos.
- 600 fotogramas; en cada uno se editan 32 trozos (16 en cada una de 2 regiones) y se cronometra `TerrainUploader.UploadFrame` (conversión, `BlitRect` y `update_maps`).

## Resultado
| | p50 | p99 | máx. |
|---|---|---|---|
| CPU de `UploadFrame`, adaptador tal como venía de la 016 | 7,32 ms | 16,71 ms | 233,57 ms |
| CPU de `UploadFrame`, con la corrección de esta historia | 0,98 ms | **1,99 ms** | 2,30 ms |
| Fotograma entero, con la corrección | 2,78 ms | 3,80 ms | 138,31 ms |

Límite: ≤ 2 ms en p99. **Cumple, sin margen** (1,99 ms, una sola pasada de 600 fotogramas). Conviene repetirla en la escena del valle (render 019) y en una compilación exportada.

La corrección son dos cambios en `Terrain3DView`: bajar `edited` después de cada commit (Terrain3D no lo baja, así que se volvían a subir todas las regiones) y pedir solo el mapa de alturas en las ediciones. Se midieron juntos.

`FullSnapshot`: construir las 4 regiones desde la réplica, 430 ms; después no queda ningún trozo pendiente.

## Capturas
Obra de prueba de 144 trozos (una meseta de 384 m que cruza la frontera entre dos regiones):
- `2026-12-16-render-017-0-sin-subir.png`: la réplica ya tiene la obra y todavía no se ha subido nada.
- `2026-12-16-render-017-1-fotograma-2.png`: 64 de 144 trozos.
- `2026-12-16-render-017-2-fotograma-5.png`: 144 de 144 (32, 32, 32, 32 y 16 por fotograma), sin huecos.

Los fotogramas se avanzaron a mano con una tecla para poder capturarlos. Pendiente de la revisión del usuario.

## Cierre (TD-514)
Tres salidas con `GetTree().Quit()` después de subir trozos (una antes de la corrección, dos después): código 0, `session: released`, sin violación de acceso. El único aviso es el del puente de godot-mcp al salir del árbol.
