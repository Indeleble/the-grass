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

## Remedición con la máquina en reposo (2026-12-17)
Punto A de la revisión r207 y CA-H019a-0 de la [019a](../../stories/render-del-terreno-y-camara/historia-019a-valle-en-pantalla.md). Sin cambios de código: solo se midió.

**Cómo**: mismo procedimiento que arriba (escena temporal por `PublisherRegistry` → `ViewMirror` → `TerrainUploader` → `Terrain3DView`; mapa de 2048 × 2048 celdas de 2 m, 4 regiones de 1024, topes 2 regiones y 32 trozos; 600 fotogramas con 32 trozos editados por fotograma, 16 en cada una de 2 regiones, cronometrando `UploadFrame`). Godot 4.7.2 mono con ventana (Vulkan, RTX 4070 Laptop), compilación Debug, sin sincronía vertical ni límite de fotogramas, ejecutado directamente desde el worktree. En cada pasada se comprobó que subían 32 trozos por fotograma (19 200 en total).

**Carga antes de empezar**: única sesión activa; sin procesos Godot ni compilaciones; CPU total del 0 al 22 % (lecturas de 0, 3, 10, 11, 16 y 22 %); memoria libre de 14,8 a 15,4 GB de 32,5 GB. El proyecto arranca además sus autoloads (`SessionHost` crea una partida «development» en segundo plano), como en la medida del 2026-12-16.

| Pasada (Debug) | `UploadFrame` p50 | `UploadFrame` p99 | `UploadFrame` máx. | Fotograma p50 | Fotograma p99 | Fotograma máx. |
|---|---|---|---|---|---|---|
| 1 | 0,96 ms | **3,24 ms** | 12,16 ms | 1,65 ms | 7,43 ms | 514,39 ms |
| 2 | 0,94 ms | **2,81 ms** | 11,18 ms | 1,55 ms | 6,76 ms | 511,56 ms |
| 3 | 0,95 ms | **3,10 ms** | 8,66 ms | 1,60 ms | 6,84 ms | 500,89 ms |
| Mediana | 0,95 ms | **3,10 ms** | | | | |

Construir las 4 regiones desde la réplica (`UploadSnapshot`): 239 a 259 ms. Cuarta pasada con compilación exportada o Release: **no se hizo**; Godot carga el ensamblado Debug al ejecutar desde el proyecto y una exportación necesita plantillas de exportación, que no se prepararon.

**Veredicto: NO cumple.** Las tres pasadas superan 2 ms en p99 (2,81 a 3,24 ms; mediana 3,10 ms). El p50 coincide con la medida anterior (0,98 ms), así que el coste típico no ha cambiado; lo que se ha movido es la cola. El 1,99 ms del 2026-12-16 era una sola pasada «sin margen» y no se reproduce con la máquina en reposo. El máximo de `UploadFrame` (9 a 12 ms) y los 500 ms del fotograma máximo (el primero, de carga de la ventana) no cuentan para el límite.

**Qué se sabe y qué no**:
- Es una medida en Debug; el coste de `BlitRect` y de `update_maps` está en el motor y no cambia, pero la conversión de 256 alturas por bloque en C# sí es más lenta en Debug. Sin la pasada Release no se puede separar cuánto del p99 es del ensamblado.
- La cola no se ha perfilado: no se sabe si viene del recolector de basura, de `update_maps` o de la carga de GPU de otras ventanas.
- No se midió la serie de 2.000 celdas con 32 trozos del borde este que pide el CA-H019a-0; con la serie de 2.048 ya fallando, no cambiaría el veredicto.

**Propuesta** (sin tocar código): (1) perfilar `UploadFrame` por fases (conversión, `BlitRect`, `update_maps`) en una historia propia de la 017 y anotar cuál domina el p99; (2) repetir con una compilación exportada, que es la que usará el juego, antes de optimizar; (3) si el motor domina, valorar bajar el tope de 32 a 16 trozos por fotograma o repartir la subida entre dos fotogramas; el usuario decide, y el CA-H019a-0 habría que reformularlo (límite o compilación) con `/propagate-design-change` si se cambia.

## Cierre (TD-514)
Tres salidas con `GetTree().Quit()` después de subir trozos (una antes de la corrección, dos después): código 0, `session: released`, sin violación de acceso. El único aviso es el del puente de godot-mcp al salir del árbol.
