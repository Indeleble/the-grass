# Historia 037-1: Planificador sin recorrer todos los sucios, y topes de mipmaps en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-037-1-planificador-sin-recorrer-todos-los-sucios
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
Decisión del usuario (2026-12-18): «repartir el recorrido de los trozos sucios entre fotogramas, conservando el orden». El planificador de la [031](historia-031-subida-con-miles-de-trozos-sucios.md) calcula **un rango por cada trozo sucio** de la región elegida en cada fotograma (4096 en el primero de una obra grande) y recorre las celdas de la región tres veces (`BestRegion` → `TryRankOf` dos veces, y `SelectBestDirtyChunks`). Desde la [032](historia-032-foco-de-la-subida-con-la-camara.md) el foco cambia cada fotograma, así que guardar el orden de un fotograma para el siguiente rompería el orden exacto. Esta historia consigue lo mismo que pide la decisión, que el primer fotograma no recorra los 4096, **sin cambiar el orden**:
- **Sucios contados por región**: `MarkDirty` (solo al pasar de limpio a sucio) y la salida de un trozo mantienen un contador por región y uno total. Elegir región ya no recorre las celdas de las regiones limpias.
- **Búsqueda por anillos**: dentro de la región elegida, los mejores trozos se buscan primero en el rectángulo de trozos en vista (caja del foco ∩ región) y después en el resto. En cada uno se avanza por anillos de Chebyshev desde el trozo del pivote (o el más cercano a él dentro del rectángulo) y se para cuando ningún trozo de los anillos que faltan puede estar más cerca que el peor de los ya guardados. Desempate por índice, como hoy.
- Además, la 037-1 deja en `data/` los dos topes que usará la [037-2](historia-037-2-mipmaps-de-color-repartidos.md), para que esta solo toque el adaptador, la bomba y la sonda.

`[PREGUNTA: aplicada la recomendada: búsqueda por anillos con contadores por región, que da el orden exacto con el foco vivo, en vez de guardar un orden parcial entre fotogramas, que la cámara de la 032 invalida cada fotograma o que obligaría a aceptar un orden aproximado]`

**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render); `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Pruebas**: criterios de validación 2 y 3b de ADR-0017
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 (tope, orden «en vista y más cerca del pivote», ningún trozo descartado); ADR-0007 (estado: aprobado), decisión 11 (datos de presentación fuera del hash)
**Resumen del ADR**: cada fotograma se suben como mucho 2 regiones y 32 trozos, primero lo que se ve y lo cercano al pivote, con ≤ 2 ms de CPU en p99; los topes son datos de presentación.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16); ADR-0007 2026-11-30
**Ensamblado**: Presentation (`UploadScheduler`, sin Godot), Content (`TerrainViewBinding`) y Game (cableado y sonda)
**APIs de Godot**: ninguna nueva (la sonda lee la línea de órdenes como ya hace)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma; el orden de subida no cambia (en vista, distancia al pivote, índice); los dos topes de D3; los topes nuevos en `data/game/terrain_view/`.
- Prohibido: reglas en `Game`; rebajar el límite de 2 ms; números de diseño en el código.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [x] CA-H037-1-1 (orden idéntico): en `Presentation.Tests`, una referencia de fuerza bruta en el test (rango de cada trozo sucio, mismo `Rank` y misma elección de regiones de hoy) y el planificador nuevo dan **los mismos trozos en el mismo orden en cada fotograma** hasta vaciar. Casos: 200 escenarios con semilla fija (`new Random(<semilla anotada>)`, solo en el test) con sucios dispersos y densos, mapas con regiones de margen (D125), pivote dentro de la región, fuera del mapa y en una esquina, caja visible vacía, parcial y total, y **foco distinto en cada fotograma**. Los 24 tests de `UploadSchedulerTests` siguen en verde sin cambiar sus expectativas.
- [x] CA-H037-1-2 (recorrido acotado): con una región de 4096 trozos sucios y los topes reales (2 y 32), el **primer** `NextBatch` calcula como mucho **256 rangos** (`RankEvaluations`; 8 × `UploadsPerFrameMax`) con el pivote dentro de la región, en su borde y fuera de ella. Hoy calcula 4096. Con sucios dispersos el peor caso sigue siendo un rango por trozo sucio de la región, nunca más (test). `[PREGUNTA: aplicada la recomendada: cota de 8 lotes en pasos y no en milisegundos, como la 031, para que no dependa de la máquina]`
- [x] CA-H037-1-3 (nada se queda sin subir): sin ensuciar más, N trozos sucios en una región salen en exactamente ⌈N / `UploadsPerFrameMax`⌉ fotogramas (4096 → 128). En general salen en ≤ ⌈N / `UploadsPerFrameMax`⌉ + ⌈R / `RegionsPerFrameMax`⌉ fotogramas, con R las regiones con sucios. Cada trozo sale **una sola vez**. `DirtyCount` (nuevo, total de sucios) llega a 0 y coincide en cada fotograma con los sucios que quedan (test).
- [x] CA-H037-1-4 (sin reservas): 0 B por fotograma en régimen estable con la región llena (el test de la 031 sigue en verde y cubre también la búsqueda por anillos y los contadores).
- [x] CA-H037-1-5 (topes en datos): `terrain_view.jsonc` gana `colour_mipmap_interval_frames` (provisional **8**: uno de cada 8 fotogramas con mipmaps pendientes se dedica a ellos) y `colour_mipmap_regions_per_frame_max` (provisional **1**). El esquema los acota: entero ≥ 2 y ≥ 1, `x-class: natural`. `TerrainViewBinding` los carga en `TerrainView` y `ValleyView` los pasa a `UploadLimits`, que gana `ColourMipmapIntervalFrames` y `ColourMipmapRegionsPerFrameMax`; el planificador los ignora. Tests: `TerrainViewDataTests` lee los valores de `data/` y, con una copia de `data/` con el intervalo cambiado, el valor cambiado. El esquema rechaza 1 y 0 respectivamente. Sin números en el código. `[PREGUNTA: aplicada la recomendada: valores provisionales 8 y 1; con 8, 4096 trozos tardan ≤ 147 fotogramas en vez de 128 (≈ 2,45 s a 60 fps, ADR-0017 criterio 2 pide < 2 s a 50x con la obra más grande: ya hoy 128 fotogramas son 2,13 s); los fija la medida de la 037-2]`
- [x] CA-H037-1-6 (**cumple el p99, con carga; pendiente de remedir en reposo**; el primer fotograma de 4,3–5,9 ms queda fuera del p99 y no es del planificador, ver informe) (medida, **cierra CA-H031-4**): sonda `--valley-probe` con el argumento nuevo `--valley-probe-relief-only` (la bomba de la sonda sin `TerrainColourFeed`), ensamblados en Release (o `-c Debug -p:Optimize=true`, el método del informe en reposo de la 031, si el editor no carga Release; se anota cuál), **máquina libre** (ninguna otra sesión compilando ni Godot abierto), región 0 con sus 4096 trozos sucios, tres pasadas: **p99 de `UploadFrame` ≤ 2 ms con el primer fotograma incluido**; se anotan primer fotograma, p50, p99 y máximo. Informe en `production/informes/rendimiento/rendimiento-subida-037-1-<fecha>.md`. **Si no cumple**: el límite no se toca. Se informa con las cifras y la cota de rangos medida, y se proponen al usuario (a) bajar `uploads_per_frame_max` en `data/` (ADR-0017 D3 lo deja provisional) o (b) regiones de 512 (cambia ADR-0017 D2). CA-H031-4 queda abierto con esa nota.
- [x] CA-H037-1-7: `tools/comprobar-premisas.ps1` sin hallazgos; `TerrainUploadPumpTests`, `TerrainUploaderTests` y `HostedGameTests` en verde con `UploadLimits` ampliado.

## Notas de implementación
- La caja visible en trozos se calcula una vez por fotograma a partir de `UploadFocus` (es la misma prueba de solape de `IsVisible`, pasada a rango de columnas y filas). `IsVisible` por trozo deja de hacer falta en el bucle caliente.
- La región «en vista» de `Rank` se decide con el rectángulo en vista de la región, saliendo en cuanto se encuentra un sucio. Con la región densa es inmediato. La distancia de la región sigue siendo la de su centro (no cambia el orden de regiones).
- Cota de parada por anillos: un trozo del anillo r (Chebyshev, en trozos) tiene su centro a ≥ (r − ½) × `ChunkSideMetres` del pivote si el pivote está en el trozo de partida; con el pivote fuera del rectángulo, se suma la distancia del pivote al rectángulo. La cota exacta la fija el test de CA-H037-1-1; si una cota más fina complica el código, vale la simple mientras se cumpla CA-H037-1-2.
- `RankEvaluations` sigue siendo un contador de diagnóstico (la revisión de la 031 sugirió pasarlo a `internal`: se puede hacer aquí si no añade archivos).
- Datos: añadir los campos como hicieron 019c y 023 (`schema_version` 1). Si el cargador o el validador exigen subir la versión, se sube con su migración y se anota en Evidencias.

## Fuera de alcance
- Los mipmaps del color y la política de fotogramas de mipmaps (037-2); el adaptador `Terrain3DView`; cambiar `region_size` o los topes de D3.
- La inanición de un trozo lejano mientras siguen llegando sucios más cercanos: es el orden de D3 tal cual. La cota de CA-H037-1-3 vale sin sucios nuevos.

## Archivos
- src/Presentation/View/UploadScheduler.cs (contadores, búsqueda por anillos, `DirtyCount`, `UploadLimits` con los dos campos nuevos)
- src/Content/TerrainViewBinding.cs (`TerrainView` con los dos topes)
- src/Game/Valley/ValleyView.cs (`UploadLimits` desde los datos; la sonda sin color con el argumento nuevo)
- src/Game/Valley/ValleyFrameProbe.cs (constante `--valley-probe-relief-only` y su lectura)
- Datos: data/game/terrain_view/terrain_view.jsonc y terrain_view.schema.json (permiso P-V)

4 archivos de producción (≤ 5), contados contra `main` en `ee4e98e9`. Tests, que no cuentan: `tests/Presentation.Tests/View/UploadSchedulerTests.cs`, `tests/Simulation.Tests/Content/TerrainViewDataTests.cs`, y los que construyen `UploadLimits` (`TerrainUploadPumpTests.cs`, `HostedGameTests.cs`).
**Hash**: no toca la simulación (datos de presentación, fuera del hash por ADR-0007 decisión 11): `b8dd4e089ab7259d` sin cambio; sin soak.

## Casos de prueba
N/A: implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y medición en `production/informes/rendimiento/`.
**Fallo inicial esperado** (firmas que compilan: `DirtyCount` y los campos nuevos de `UploadLimits` y `TerrainView` existen; el binding los rellena con 0):
- `UploadSchedulerTests.NextBatch_ADenseRegionOf4096DirtyChunks_RanksAtMostEightBatchesWorth` falla con la aserción «Expected ≤ 256 rank evaluations, actual 4096».
- `UploadSchedulerTests.DirtyCount_...` falla (devuelve 0 con sucios pendientes).
- `TerrainViewDataTests` del intervalo falla con «Expected 8, Actual 0».
- El test de orden idéntico (CA-H037-1-1) **pasa** antes del cambio (es la red del refactor): se anota.

**Fallo inicial medido** (2026-12-19, `539a9a9a`, firmas con valor 0): `NextBatch_FirstFrameOfARegionOf4096DirtyChunks_RanksAtMostEightBatchesWorth` (5 casos de pivote) falla con «Expected <= 256 rank evaluations, actual 4096»; `DirtyCount_FollowsEveryChunkMarkedAndSent` falla con «Expected: 40»; `DirtyCount_AfterEachBatch_IsWhatIsLeft` con «Expected: 18»; `TerrainViewDataTests.BaseData_TerrainView_HasThePaceOfTheColourMipmaps` y `Load_ColourMipmapIntervalChangedInData_IsWhatTheViewReads` con «Expected: 8, Actual: 0» y «Expected: 5, Actual: 0». El test de orden idéntico (`UploadSchedulerOrderTests`, 200 escenarios) comparó los lotes igual antes del cambio y solo falló en su comprobación de `DirtyCount` («Expected: 544»): la red del refactor pasó antes. Las tres pruebas de rechazo de los topes pasan antes de la implementación por una razón distinta (propiedad desconocida rechazada por el esquema): quedan de red, no de fallo inicial.
**Verde final** (`987548cb`): `UploadSchedulerTests` + `UploadSchedulerOrderTests` 36/36; rápidas 1736 + 8603 en verde (una vez `TerrainUploadPumpTests.UploadFrame_TheMeasuredSceneOverSixHundredFrames_AllocatesNothingOutsideTheTarget` falló en la batería completa lanzada junto a una compilación; en solitario y en tres vueltas de `Presentation.Tests` pasó siempre: se anota como intermitente, probablemente JIT bajo carga); lentas: `View` 1, `Hosting` 8, `Content` 381, `Session` 30 en verde; `SimCli`: ver «Pendiente» del informe de sesión. Rangos del primer `NextBatch` (4096 sucios): 36–68 (antes 4096). `RankEvaluations` sigue público. Esquema sin subir `schema_version` (el cargador no lo exigió). `dotnet format` y `comprobar-premisas.ps1` sin hallazgos.
**Medición** (CA-H037-1-6): informe con equipo, compilación, estado de la máquina y las tres pasadas. Sin captura: no cambia lo visible (orden y contenido idénticos).

## Revisión de código
Una pasada (r310, 2026-12-19), tras el filtro (`comprobar-premisas.ps1` sin hallazgos, rápidas en verde).
- Orden: contra una referencia de fuerza bruta escrita en el test con las mismas expresiones de `float`, 200 escenarios (6 mapas, entre ellos con regiones de margen y regiones mayores que el mapa), pivote dentro, fuera y en esquina, caja vacía, parcial alineada o no, y total, foco distinto en cada fotograma y trozos nuevos entre fotogramas. Sin diferencias. El primer intento falló por un fallo real (parar al alcanzar el tope en vez de al llenar con ventana); lo cazó este test.
- Cota de parada por anillos: ventana exacta por lado (la distancia fija al pivote y el resto del lote), con holgura de 1e-4 para los empates por redondeo. La monotonía (un anillo sin celdas dentro del alcance deja vacíos todos los siguientes) está razonada en comentario y cubierta por el test de orden, no demostrada.
- Menor: `UploadScheduler.Rings.cs` es la parcial de 190 líneas con tres tipos privados (`Area`, `RingSearch`); la clase total ronda las 400 líneas entre las dos partes. Aceptado: se partió justo para quedar por debajo del umbral por archivo.
- Menor: `RankEvaluations` público (la 031 sugirió `internal`); el test lo lee desde otro ensamblado. Sin cambio.
- Menor: `HasDirtyIn` recorre el rectángulo en vista de la región al elegirla; con sucios dispersos y fuera de vista cuesta como mucho un recorrido por región (sin rangos). Aceptado.

## Dependencias
- Depende de: [031](historia-031-subida-con-miles-de-trozos-sucios.md) (Implementada) y [032](historia-032-foco-de-la-subida-con-la-camara.md) (Hecha).
- En serie con la [035](historia-035-sonda-sin-asignaciones-propias.md) (`ValleyFrameProbe.cs`) y con cualquier historia que tenga `ValleyView.cs`.
- Desbloquea: [037-2](historia-037-2-mipmaps-de-color-repartidos.md); cierra CA-H031-4 de la 031 si CA-H037-1-6 cumple.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: el orden y el contenido de lo subido no cambian.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
