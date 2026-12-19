# Revisión independiente: subida del terreno y valle (render 028b-2, 031-035, 037-1, 037-2)

Sesión de solo lectura `r341-revision-subida`, 2026-12-19, con la mirada de `godot-csharp-specialist` (regla 2 de «Revisión independiente y agentes especialistas»: la pasada tras la última del grupo). Sin compilar, sin tests y sin SimCli: había una medición en curso.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation,src/ModApi,src/Presentation/View`: sin hallazgos.
- Última batería: `production/informes/baterias/2026-12-19-bateria.md` (c0f6c8e2, PASS). No incluye 035, 037-1 ni 037-2. Su verde es el de la ficha (rápidas, 1784 + 8614).
- No repito lo que ya está en `hallazgos-abiertos.md` (r295 3-5, 11-14; cadencia de los mips con dos bombas; recorte vertical) ni en `2026-12-19-herramientas-028-033-especialista.md`.

## Lo leído
`TerrainUploadPump.cs`, `UploadScheduler.cs`, `UploadScheduler.Rings.cs`, `ITerrainColourTarget.cs`, `ValleyTerrainFeed.cs`, `SubstratePalette.cs`, `Terrain3DView.cs`, `TerrainUploader.cs`, `ValleyView.cs`, `ValleyFrameProbe.cs`, `CameraNode.cs`, `CameraController.cs`, `CameraProjection.VisibleGround`, `SubstratePaletteConversion.cs` y la rama de color del sombreador (`terrain_surface.gdshader:471-518`). Tests: `TerrainUploadPumpColourTests`, `UploadSchedulerOrderTests`, `UploadSchedulerTests` y `TerrainUploadPumpTests` (nombres y dobles).

## La pregunta de la 037-2: ¿bajar `edited` tras refrescar los mips pierde una subida de altura?
**No, hoy no.** Lo he verificado leyendo el código. Terrain3D no está como fuente en el repo, así que lo que digo del motor viene de su código 1.1 y no lo he comprobado en ejecución.
- La marca `edited` es una sola por región y la comparten todos los mapas: `update_maps(tipo, false, …)` sube el mapa `tipo` de **toda** región con la marca alzada. Una altura escrita y todavía sin subir es una región que está en `_pending` con la marca alzada. Si alguien baja la marca antes del `update_maps(altura)`, esa altura no se sube hasta que la región se vuelva a escribir.
- Ese estado nunca coincide con `RefreshColourMipmaps`:
  - Todo fotograma de trozos termina en `CommitUploads`, que sube la altura y el color y después baja la marca y vacía `_pending` (`Terrain3DView.cs:209-230`).
  - El fotograma de mipmaps vuelve antes de escribir ningún trozo (`TerrainUploadPump.cs:78-83`).
  - `Build` termina en `Commit(UpdateAllMaps)` (`Terrain3DView.cs:100`).
  - Las dos bombas que comparten la vista (la viva y la de la sonda) hacen cada una su `UploadFrame` completo, en el hilo principal y una detrás de otra (`ValleyView.cs:79-80`). La llamada directa de la sonda a `RefreshColourMipmaps(1)` va después del commit de su bomba (`ValleyFrameProbe.cs:272-298`).
  - Por tanto `_pending` está vacío siempre que entra `RefreshColourMipmaps`, y las únicas marcas que alza y baja son las de su lote.
- Las marcas de suciedad del adaptador son correctas: `update_maps(color, false, true)` regenera y sube solo las regiones del lote; ninguna otra tiene la marca alzada. Lo que pasa entre commits está anotado: el nivel 0 sube con `generate_mipmaps = false` y los mips quedan viejos (no blancos, porque `Build` los generó) hasta su fotograma de mipmaps.
- Ninguna región se borra en vida: `add_region_blank` solo se llama en `Build`, y un segundo `Build` libera el nodo entero.
- La medida es coherente con que el motor regenere solo el lote: ≈ 0,9 ms por fotograma de mipmaps, el coste de una región, no el de las cuatro.
- **El riesgo es solo latente** y queda en el hallazgo 2: el invariante no está escrito ni comprobado.

## Hallazgos

### 1. Medio. La cola de mipmaps por antigüedad no tiene test y vive en `Game` (037-2)
- **Dónde**: `Terrain3DView.cs:163-204` (`PickOldestStale`, `IsOlder`) y `:381-384` (la antigüedad se anota al escribir el color).
- **Qué pasa**: la ficha dice que la política vive en `Presentation` y que `Game` solo ejecuta (037-2, «Cuándo toca»), pero la elección de las regiones más antiguas, con desempate por índice, está en el adaptador de Godot y ningún test la ejerce. El doble `RecordingTarget` (`TerrainUploadPumpColourTests.cs:338-352`) reduce las regiones a un contador.
- **Criterios sin test**:
  - CA-H037-2-3: «Una región pendiente espera como mucho intervalo × ⌈R / tope⌉ fotogramas (test con 3 regiones que se ensucian por turnos)», y el vaciado de 4096 trozos en ≤ 147 fotogramas. No he encontrado ninguno de los dos tests (búsqueda en `tests/Presentation.Tests`).
  - CA-H037-2-4: «una región se refresca después de su última escritura de color».
- **Escenario que fallaría sin que nada se pusiera rojo**: un cambio en `IsOlder` (por ejemplo, invertir el `<`) o en el `TryAdd` (actualizar la antigüedad en cada escritura) deja que una región que se reescribe por turnos nunca sea la más antigua. Esa región muestra su color lejano viejo mientras dure la obra en otra región. La batería sigue verde.
- **Historia de arreglo sugerida, 037-3** (≤ 4 archivos):
  - Sacar la cola a `Presentation` (`src/Presentation/View/StaleRegionQueue.cs`, archivo nuevo, a confirmar por la principal) y que `Terrain3DView` la use.
  - Tests: 3 regiones ensuciadas por turnos con la cota de espera, desempate por índice, refresco tras la última escritura y vaciado de 4096 en ≤ 147 fotogramas, con un doble que modele regiones.
  - Incluir el hallazgo 2 en la misma historia.

### 2. Menor. `RefreshColourMipmaps` baja `edited` sin comprobar `_pending` (037-2)
- **Dónde**: `Terrain3DView.cs:149-160`.
- **Qué pasa**: el invariante «sin escrituras pendientes de commit» no está en el puerto (`ITerrainColourTarget.cs:21-22`) ni se comprueba.
- **Escenario**: un llamador futuro hace `UploadChunk` o `UploadColours` y después `RefreshColourMipmaps` antes de `CommitUploads`. Por ejemplo, un fotograma mixto, o la sonda midiendo entre la escritura y el commit. Si la región escrita entra en el lote, su altura no sube: el `update_maps` es solo de color y después se baja la marca. El terreno se queda con la altura vieja hasta la siguiente escritura en esa región, sin error.
- **Arreglo**: si `_pending.Count > 0`, lanzar `InvalidOperationException` (o hacer antes el commit), y documentarlo en el puerto. Va con la 037-3.

## Sin hallazgos (verificado)
- **Bomba** (`TerrainUploadPump`):
  - El orden de los trozos es el mismo con mipmaps o sin ellos (test real: 16 trozos, con un fotograma de mipmaps en medio).
  - Sin reentradas: `OnChunkApplied` solo marca, y `ChunkApplied` se dispara en `Apply`, antes de `UploadFrame`.
  - Instantánea completa: los trozos aplicados antes del `Build` están en la réplica que se dibuja, y `Clear` los olvida con razón.
  - Un trozo que esperó sube con su versión más nueva. Ningún sucio se pierde al cambiar de región: `_dirtyInRegion` y `Clean` son simétricos.
  - Topes validados en el esquema (`minimum` 2 y 1) y con test de rechazo.
- **Planificador por anillos (037-1)**:
  - La parada «anillo vacío y lote lleno» es correcta: la distancia mínima al pivote crece con el anillo, también con el pivote fuera de la región o en una esquina.
  - `UploadSchedulerOrderTests` lo enfrenta a una referencia por fuerza bruta en 200 escenarios: pivote dentro, fuera y en esquina; caja vacía, parcial y total; 6 trazados con bordes recortados. Es un test que prueba lo que dice.
  - Sin reservas: las matrices se dimensionan en el constructor y `Rank`, `Area` y `RingSearch` son estructuras.
- **Godot en C#**:
  - `StringName` y `Variant[]` estáticos en los bucles calientes (`Terrain3DView.cs:43-52`). `Vector2I` como clave no se encajona, y `foreach` sobre `Dictionary` y `HashSet` no reserva.
  - Las cadenas sueltas de `CreateTerrain` y `ApplySurfaceShader` solo corren en `Build`.
  - Sin hilos ni `CallDeferred`: todo corre en `_Process`.
  - La sonda reutiliza sus dos `InputEventMouseButton` y los libera en `Dispose`.
- **Cámara (032-034, ya `Hecha`)**:
  - Instantánea única por `Tick`.
  - `VisibleGround` con 4 esquinas y recorte al mapa. Con la ventana sin área da NaN, la caja queda vacía y nada falla.
  - Una pulsación con un campo de texto enfocado se descarta y la liberación siempre pasa.
- **Arquitectura**:
  - `Presentation` sin Godot (premisas).
  - Las constantes de `Game` son técnicas y llevan su porqué (enums de Terrain3D, unidades, `RegionSizeCells`, protocolo de la sonda). Los topes vienen de `data/game/terrain_view`.
- **Sombreador**:
  - Solo cambian el desplazamiento y las normales centrales, ya revisados por `godot-shaders-specialist` en la 028b-2.
  - Con `region_mip ≥ 4` el color sale de `textureLod` sobre los mips que ahora se refrescan. Con `bilerp`, de `texelFetch` al nivel 0, que sube en cada commit.
  - La lectura de `textureLod` que se descarta con `bilerp` viene de Terrain3D: no se toca.

## Veredicto por historia
| Historia | Veredicto | ¿`Hecha` en lote? |
|---|---|---|
| 028b-2 colores por sustrato | APROBADA (código) | **No**: capturas CA-H028b-1/3/4/5/7 sin revisión del usuario (visual) |
| 031 topes y `Build` | APROBADA | Sí, cuando la principal remida en reposo CA-H031-4 (la misma ejecución de la sonda sirve para 035, 037-1 y 037-2) |
| 032 foco de la subida | APROBADA (ya `Hecha`) | — |
| 033 reloj y cámara sin asignaciones | APROBADA (ya `Hecha`) | — |
| 034 teclas con campo enfocado | APROBADA (ya `Hecha`) | — |
| 035 sonda sin asignaciones | APROBADA | Sí, tras la remedida en reposo |
| 037-1 planificador por anillos | APROBADA | Sí, tras la remedida en reposo (CA-H037-1-6) |
| 037-2 mipmaps repartidos | CON DEFECTOS (hallazgo 1 medio, 2 menor) | **No**: falta la 037-3 y la captura CA-H037-2-5 (visual) |

Hallazgos: 0 serios, 1 medio, 1 menor. Para `hallazgos-abiertos.md`: los dos van a la 037-3. Se cierra la fila «Pasada `godot-csharp-specialist` del grupo de la subida» con la respuesta de arriba.
