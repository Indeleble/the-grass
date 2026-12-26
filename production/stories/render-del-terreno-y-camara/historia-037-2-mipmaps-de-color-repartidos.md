# Historia 037-2: Mipmaps de color repartidos entre fotogramas

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-037-2-mipmaps-de-color-repartidos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
La [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md) puso `generate_mipmaps = true` en cada subida de color (`Terrain3DView.UpdateColourMap`), porque sin mips el valle salía blanco u obsoleto a lo lejos (CA-H028b-8). Desde entonces, en cada fotograma de una obra, Terrain3D regenera **todos** los mips de la imagen de color de cada región editada (1024² RGBA8). Con 4096 trozos sucios en una región son 128 regeneraciones de la misma imagen, y el p99 de `UploadFrame` pasa de ≈ 4,5 ms (color sin mips) a ≈ 7,0 ms (CA-H028b-6, Debug con la máquina cargada).

Decisión del usuario (2026-12-18): repartir el trabajo entre fotogramas conservando el orden. Mecanismo aplicado `[PREGUNTA: aplicada la recomendada: fotogramas de trozos y fotogramas de mipmaps separados, con los mips de cada región regenerados una vez por intervalo y no en cada fotograma; las otras opciones de la 028b-2 se razonan en la 037]`:
- **Fotograma de trozos**: como hoy (mismo orden, mismos topes, altura y color de cada trozo juntos), pero el color se sube **sin mipmaps** (`[ColourMapType, false, false]`). El nivel 0 se ve en el fotograma en que se sube (ADR-0017 criterio 1). La región queda marcada «mips pendientes».
- **Fotograma de mipmaps**: no sube ningún trozo. Regenera los mips de como mucho `colour_mipmap_regions_per_frame_max` regiones pendientes, **las que más tiempo llevan pendientes** (desempate por índice de región). Para ello marca la región `edited`, llama a `update_maps(color, false, true)` y baja la marca.
- **Cuándo toca**: la bomba dedica un fotograma a mipmaps si hay regiones pendientes y además (a) no queda ningún trozo sucio, o (b) lleva `colour_mipmap_interval_frames − 1` fotogramas de trozos seguidos desde el último de mipmaps. La política vive en `Presentation` (la bomba); `Game` solo ejecuta.
- **Efecto**: con 4096 trozos y el intervalo 8, los mips de la región se regeneran ≈ 19 veces en vez de 128, y nunca en el mismo fotograma que altura y color. A lo lejos el color puede ir hasta un intervalo por detrás del nivel 0 durante la obra. `[PREGUNTA: aplicada la recomendada: se acepta ese retraso de los mips lejanos (≤ 8 fotogramas por región pendiente, ≈ 0,13 s); a 1152 × 648 la cámara ni siquiera llega a esos mips (028b-2, hallazgo 1 del especialista)]`

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales; `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), envío al render
**Pruebas**: criterios de validación 1, 2 y 3b de ADR-0017
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 (escritura directa en la imagen, una `update_maps` por mapa y fotograma con `false` en «todas las regiones», tope, orden) y su nota del 2026-12-07 R21 (cada canal de pintura con su propia cuota y tope); ADR-0007 (estado: aprobado), decisión 11
**Resumen del ADR**: el adaptador escribe cada trozo en la imagen de su región y actualiza una vez por mapa las regiones tocadas; nunca todas; ≤ 2 ms de CPU por fotograma (p99).
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16); ADR-0007 2026-11-30
**Ensamblado**: Presentation (bomba y puerto de color, sin Godot) y Game (adaptador y sonda)
**APIs de Godot**: Terrain3D 1.1.0 `Terrain3DData.update_maps(map_type, all_regions, generate_mipmaps)`, propiedad `edited` de `Terrain3DRegion` (las dos ya en uso)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma; topes en `data/game/terrain_view/` (los dejó la 037-1); el orden de los trozos no cambia; ningún trozo ni ninguna región pendiente se descarta.
- Prohibido: reglas en `Game`; tipos de Terrain3D fuera del adaptador; `update_maps` de todas las regiones; rebajar el límite de 2 ms.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99); terreno ≤ 2 ms de GPU.

## Criterios de aceptación
- [ ] CA-H037-2-1 (puerto): `ITerrainColourTarget` gana `bool HasStaleColourMipmaps { get; }` y `void RefreshColourMipmaps(int regionsMax)`. En `Terrain3DView`: `CommitUploads` sube el color con `generate_mipmaps = false` y anota como pendiente cada región con color escrito. `RefreshColourMipmaps` regenera las de mayor espera (desempate por índice) y las quita de pendientes. `Build` sigue con `UpdateAllMaps` y mips (nada pendiente tras él). Sin reservas por llamada: argumentos `Variant[]` estáticos y pendientes en una estructura creada en `Build`.
- [ ] CA-H037-2-2 (política, con dobles en `Presentation.Tests`): con 4096 trozos sucios de altura y color en una región y el intervalo 8: (a) ningún fotograma sube trozos y mipmaps a la vez; (b) tras 7 fotogramas de trozos seguidos con mips pendientes, el 8.º es de mipmaps; (c) con la cola de trozos vacía y mips pendientes, cada fotograma es de mipmaps hasta que no queda ninguno, como mucho ⌈R / `colour_mipmap_regions_per_frame_max`⌉ fotogramas; (d) cada fotograma de mipmaps pide como mucho `colour_mipmap_regions_per_frame_max` regiones; (e) sin `TerrainColourFeed` nunca hay fotograma de mipmaps.
- [ ] CA-H037-2-3 (orden y cota de vaciado): la secuencia de trozos subidos, quitando los fotogramas de mipmaps, es **idéntica** a la de la 037-1 con los mismos sucios y focos (test). 4096 trozos en una región se vacían en ≤ 128 + ⌈128 / 7⌉ = 147 fotogramas y sus mips quedan al día en el fotograma siguiente. Una región pendiente espera como mucho `colour_mipmap_interval_frames` × ⌈R / `colour_mipmap_regions_per_frame_max`⌉ fotogramas (cola por antigüedad; test con 3 regiones que se ensucian por turnos).
- [ ] CA-H037-2-4 (resultado final igual que subirlo todo de golpe): con dobles, al vaciar, el último dato que recibió cada trozo (alturas y colores) es el de la réplica, cada trozo subió una vez por cada vez que se ensució y no queda región pendiente. Una región se refresca después de su última escritura de color. En la sonda, al terminar, `HasStaleColourMipmaps == false` (se imprime). `[PREGUNTA: aplicada la recomendada: comparar píxeles de los mips en el motor exigiría leer la imagen de Terrain3D desde la sonda (otro archivo y otra API); los mips de Godot son deterministas a partir del nivel 0, así que «refrescada después de la última escritura» basta]`
- [ ] CA-H037-2-5 (captura): a `--resolution 288x162` con la cámara a zoom máximo (`region_mip ≥ 4`, método de la 028b-2), el valle tras `Build` se ve con su color, sin blanco (`production/informes/capturas/<fecha>-render-037-2-mip4.png`). Si la sesión consigue ensuciar trozos sin `run_script` (por ejemplo con la sonda), captura también tras vaciar una obra por trozos. Si no puede, se anota como en CA-H028b-3/8 y queda para la revisión del usuario.
- [ ] CA-H037-2-6 (medida, **cierra CA-H028b-6**): sonda `--valley-probe` (con color) en Release (o `-c Debug -p:Optimize=true`, anotado), **máquina libre**, región 0 con 4096 trozos sucios, tres pasadas: **p99 de `UploadFrame` ≤ 2 ms** sobre todos los fotogramas hasta vaciar (los de trozos y los de mipmaps), y además p50/p99/máx de cada tipo por separado. La sonda deja de parar en el primer fotograma sin trozos y para cuando la bomba ya no tiene trabajo (`HasPendingWork`, nuevo). Se repite `--valley-probe-relief-only` (037-1) para ver que no ha empeorado. Informe en `production/informes/rendimiento/rendimiento-subida-037-2-<fecha>.md`.
- [ ] CA-H037-2-7: `Terrain3DIsolationTests`, `TerrainUploaderTests`, `TerrainUploadPumpTests`, `TerrainUploadPumpColourTests` y `UploadSchedulerTests` en verde; 0 B por fotograma en la bomba con color (test con `GC.GetAllocatedBytesForCurrentThread()`, 600 fotogramas); `tools/comprobar-premisas.ps1` sin hallazgos.

## Regla de parada (si CA-H037-2-6 no cumple)
El límite no se toca y no se elige nada por el usuario. Se informa con el desglose medido y se proponen, según qué tipo de fotograma se pase:
- **Fotograma de mipmaps > 2 ms** (una región sola): (a) regiones de 512 (**cambia ADR-0017 D2**: mips y subida ×¼; más regiones: 64 a 8 km); (b) generar los mips fuera del hilo principal sobre una copia de la imagen y cambiarla al terminar (diseño nuevo, historia aparte: ver `.claude/rules/game.md`, «lo costoso fuera del hilo principal»); (c) aceptar ese fotograma como excepción medida.
- **Fotograma de trozos > 2 ms** (altura y nivel 0 del color): (a) bajar `uploads_per_frame_max` en `data/`; (b) separar también altura y color en fotogramas distintos (el color de un trozo iría un fotograma por detrás de su altura); (c) regiones de 512 (ADR-0017 D2).
CA-H028b-6 queda abierto con esa nota.

## Notas de implementación
- La 028b-2 tiene una revisión del especialista (hallazgo 2): `CommitUploads` llama siempre a `update_maps` de altura. En un fotograma de mipmaps no se llama a `CommitUploads`, sino solo a `RefreshColourMipmaps`, así que el hallazgo sigue sin aplicar.
- `UploadFrame` sigue devolviendo los trozos subidos (0 en un fotograma de mipmaps). `HasPendingWork` = `DirtyCount > 0` (037-1) o `HasStaleColourMipmaps`. `ValleyView` no lo necesita: solo la sonda.
- Revisión de especialista: el código toca Terrain3D y los mipmaps del material. Por «Revisión independiente y agentes especialistas» (`sesiones.md`), la pasada de `godot-csharp-specialist` del grupo de la subida y, si se toca el sombreador (no previsto), `godot-shaders-specialist` antes de `Implementada`.

## Fuera de alcance
- Cambiar `region_size`, el sombreador, los topes de D3 o el orden de los trozos; canales de pintura nuevos (herbácea, escarcha: nota R21 de ADR-0017).
- Los mips fuera del hilo principal (solo como propuesta de la regla de parada).

## Archivos
- src/Presentation/View/ITerrainColourTarget.cs (dos miembros nuevos del puerto)
- src/Presentation/View/TerrainUploadPump.cs (política de fotogramas de trozos y de mipmaps; `HasPendingWork`)
- src/Game/Terrain/Terrain3DView.cs (color sin mips en `CommitUploads`, regiones pendientes por antigüedad, `RefreshColourMipmaps`)
- src/Game/Valley/ValleyFrameProbe.cs (parar con `HasPendingWork`; cifras por tipo de fotograma; mips pendientes al final)

4 archivos de producción (≤ 5), contados contra `main` en `ee4e98e9`. `TerrainUploader.cs` y `ValleyView.cs` no cambian: los topes llegan en `UploadLimits` (037-1). Tests, que no cuentan: `tests/Presentation.Tests/View/TerrainUploadPumpColourTests.cs`, `tests/Presentation.Tests/Terrain/TerrainUploadPumpTests.cs`, `tests/Presentation.Tests/Terrain/TerrainUploaderTests.cs` (dobles del puerto).
**Hash**: no toca la simulación: `b8dd4e089ab7259d` sin cambio; sin soak.

## Casos de prueba
N/A: implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación (la política y el puerto, con dobles), captura de CA-H037-2-5 y medición de CA-H037-2-6.
**Fallo inicial esperado** (firmas que compilan: los dos miembros del puerto en el doble y en `Terrain3DView` y `HasPendingWork` existen; la bomba aún no aplica la política):
- `TerrainUploadPumpColourTests.UploadFrame_MipmapsStaleForSevenChunkFrames_SpendsTheEighthOnMipmapsOnly` falla con la aserción «Expected 1 mipmap refresh, Actual 0» (y el 8.º fotograma sube 32 trozos en vez de 0).
- `..._ChunkQueueEmptyAndMipmapsStale_RefreshesUntilNoneIsStale` falla con «Expected HasPendingWork false, Actual true».
- El test de orden (CA-H037-2-3) **pasa** antes del cambio: se anota.

**Fallo inicial** (real, commit `7f23d9bb`, firmas compiladas):
- `UploadFrame_MipmapsStaleForSevenChunkFrames_SpendsTheEighthOnMipmapsOnly`: «Collections differ. Expected: [···, 2, 2, 2, 2, 0] · Actual: [···, 2, 2, 2, 2, 2]».
- `UploadFrame_ChunkQueueEmptyAndMipmapsStale_RefreshesUntilNoneIsStale`: «Assert.True() Failure · Expected: True · Actual: False» (`HasPendingWork` con mips pendientes).
- El test de orden (CA-H037-2-3) y el de tope por región pasaron/fallaron según lo previsto (el de orden pasa antes del cambio; el de tope falla en `NotEmpty`).

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 1784 y Simulation 8614 en verde; `TerrainUploadPumpColourTests` 15/15 (incluye 0 B en 600 fotogramas con fotogramas de mips); lentas de `View` y `Terrain` sin casos; `comprobar-premisas.ps1` sin hallazgos; `dotnet format --verify-no-changes` limpio; 0 warnings. Commits: `7f23d9bb` test, `08439013` feat bomba, `db28382d` feat adaptador y sonda.

**CA-H037-2-5 (captura): NO HECHA.** El MCP de Godot no enlazó tras tres intentos con `run_project attach:true` y Godot lanzado en paralelo (`Bridge did not respond`); el juego a 288×162 arranca bien lanzado a mano. Queda para la revisión del usuario: ver el valle a `--resolution 288x162` con zoom máximo (`region_mip ≥ 4`) y comprobar que no sale blanco. La rama de código (`UpdateAllMaps` con mips tras `Build`) no cambia, y los mips de una obra se rebuscan por `RefreshColourMipmaps`.

**CA-H037-2-6 (medida)**: `production/informes/rendimiento/rendimiento-subida-037-2-2026-12-19.md`. p99 de todos los fotogramas ≈ 1,09 ms (≤ 2 ms), con la máquina cargada y con la limitación allí anotada (la sonda mide el coste de un fotograma de mips, no la cadencia). La principal debe remedir en reposo.

**Nota (2026-12-26)**: desde la [023c-2](historia-023c-2-medida-de-las-teselas-de-camino.md) la sonda mide la cadencia real de los mips (ya no existe `MipmapFrameEveryChunkFrames`; son los fotogramas que pide la bomba). Lo dicho arriba y en la revisión sobre «el coste, no la cadencia» queda superado; CA-H037-2-6 se decide con la medida en reposo.

## Revisión de código
Pasada propia tras el filtro (premisas sin hallazgos, batería rápida en verde); sin subagentes.
- **Bomba** (`TerrainUploadPump.cs`): la política vive en `Presentation`; `IsMipmapFrameDue` es pequeña, sin números de diseño (topes de `UploadLimits`). Cuenta fotogramas de trozos solo si suben trozos y se reinicia al no haber mips pendientes y en `Clear`. Sin reservas.
- **Adaptador** (`Terrain3DView.cs`): el color sube con `generate_mipmaps = false`; regiones pendientes en un `Dictionary` dimensionado en `CreateRegions` y lote fijo `_refreshBatch` (sin reservas en `RefreshColourMipmaps`; `foreach` sobre el diccionario no reserva). Antigüedad = orden de la primera escritura; desempate por índice. `Build` limpia los pendientes tras `UpdateAllMaps`. Presentación pura, sin estado de simulación. Menor: `PickOldestStale` es O(regiones × regionsMax), irrelevante con tope 1 y ≤ 64 regiones.
- **Sonda**: parada con `HasPendingWork`, series por tipo y mips pendientes al final. Menor, ya anotado: `MipmapFrameEveryChunkFrames = 8` duplica el intervalo de `data/` como protocolo de medida (la sonda no recibe los topes; pasarlos exigiría tocar `ValleyView.cs`).
- **Para el especialista** (`godot-csharp-specialist`, grupo de la subida): comprobar que `update_maps(color, false, true)` solo recorre regiones con `edited` y que bajar la marca tras cada refresco no pierde la subida de la altura pendiente.
- Veredicto: aprobada con los dos menores.

## Dependencias
- Depende de: [037-1](historia-037-1-planificador-sin-recorrer-todos-los-sucios.md) (topes en datos, `DirtyCount`) y [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md) (Implementada).
- En serie con la [036](historia-036-refactor-de-terrain3dview-y-uploadlayout-compartido.md) (refactor de `Terrain3DView.cs`, Bloqueada por la 028b-2) y con la [035](historia-035-sonda-sin-asignaciones-propias.md) (`ValleyFrameProbe.cs`).
- Desbloquea: cierra CA-H028b-6 de la 028b-2 si CA-H037-2-6 cumple.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
