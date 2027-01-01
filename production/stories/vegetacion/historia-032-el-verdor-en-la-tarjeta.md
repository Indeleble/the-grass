# Historia 032: El verdor llega a la tarjeta gráfica

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Integración (el reparto en la textura, con test sin motor; el camino del motor se ve en la 032b)
> **Estimación**: M
> **Rama**: sesion/r1012-veg032
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (parte)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado)
**Resumen del ADR**: 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21).
**Versión del ADR**: 0017 = 2026-12-07 (nota 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: Las de ADR-0017 D3 (a verificar en la historia)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [x] El adaptador del terreno guarda el verde y la seca de cada celda en texturas propias, no en la imagen de color de Terrain3D, y cumple el puerto `IGreeneryTarget` (031). — compila; el camino del motor (`GreeneryTextures`) no se ha ejecutado, se ve en la 032b
- [x] Cada celda de un trozo cae en su sitio de la textura, también en los bordes del mapa y entre regiones: lo decide `GreeneryTextureSlots`, con test sin motor. — `Write_EveryChunk_PutsEachCellInItsTexel`
- [x] Escribir un trozo no reserva memoria: imágenes y búferes se crean al construir. Reconstruir el terreno libera los anteriores. — `BlockOf_AfterTheSlotsAreBuilt_DoesNotAllocate` (reparto); en el motor, `BlitRect` por bloque de 512 bytes y liberar con `Dispose`, por lectura
- [x] Sin fuente de verdor al construir, no se crean texturas y escribir un trozo da un error que lo dice. — `NotBuiltError_SaysWhatIsMissing` y `Terrain3DView.GreeneryBuilt`
- [ ] El suelo se ve igual que antes: nada lee todavía las texturas (captura antes y después). — **captura pendiente** (ver Evidencias)
- [x] Rendimiento: sin impacto en el juego hasta la 032b, que conecta la fuente de verdor y mide la subida. — nadie da `TerrainBuildSource.Greenery` todavía

## Notas de implementación
- Sigue la forma de `RoadTileTextures` (render 023b-1). Ningún tipo de Terrain3D sale del adaptador (`Terrain3DIsolationTests`).
- `godot-shaders-specialist` revisa la 032 y la 032b juntas, antes de `Implementada` la segunda.
- `Presentation.Tests` compila `TerrainBuildSource.cs` enlazado: lo que se le añada solo puede usar tipos de `Presentation`.

## Fuera de alcance
- Pintar el suelo de verde: 032b.
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Presentation/View/GreeneryTextureSlots.cs (nuevo; el reparto de celdas en la textura, sin Godot, como `RoadTileSlots`)
- src/Game/Terrain/GreeneryTextures.cs (nuevo)
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/TerrainBuildSource.cs
- src/Presentation/View/TerrainRenderGrid.cs (`FillBlock<T>` pasa a `internal` para no repetir la regla del borde)
- Test: tests/Presentation.Tests/View/GreeneryTextureSlotsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde para lo que no necesita el motor; captura del suelo sin cambios en `production/informes/evidencias/vegetacion-032/`.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~GreeneryTextureSlotsTests" -m:1`, con firmas que solo lanzan `NotImplementedException`: 16 de 16 fallan. Entre ellas, por aserción:

```
Write_AChunkOfAnotherSize_SaysHowManyCellsItHas(greenCells: 256, dryCells: 257)
   Assert.Throws() Failure: Exception type was not an exact match
   Expected: typeof(System.ArgumentException)
   Actual:   typeof(System.NotImplementedException)
Write_AChunkOutsideTheMap_IsRefused(chunk: 9)
   Expected: typeof(System.ArgumentOutOfRangeException)
   Actual:   typeof(System.NotImplementedException)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3206 pasan; Simulation 10965 pasan y 1 omitido; 0 fallan. Build sin warnings y `dotnet format --verify-no-changes` limpio. No hay cambios en `src/Simulation`, `src/Content` ni `data/`: sin lentas, hash ni soak.

**Captura: NO VERIFICADA.** `run_project` del MCP de Godot pide una confirmación que una sesión sin usuario no puede dar, y no se ha rodeado. El proyecto importa en headless, pero eso no ejecuta las texturas. Qué debe mirar: (1) el suelo del valle, igual que en `main`; (2) en la 032b, al dar la fuente de verdor, que `Build` no dé errores de `Texture2DArray` (`Rg8`).

**Arreglos de la revisión previa** (2026-12-27, `previa-r1012-veg032.md`):
- Hallazgo 1: `GreeneryTextureSlots` da capa, celda y bytes de cada bloque; `GreeneryTextures` conserva una imagen `Rg8` por capa y hace `BlitRect`; sobran las copias `byte[]` de las capas. **Fallo inicial** (`28fcecdd2`, firmas que lanzan): fallan los tests del reparto; por aserción, `Expected: typeof(System.ArgumentOutOfRangeException)` / `Actual: typeof(System.NotImplementedException)`.
- Hallazgo 2: historia 032c.
- Hallazgo 3: las imágenes de capa se conservan y `Dispose` las libera; el array se libera al terminar el constructor (`Array<Image>` no es `IDisposable`: se libera el `Array` que lleva debajo).
- Hallazgo 4: la réplica se comprueba antes de crear nada en el motor; el constructor y `Terrain3DView.GreeneryFor` sueltan lo creado y relanzan; el array de texturas se libera antes del `throw`.
- Hallazgos 3 y 4 y el camino de `BlitRect`: sin test (tipos de Godot), por lectura y compilación.
- **Verde final** tras los arreglos: rápidas, Presentation 3207 y Simulation 11005 (1 omitido), 0 fallan; build sin warnings y formato limpio.

**Decisiones propias** (`[PREGUNTA: aplicada la recomendada]`):
- Una sola `Texture2DArray` `Rg8` (rojo el verde, verde la seca), una capa por región y un texel por celda; sin mipmaps (la 032b decide cómo muestrea).
- Un commit sube enteras las capas tocadas (`UpdateLayer` con la imagen de la capa); la cuota de regiones de la cola de la 031 la acota.
- La fuente de verdor es la réplica (`GreeneryReplica`) y `Build` escribe todo lo que ya tiene: al reconstruir, la cola no vuelve a marcar lo que no cambia. La carga inicial no se repite en la cola (032c).
- En memoria queda una imagen nativa por capa, del mismo tamaño que la de la tarjeta (2 bytes por celda de la rejilla dibujada).

**Desviaciones:** la 031 estaba integrada pero sin cerrar (`Implementada`). `godot-shaders-specialist` revisará la 032 junto a la 032b (Notas de implementación).

## Revisión de código
Autorrevisión de `e5ad52b5c` (2026-12-27), tras `comprobar-antes-de-revisar.ps1` y `comprobar-deuda.ps1` sin hallazgos. **Aprobada, sin hallazgos abiertos**; falta la revisión independiente antes de integrar.
- Capas: el reparto está en `Presentation`, sin Godot; ningún tipo de Terrain3D sale del adaptador; la vista solo lee la réplica.
- Bordes: el margen repite la celda del borde con la misma regla que las alturas; un trozo toca una sola región.
- Repaso de los arreglos (`a5ed11eda`): falta el del revisor independiente.
- APIs: `Image.CreateEmpty`, `BlitRect`, `SetData`, `Texture2DArray.CreateFromImages` y `UpdateLayer` compilan contra Godot 4.7.2 mono (`BlitRect`, como `Terrain3DView.BlitBlock`); no ejecutadas aquí.
- Sin verificar: asignaciones del lado del motor y coste de subir una capa (se miden en la 032b).
- `Terrain3DView` pasa del umbral orientativo de 300 líneas (ya lo hacía): es el único adaptador que puede nombrar Terrain3D y lo añadido es el puerto.

## Dependencias
- Depende de: 031.
- Desbloquea: 032b.
- Conflictos: ninguno abierto (render 023b-2 y 023c, Hechas).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo; la hierba en grava se revisa aparte (032b queda abierta)
