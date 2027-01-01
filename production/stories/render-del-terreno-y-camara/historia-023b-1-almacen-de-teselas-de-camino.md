# Historia 023b-1: Almacén de teselas de camino en el adaptador

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Integración (reparto de capas con test sin motor; el camino del motor se ve en la 023b-2)
> **Estimación**: M
> **Rama**: sesion/r647-023b1
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 1 de 3 de la [023b](historia-023b-sombreador-de-caminos.md). El adaptador implementa el puerto `IRoadFieldTarget` de la [023a](historia-023a-puerto-y-tope-de-teselas-de-camino.md) (Hecha) guardando cada tesela en una capa de una matriz de texturas, con una textura de indirección por trozo. No pinta nada: el sombreador es de la 023b-2. Todo lo decidido está en el «Contrato del campo» de la 023b (puntos 1 y 2; el 4 cae con CA-H023b-3).

**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D1 (solo el adaptador nombra Terrain3D), D2 con su nota del 2026-12-16, D3 y D7
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game y Presentation
**APIs de Godot**: `Texture2DArray` (`create_from_images`, `update_layer`), `ImageTexture` (`update`), `Image.Format.Rgh` y `Image.Format.Rh`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el adaptador nombra tipos de Terrain3D; `Presentation` sin Godot.
- Prohibido: reservar memoria por fotograma (las imágenes de trabajo se crean una vez); modificar `src/Game/addons/terrain_3d/`.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [x] CA-H023b1-1 (antes CA-H023b-1): `ITerrainView` incluye `IRoadFieldTarget` y `Terrain3DView` lo implementa delegando en `Terrain3DRoadField` (se llama `RoadTileTextures`: ver Desviaciones); `Terrain3DIsolationTests` sigue en verde (ningún tipo de Terrain3D fuera del adaptador). — compila (`ITerrainView` con el puerto, doble de `TerrainUploaderTests` ampliado) y `Terrain3DIsolationTests` en verde.
- [x] CA-H023b1-2 (CA-H023b-8, reparto sin motor): `RoadTileSlots` (en `Presentation/View`, sin Godot) da una capa libre a cada trozo que recibe tesela, devuelve la misma capa si el trozo ya la tenía, libera la capa con `RemoveTile` y la reutiliza la tesela siguiente. Con el tope de `road_tiles_resident_max` lleno, la tesela que no cabe no se escribe, se cuenta y se anota una vez por commit en el registro de diagnóstico, y las ya residentes siguen. Tests escritos antes; aserción que falla con la firma vacía: «capa del trozo 7 = 0» frente a −1 (o la excepción de no implementado). — `RoadTileSlotsTests` (12 casos: primera capa libre, misma capa, liberar y reutilizar, tope lleno sin escribir y con las residentes intactas, residente que reescribe con el tope lleno, una línea de diagnóstico por commit y ninguna sin descartes, cabe tras liberar, tamaños no positivos).
- [x] CA-H023b1-3 (formato, contrato punto 2): cada capa es una imagen `Rgh` de `SamplesPerSide²` (65 × 65 con los datos de hoy): R = distancia en metros con signo (mm / 1000), G = tipo (0, 1, 2). La indirección es una imagen `Rh` de `ChunksX × ChunksZ` con 0 = sin camino y `capa + 1`. `WriteTile` escribe la capa con `update_layer` y el texel de indirección; `CommitTiles` sube la indirección una vez si cambió. Sin reservas: las imágenes y los búferes de trabajo se crean en `Build`. Se comprueba leyendo el código en la revisión y, en el motor, con la captura de la 023b-2. — por lectura de código (`RoadTileTextures`: `SetData` desde un búfer de medios flotantes creado en el constructor, `UpdateLayer`, `SetPixel` de la indirección y `ImageTexture.Update` solo si cambió). En el motor queda para la captura de la 023b-2.
- [x] CA-H023b1-4: `Build` sin `TerrainBuildSource.Roads` no crea el almacén y `WriteTile`, `RemoveTile` y `CommitTiles` lanzan `InvalidOperationException` con un mensaje que lo dice, como `UploadChunk` antes de `Build`. Test sin motor sobre `RoadTileSlots` para lo que no necesita Godot; lo demás, en la revisión. — `TheErrorOfAViewBuiltWithoutRoads_IsAnInvalidOperationThatSaysSo`; el resto (`RoadsBuilt()` en `Terrain3DView`), por lectura.
- [x] CA-H023b1-5 (deuda menor 3 de la revisión de la 028b-2): el comentario de `TerrainBuildSource.Colours` deja de decir «el suelo conserva su color liso» (ahora es blanco). — dice «the ground stays white».

## Notas de implementación
- `Terrain3DRoadField.cs` (nuevo, en `src/Game/Terrain/`): dueño de la matriz, de la indirección y de las imágenes de trabajo. `Terrain3DView` solo la crea en `Build` y le pasa las llamadas del puerto; así no crece por encima de su tamaño de hoy (349 líneas, la 036 lo baja). `[PREGUNTA: aplicada la recomendada: clase de motor aparte en vez de ampliar Terrain3DView, que ya pasa del umbral de ~300 líneas]`
- `TerrainBuildSource.Roads` (nuevo, opcional, `init`): el tope de capas residentes, las medidas del campo (`RoadFieldSettings`) y el aspecto que la 023b-0 deja en `data/` (color del construido, ancho del borde, las tres fracciones de la obra y del borde, y los tres valores del borde irregular), aunque hasta la 023b-2 solo se use el tope: así la 023b-2 no vuelve a tocar este archivo. Lo rellena `ValleyView` en la 023b-2. Sin él, el valle de hoy se construye igual.
- Las texturas no se dan aún al sombreador (la 023b-2 las enlaza con `set_shader_param`): un parámetro que el sombreador no declara no se envía.
- La capa nueva se crea entera en `Build` (tope × 65² × 4 B; ≈ 17 MB con 1024) `[PREGUNTA: aplicada la recomendada: reservar el tope al construir, sin crecer en partida]`.

## Fuera de alcance
- Pintar (023b-2); alimentar desde la partida (023c).

## Archivos
- src/Game/Terrain/ITerrainView.cs
- src/Game/Terrain/Terrain3DView.cs (delega el puerto; tras la 036)
- src/Game/Terrain/RoadTileTextures.cs (nuevo; previsto como `Terrain3DRoadField.cs`)
- src/Game/Terrain/TerrainBuildSource.cs (propiedad `Roads`, registros `TerrainRoadSource` y `TerrainRoadLook`; comentario de `Colours`)
- src/Presentation/View/RoadTileSlots.cs (nuevo, sin Godot)

5 archivos de producción. Tests: tests/Presentation.Tests/View/RoadTileSlotsTests.cs (nuevo); tests/Presentation.Tests/Terrain/TerrainUploaderTests.cs (su doble de `ITerrainView` gana los tres métodos del puerto); `Terrain3DIsolationTests` existente.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación para CA-H023b1-2 y -4; el resto, revisión y la captura de la 023b-2.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadTileSlotsTests" -m:1` con las firmas vacías de `RoadTileSlots` (sus miembros lanzan `NotImplementedException`; `NotBuiltError` devuelve una excepción sin mensaje). Con error: 14, Superado: 0.
```
ANonPositiveSize_IsRejected(chunkCount: 0, layersMax: 4) [FAIL]
  Assert.Throws() Failure: Exception type was not an exact match
  Expected: typeof(System.ArgumentOutOfRangeException)
  Actual:   typeof(System.NotImplementedException)
TheErrorOfAViewBuiltWithoutRoads_IsAnInvalidOperationThatSaysSo [FAIL]
  Assert.Contains() Failure: Sub-string not found
AChunkThatGetsATile_GetsTheFirstFreeLayer [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
```
**Verde final**: `dotnet test tests/Presentation.Tests --filter "RoadTileSlotsTests|Terrain3DIsolationTests|TerrainUploaderTests" -m:1`: 21 superadas, 0 con error. Batería rápida `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2262 superadas, Simulation 9148 superadas (1 omitida), 0 con error. `dotnet build src/Game/TheGrass.Game.csproj`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes` sobre lo tocado: limpio. `comprobar-premisas.ps1 -Rama`: sin hallazgos. SimCli `--seed 1 --days 1`: `day=1 time=12:00 total=b8dd4e089ab7259d` (igual; ni la simulación ni `data/` cambian, así que no hacen falta lentas). Commits: test `be375702` → feat `c0d95362` → fix `b0a503a8`.

**Desviaciones y decisiones propias**:
- La clase de motor se llama `RoadTileTextures`, no `Terrain3DRoadField`: `Terrain3DIsolationTests` marca cualquier `\bTerrain3D\w*` fuera de `Terrain3DView.cs`, y la clase no usa ningún tipo de Terrain3D (solo `Texture2DArray`, `ImageTexture` e `Image`). Mismo número de archivos.
- El registro de diagnóstico es `GD.PushWarning`, una línea por commit con descartes («road field: N tiles did not fit in the M resident layers (T since the build)»); `RoadTileSlots` recibe la salida como `Action<string>` para probarlo sin motor.
- La capa liberada es la siguiente que se da (pila de capas libres); la primera capa que se da es la 0.
- Límite técnico: `TilesResidentMax` ≤ 2047 (la indirección guarda `capa + 1` en un medio flotante, exacto hasta 2048); por encima, `ArgumentException` en `Build` antes de tocar el terreno (commit `fix`).
- `Texture2DArray.CreateFromImages` recibe la misma imagen en blanco repetida en todas las capas (la matriz las copia); la reserva en la tarjeta sigue siendo la del tope (≈ 17 MB con 1024).
- `TerrainRoadLook` lleva color y ancho del borde en el constructor y el resto como `init` (umbral de 4 parámetros).
- La escritura de muestras usa `Image.SetData` desde un `byte[]` creado una vez; el paso a `PackedByteArray` copia en memoria nativa, sin basura gestionada. Coste por tesela sin medir (2 ms p99 se mide con la 023b-2/023c en el motor).

**Arreglos de la revisión previa r649** (4 menores; test `26460084` → fix `d2463dca`):
- (2) `RoadTileSlots.ForView(layout, field, …)` rechaza con `ArgumentException` un mapa que no sea de trozos enteros y un campo cuyo lado de trozo no coincida con el de la vista (`ChunkSideCells × CellSideMetres × 1000`, redondeado a mm); `RoadTileTextures` la usa, y su `<exception>` ya dice lo que se comprueba.
- (3) `NotBuiltError(viewBuilt)`: «has not been built» si la vista no se ha construido (como `UploadChunk`), «built without roads» si se construyó sin caminos. Se deja en `RoadTileSlots` para poder probar los mensajes sin motor.
- (4) `LayerOf`, `TryAssign` y `Release` lanzan `ArgumentOutOfRangeException` fuera de rango.
- (1) `RoadTileTextures : IDisposable` libera la matriz, la indirección y sus imágenes; `Build` libera el almacén anterior antes de cambiarlo. **Sin test**: necesita el motor (los tipos de Godot no se crean en xUnit); se comprueba leyendo el código.
- Fallo inicial (firmas que compilan, `ForView` lanza `NotImplementedException`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadTileSlotsTests" -m:1` → Con error: 7, Superado: 14. `AChunkOutsideTheView_IsRejectedAsOutOfRange(-1)`: «Expected: typeof(System.ArgumentOutOfRangeException) Actual: typeof(System.IndexOutOfRangeException)»; `TheErrorOfAViewNeverBuilt_SaysItHasNotBeenBuilt`: «Assert.Contains() Failure: Sub-string not found»; `ForAView_AFieldWithAnotherChunkSide_IsRejected`: «Expected: typeof(System.ArgumentException) Actual: typeof(System.NotImplementedException)».
- Verde final: el mismo filtro, 21 superadas. Batería rápida `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2269, Simulation 9148 (1 omitida), 0 con error. `dotnet build src/Game/TheGrass.Game.csproj --no-incremental`: 0 advertencias, 0 errores. Ni la simulación ni `data/` cambian.

**Pendiente (no es hallazgo)**: verlo en el motor con la captura de la 023b-2, que enlaza las texturas al sombreador; en esta historia no se dibuja nada y no hay captura que tomar.

## Dependencias
- Depende de: [023b-0](historia-023b-0-datos-del-camino-dibujado.md) (tope en datos), [023a](historia-023a-puerto-y-tope-de-teselas-de-camino.md) (Hecha), [036](historia-036-refactor-de-terrain3dview-y-uploadlayout-compartido.md) (mismo `Terrain3DView.cs`).
- Desbloquea: [023b-2](historia-023b-2-caminos-en-el-sombreador.md).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A; hash del día 1 12:00 igual)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no pinta; la captura es de la 023b-2.)
- [ ] /revisar-codigo aprobado. (Autorrevisión abajo; falta la revisión independiente previa a integrar.)

## Revisión de código
**Autorrevisión** (sesión r647-023b1, 2026-12-22), tras el filtro sin modelo (`comprobar-premisas.ps1 -Rama`: sin hallazgos; batería rápida en verde). Leídos `RoadTileSlots.cs`, `RoadTileTextures.cs`, `TerrainBuildSource.cs`, `ITerrainView.cs` y el diff de `Terrain3DView.cs`.
- Arquitectura: `RoadTileSlots` en Presentation sin Godot; `RoadTileTextures` solo usa tipos de Godot, ninguno de Terrain3D; `Terrain3DIsolationTests` en verde. Sin valores de diseño en el código: el tope y las medidas llegan en `TerrainRoadSource`; las constantes son técnicas (límite del medio flotante, bytes por canal, mm por m) y llevan su comentario.
- Sin reservas por fotograma: búfer de muestras, imagen de trabajo, imagen de indirección y pila de capas se crean una vez; la línea de diagnóstico solo se forma cuando hay descartes.
- Defecto encontrado y arreglado: `Build` creaba el almacén después de rehacer el terreno, así que un tope inválido dejaba el suelo nuevo con el almacén viejo (commit `b0a503a8`).
- Tamaño: `Terrain3DView.cs` pasa de 322 a 336 líneas (por debajo de las 349 que fijaba la ficha); `RoadTileTextures` ~140; métodos ≤ 30 líneas.
- Menor: un `chunkIndex` fuera de rango daba `IndexOutOfRangeException` en vez de `ArgumentOutOfRangeException`; arreglado tras la revisión r649 (hallazgo 4).
- Pendiente de medir en el motor (023b-2/023c): coste de `SetData` + `UpdateLayer` por tesela frente al límite de 2 ms p99.
Veredicto de la autorrevisión: sin defectos abiertos; necesita la revisión independiente antes de integrar.

**Revisión independiente previa** (r649-previa-023b1, 2026-12-22): CON DEFECTOS, 4 menores, arreglados en la rama (ver «Arreglos de la revisión previa r649» en Evidencias). Falta el repaso del revisor sobre `26460084..`.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
