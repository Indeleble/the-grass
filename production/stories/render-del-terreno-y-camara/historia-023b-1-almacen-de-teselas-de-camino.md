# Historia 023b-1: Almacén de teselas de camino en el adaptador

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso (sesión r647-023b1). 5 archivos de producción, recontados contra `main` en `3a7671a0` el 2026-12-22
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
- [ ] CA-H023b1-1 (antes CA-H023b-1): `ITerrainView` incluye `IRoadFieldTarget` y `Terrain3DView` lo implementa delegando en `Terrain3DRoadField`; `Terrain3DIsolationTests` sigue en verde (ningún tipo de Terrain3D fuera del adaptador).
- [ ] CA-H023b1-2 (CA-H023b-8, reparto sin motor): `RoadTileSlots` (en `Presentation/View`, sin Godot) da una capa libre a cada trozo que recibe tesela, devuelve la misma capa si el trozo ya la tenía, libera la capa con `RemoveTile` y la reutiliza la tesela siguiente. Con el tope de `road_tiles_resident_max` lleno, la tesela que no cabe no se escribe, se cuenta y se anota una vez por commit en el registro de diagnóstico, y las ya residentes siguen. Tests escritos antes; aserción que falla con la firma vacía: «capa del trozo 7 = 0» frente a −1 (o la excepción de no implementado).
- [ ] CA-H023b1-3 (formato, contrato punto 2): cada capa es una imagen `Rgh` de `SamplesPerSide²` (65 × 65 con los datos de hoy): R = distancia en metros con signo (mm / 1000), G = tipo (0, 1, 2). La indirección es una imagen `Rh` de `ChunksX × ChunksZ` con 0 = sin camino y `capa + 1`. `WriteTile` escribe la capa con `update_layer` y el texel de indirección; `CommitTiles` sube la indirección una vez si cambió. Sin reservas: las imágenes y los búferes de trabajo se crean en `Build`. Se comprueba leyendo el código en la revisión y, en el motor, con la captura de la 023b-2.
- [ ] CA-H023b1-4: `Build` sin `TerrainBuildSource.Roads` no crea el almacén y `WriteTile`, `RemoveTile` y `CommitTiles` lanzan `InvalidOperationException` con un mensaje que lo dice, como `UploadChunk` antes de `Build`. Test sin motor sobre `RoadTileSlots` para lo que no necesita Godot; lo demás, en la revisión.
- [ ] CA-H023b1-5 (deuda menor 3 de la revisión de la 028b-2): el comentario de `TerrainBuildSource.Colours` deja de decir «el suelo conserva su color liso» (ahora es blanco).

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
- src/Game/Terrain/Terrain3DRoadField.cs (nuevo)
- src/Game/Terrain/TerrainBuildSource.cs (propiedad `Roads`; comentario de `Colours`)
- src/Presentation/View/RoadTileSlots.cs (nuevo, sin Godot)

5 archivos de producción. Tests: tests/Presentation.Tests/View/RoadTileSlotsTests.cs (nuevo); `Terrain3DIsolationTests` existente.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [023b-0](historia-023b-0-datos-del-camino-dibujado.md) (tope en datos), [023a](historia-023a-puerto-y-tope-de-teselas-de-camino.md) (Hecha), [036](historia-036-refactor-de-terrain3dview-y-uploadlayout-compartido.md) (mismo `Terrain3DView.cs`).
- Desbloquea: [023b-2](historia-023b-2-caminos-en-el-sombreador.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no pinta; la captura es de la 023b-2.)
- [ ] /revisar-codigo aprobado.
