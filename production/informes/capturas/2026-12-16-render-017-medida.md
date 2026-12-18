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

## Release y diagnóstico de la cola (2026-12-18)
Decisión del usuario del 2026-12-18: medir primero en Release y averiguar de dónde viene la cola, antes de decidir nada. Sin cambios en `src/` ni `data/`.

**Cómo**: misma escena y mismo procedimiento que arriba (2048 × 2048 celdas de 2 m, 4 regiones, topes 2 regiones y 32 trozos, 600 fotogramas, 32 trozos editados por fotograma, 16 en cada una de 2 regiones, `PublisherRegistry` → `ViewMirror` → `TerrainUploader` → `Terrain3DView`, sin sincronía vertical ni límite de fotogramas, RTX 4070 Laptop, única sesión activa). Escena y script temporales dentro del worktree, borrados al acabar; el p99 es por rango (el valor 594 de 600, ordenado).
- **Release**: `dotnet build -c Release` de `TheGrass.Game` (con sus proyectos) y copia de `TheGrass.*` de `.godot/mono/temp/bin/Release` a `.../Debug`, que es donde el editor 4.7.2 carga el ensamblado al ejecutar desde el proyecto. Comprobado en la propia escena con `DebuggableAttribute.IsJITOptimizerDisabled`: **False** en `Presentation` y `Game` (en Debug era True). El motor es el ejecutable del editor, no una plantilla de exportación: lo que está en el motor (`BlitRect`, `update_maps`) no cambia respecto a Debug. Las plantillas de exportación 4.7.2 mono sí están instaladas, pero exportar exige un preajuste y la extensión Terrain3D; no se hizo.
- **Deviación**: Godot se lanzó directamente (`..._console.exe --path <worktree>/src/Game res://...`, para capturar la salida y los contadores), no con godot-mcp en `attach`. Así no hay puente del MCP en el proceso medido; el efecto en la medida no se ha cuantificado.
- Carga: ningún Godot ni compilación en marcha al medir; no se pudo leer el contador de CPU del sistema (`Get-Counter` no disponible), así que no hay lectura de CPU de esta vez.
- En cada pasada subieron 32 trozos por fotograma (19 200 en total).

### 1. Release, tres pasadas
| Pasada (Release) | `UploadFrame` p50 | p99 | máx. | Fotograma p50 | p99 | máx. |
|---|---|---|---|---|---|---|
| 1 | 1,13 ms | **3,19 ms** | 4,94 ms | 1,65 ms | 8,96 ms | 110,54 ms |
| 2 | 0,99 ms | **2,88 ms** | 9,51 ms | 1,47 ms | 9,52 ms | 118,68 ms |
| 3 | 0,99 ms | **3,17 ms** | 9,73 ms | 1,48 ms | 8,47 ms | 110,95 ms |
| Mediana | 0,99 ms | **3,17 ms** | | | | |

Antes de añadir los contadores de basura se hicieron otras tres pasadas con el mismo ensamblado: p99 3,41, 2,94 y 2,91 ms (p50 0,97 a 0,99 ms). El fotograma máximo de ~110 ms es la carga de la ventana, como antes. Debug vuelve a dar lo mismo en una pasada de 120 fotogramas de comprobación (p99 3,92 ms, con el fotograma 0 dentro).

**Veredicto: NO cumple ≤ 2 ms en Release** (seis pasadas de seis entre 2,88 y 3,41 ms). Pasar a Release **no cambia** el resultado frente a Debug (3,10 ms): la conversión de alturas en C# no es la causa (ver abajo).

### 2. De dónde viene la cola
Diagnóstico en Release, tres pasadas, con la subida envuelta en un cronómetro por tramo (misma `TerrainUploadPump` que usa `TerrainUploader`; el objetivo envuelve `Terrain3DView`):

| Tramo de `UploadFrame` (por fotograma) | p50 | p99 (3 pasadas) | máx. |
|---|---|---|---|
| Escritura de los 32 trozos (conversión + `SetData` + `BlitRect`) | 0,25 ms | 1,17 / 1,60 / 1,46 ms | 5,2 a 7,9 ms |
| `update_maps` (`CommitUploads`) | 0,53 a 0,54 ms | 1,87 / 1,70 / 1,89 ms | 2,5 a 5,0 ms |
| Resto (planificador + bomba) | 0,22 a 0,23 ms | 0,35 a 1,05 ms | 3,8 a 4,5 ms |
| Total | 1,01 a 1,02 ms | 2,90 / 3,27 / 3,12 ms | 6,5 a 8,9 ms |

- **La conversión no pesa**: el bucle de 32 bloques × 256 alturas, aislado, cuesta 0,010 ms. El tiempo típico está en `update_maps` (la mitad) y en la escritura al `Image` (un cuarto); el planificador, otro cuarto (0,23 ms, probablemente el recorrido de los trozos de cada región en `BestRegion`).
- **La cola es el recolector de basura.** `UploadFrame` asigna **3 504 B por fotograma**, constantes: 3 072 B en la escritura (96 B por trozo) y 432 B en `update_maps` (el resto, 0). Con eso, el recolector de gen0 se dispara dentro de `UploadFrame` en **16 a 24 de los 600 fotogramas** (2,7 a 4 %), con pausas de 0,9 a 6,6 ms (media 1,3 a 1,8 ms): esos fotogramas cuestan de media 2,6 a 3,1 ms, y el resto 1,0 ms (p99 de los fotogramas sin recolección: 1,8 a 2,0 ms). Como son más del 1 % de los fotogramas, el p99 cae dentro de ellos.
- **Fotogramas por encima del p99** (los seis más altos de cada pasada, `#` = fotograma): el **#0** en todas (4,5 a 5,0 ms: primer fotograma, JIT y carga; no hay recolección dentro) y, de los demás, 4 de 5 o 5 de 5 con recolección dentro (por ejemplo #66, #189, #401, #464 en la pasada 1 y #22, #81, #255, #316, #365 en la 3). Los máximos de 8 a 10 ms (#193 y #266 en las pasadas 2 y 3, sin recolección dentro) son picos aislados de otro origen, sin identificar (motor, controlador o sistema).
- Los fotogramas con recolección salen cada ~30 en media y no tienen patrón fijo: no son del arranque.

### 3. Aliviadores, solo medidos
| Variante (Release, 3 pasadas) | p99 por pasada | Mediana | ¿Cumple ≤ 2 ms? |
|---|---|---|---|
| 32 trozos por fotograma (referencia) | 3,19 / 2,88 / 3,17 ms | 3,17 ms | No |
| **16 trozos por fotograma** (16 editados y tope 16) | 2,39 / 2,68 / 2,63 ms | 2,63 ms | No |
| **Calentamiento de 60 fotogramas descartados**, 32 trozos | 3,26 / 2,28 / 2,62 ms | 2,62 ms | No |
| Extra: 32 trozos con gen0 de 64 MB (`DOTNET_GCgen0size`) | 2,79 / 2,90 / 3,20 ms | 2,90 ms | No |

- **16 trozos**: baja la asignación a 1 968 B por fotograma y las recolecciones dentro a 11 a 18 de 600, pero el p99 sigue en 2,4 a 2,7 ms: sigue habiendo más del 1 % de fotogramas con recolección.
- **Calentamiento**: solo quita el fotograma #0 (uno de los seis más altos); el p99 sigue entre 2,28 y 3,26 ms y con mucha dispersión. **La cola no era de arranque ni de JIT**: es de régimen estable.
- **Extra, para confirmar la causa**: con un presupuesto de gen0 mayor hay 11 recolecciones en vez de 38, y solo 5 o 6 caen dentro de `UploadFrame` (< 1 %), pero cada una pausa 5 a 6 ms y aparecen máximos de 20 a 23 ms; el p99 queda en 2,8 a 3,2 ms. Mover el presupuesto no arregla, solo cambia el reparto: lo que arregla es asignar menos.

### Recomendación
1. **Mantener la medida en Release** (o en exportado) para el CA-H019a-0: Debug y Release dan lo mismo, así que no hay que perseguir un ensamblado concreto; sí repetirla al final con una compilación exportada, porque el motor de la medida es el del editor.
2. **No bajar el tope a 16 ni calentar** para cumplir: no cumplen. El límite de 2 ms en p99 no se alcanza cambiando solo la medida.
3. **Cambio concreto, en `src/Game/Terrain/Terrain3DView.cs`** (historia propia de la 017, con TDD donde se pueda y la medida de bytes asignados por fotograma como criterio): quitar las 3,5 KB de asignación por fotograma de `WriteBlock` y `Commit`: nombres y argumentos de `Set("edited", …)`, `Call("update_maps", …)` y `SetData(...)` cacheados como `StringName`/`Variant` reutilizables en campos. Meta: 0 B por fotograma en `UploadFrame`, medido con `GC.GetAllocatedBytesForCurrentThread()`; sin asignación dentro, el recolector no puede dispararse dentro del tramo cronometrado. Probable origen de los 96 B por trozo (sin confirmar con un perfil de asignaciones): conversión de `string` a `StringName` y empaquetado a `Variant` en cada `Set`.
4. Después, volver a medir (3 pasadas) y decidir. Si la cola de los fotogramas sin recolección (p99 de 1,8 a 2,0 ms) queda por encima de 2 ms, el siguiente candidato es el planificador (0,23 ms de p50 por recorrer los trozos de las regiones) y, solo después, repartir la subida o rebajar el límite con `/propagate-design-change`.
5. Estado del CA-H019a-0 y de la [019a](../../stories/render-del-terreno-y-camara/historia-019a-valle-en-pantalla.md): **sigue Bloqueada**, motivo anotado.

### Cierre de esta sesión
Cada ejecución terminó con `GetTree().Quit()` (código 0) y no quedó ningún proceso Godot vivo (comprobado tras cada tanda). Escena y script temporales borrados. Godot generó archivos `.uid` en `src/Game/` y `src/Game/addons/terrain_3d/icons/terrain3d.svg.import`, sin commitear: la principal puede borrarlos.
