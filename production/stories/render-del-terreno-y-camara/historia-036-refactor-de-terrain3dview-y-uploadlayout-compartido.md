# Historia 036: Refactor de `Terrain3DView`, `UploadLayout` compartido y el caso del pico vertical

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r642-036
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
- **Estructura (hallazgo 13)**. `Terrain3DView.cs` tiene 295 líneas y duplica `WriteBlock` (alturas) y `WriteColourBlock` (colores): ambos copian un bloque de 16 × 16 al mapa de la región, marcan `edited` y añaden a `_pending`. `UploadLayout` se construye en tres sitios: `TerrainUploader.UploadLayoutOf` (`TerrainUploader.cs:44`), `ValleyView.ProbeSetupOf` (`ValleyView.cs:88-96`) y lo recibe la sonda en `ValleyProbeSetup`. Una cuarta función de escritura de mapa (caminos, 023b) dejaría la clase sobre el umbral de ~300 líneas de `.claude/rules/codigo.md`. Además `WriteWholeColours` repite lo que hace `TerrainUploadPump.UploadColoursOf` (en `Presentation`, fuera de esta historia: ver Fuera de alcance).
- **Pico vertical (hallazgo 14)**. `Terrain3DView.ApplySurfaceShader` da a `cull_margin` solo `drawOffsetMetres` (`Terrain3DView.cs:186`: 0,25 m con celda de 0,5 m). Que un pico de terraformación posterior al `Build` suba el rango vertical y el motor lo recalcule depende de `update_maps`, y la ficha [019b-4](historia-019b-4-recorte-vertical-del-relieve.md) dejó la causa en `UNVERIFIED`. Nunca se ha probado con el motor.

**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D1 a D3
**Resumen del ADR**: los datos de altura y color se escriben en las imágenes de la región y se envían con una sola actualización por mapa.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: `Image.BlitRect`, `Terrain3DData.update_maps`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma (0 B de `UploadFrame`, 030); solo el adaptador nombra tipos de Terrain3D.
- Prohibido: modificar `src/Game/addons/terrain_3d/`; cambiar lo que se ve.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [x] CA-H036-1 (refactor, commit aparte): `WriteBlock` y `WriteColourBlock` se reducen a un único método de escritura de bloque (o un `ColourBlockWriter` pequeño) que recibe la imagen, el bloque y el mapa de origen; `Terrain3DView.cs` baja de 295 líneas y de la duplicación. Comportamiento idéntico: `Terrain3DIsolationTests` en verde y la medida de `UploadFrame` igual o mejor (0 B por fotograma, p99 en el límite de la 030). — `6870ff40`: `TerrainBlockImages` (nuevo) convierte el bloque a imagen `Rf` o `Rgba8` con búferes hechos una vez; `BlitBlock(mapa, imagen, bloque, región)` es la única escritura. `Terrain3DIsolationTests` en verde. **Líneas: 308 tras este commit, 322 al final** (no baja de 295): la clase tenía 349 al empezar, porque la 037-2/037-3 le añadió el refresco de mipmaps después de escribirse el criterio. `[PREGUNTA: aplicada la recomendada: se acepta por encima de ~300 con la duplicación quitada; la cuarta escritura (023b) cuesta una llamada a `BlitBlock`. Bajar más pide sacar el material o los mipmaps a otro archivo, y `Terrain3DIsolationTests` solo deja a `Terrain3DView.cs` nombrar Terrain3D: decisión de la principal]`. **Medida de `UploadFrame` pendiente** (valle en marcha; los búferes siguen creándose una sola vez, sin `new` por bloque).
- [x] CA-H036-2 (refactor, commit aparte): `UploadLayout` se construye en un solo sitio, expuesto por `TerrainUploader` (propiedad o método que reutiliza `UploadLayoutOf`); `ValleyView` y la sonda lo reciben de ahí, y se quita la copia de `ValleyView.ProbeSetupOf` (era la sugerencia 1 de la revisión de la 019c, aplazada en la 031). — `3503dd36`: `TerrainUploader.Layout`; `ValleyView.ProbeSetupOf` lo pasa a la sonda en `ValleyProbeSetup` (la sonda no cambia).
- [ ] CA-H036-3 (funcional, commit aparte, después del refactor): caso del pico vertical en el valle. Tras `Build`, se sube un trozo a +200 m con `UploadChunk`/`CommitUploads`, y se mira desde lejos (cámara a la distancia máxima de zoom, con el pico fuera del rango vertical del `Build`) con captura antes y después. Si el pico se ve y no desaparece al mover la cámara, se anota «sin defecto» y se cambia la causa de la 019b-4 a «descartada». Si desaparece, se corrige en esta misma historia (la altura máxima del `cull_margin` o `update_maps` con el rango vertical) y se anota qué costó. `[PREGUNTA: aplicada la recomendada: si hay defecto se arregla aquí, dentro de los 4 archivos; si hiciera falta más, se para y se abre otra historia]` — **PENDIENTE**: no se hizo en r642-036 (el prompt pedía solo refactor, sin cambios funcionales, y la sesión no tiene ventana para la captura ni el usuario para revisarla). Queda para una sesión con ventana.
- [~] CA-H036-4: el historial de la rama separa los tres commits (refactor del bloque, `UploadLayout`, caso del pico), con los tests existentes en verde en cada uno; `tools/comprobar-premisas.ps1` sobre `src/Game` sin hallazgos. — Hechos los dos refactors en commits propios y premisas sin hallazgos; falta el commit del caso del pico (CA-H036-3).

## Notas de implementación
- Los refactors van en commits separados de los cambios funcionales (`CLAUDE.md`). Como no hay test automático del adaptador (Godot no carga en `Presentation.Tests`), la evidencia de los dos primeros es la compilación sin warnings, `Terrain3DIsolationTests`, y la medida de `UploadFrame` en el valle.
- Los tipos de mapa de las dos escrituras difieren en el formato (`Rf` y `Rgba8`), el tamaño de byte y el origen del bloque; el método común recibe `Image` destino, `Image` de trabajo y `Rect2I`, no ramas por tipo.

## Fuera de alcance
- `WriteWholeColours` frente a `TerrainUploadPump.UploadColoursOf` (cruza `Game` y `Presentation`, 2 archivos más: se deja como deuda anotada en la 023b si la cuarta función de escritura lo agrava); el recorte vertical de la cámara (019b-4); la 023b.

## Archivos
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/TerrainUploader.cs
- src/Game/Valley/ValleyView.cs (de 019a)
- src/Game/Terrain/TerrainBlockImages.cs (nuevo)
- tests/Presentation.Tests/View/TerrainRenderGridTests.cs, tests/Presentation.Tests/Terrain/TerrainRenderGridTests.cs (borrado) — de test

4 archivos de producción (3 cambiados y 1 nuevo). `ValleyFrameProbe.cs` no hizo falta: recibe el `UploadLayout` en `ValleyProbeSetup`.
**Hash**: `b8dd4e089ab7259d`, sin cambio (no toca la simulación; sin soak).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: tests existentes en verde en cada commit, medida de `UploadFrame` y captura de CA-H036-3 revisada por el usuario (presentación pura).
**Fallo inicial**: N/A, refactor sin cambio de comportamiento (CA-H036-1, 2 y R2) y arreglo de Godot sin test posible (R1). Línea base antes de tocar nada, en `245785ed`: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainRenderGrid|FullyQualifiedName~Terrain3DIsolation|FullyQualifiedName~TerrainUpload" -m:1` → `Superado: 62, Con error: 0`. CA-H036-3 (captura «antes» con el pico a +200 m) pendiente.
**Verde final**: el mismo filtro tras cada commit (`6870ff40`, `3503dd36`, `f55da2d1`) → `Superado: 62, Con error: 0`. `dotnet build src/Game/TheGrass.Game.csproj` → 0 advertencias, 0 errores tras cada commit; `dotnet format --verify-no-changes` (Game y Presentation.Tests) limpio. Batería rápida al final: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2248/2248, Simulation 9127/9128 (1 omitido), 0 fallos. Sin lentas: no se tocó ninguna carpeta con pruebas lentas ni `data/`. `tools/comprobar-premisas.ps1 -Ruta src/Game`: sin hallazgos. `tools/comprobar-deuda.ps1 -Rama sesion/r642-036`: sin deuda. Hash del día 1 12:00 no recalculado: la rama no toca `src/Simulation` ni `data/` (sigue `b8dd4e089ab7259d`).
**Pendiente**: medida de `UploadFrame` en el valle (CA-H036-1) y CA-H036-3 con captura revisada por el usuario.

## Dependencias
- Depende de: [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md) (mismo adaptador y `ValleyView.cs`), [030](historia-030-subida-sin-asignaciones.md) y [035](historia-035-sonda-sin-asignaciones-propias.md) (mismo `ValleyFrameProbe.cs`).
- Comparte `ValleyView.cs` con 019c, 020, 023b, 023c, 026, 032 y herramientas 017a: en serie.
- Desbloquea: [023b](historia-023b-sombreador-de-caminos.md) con una clase del adaptador sin duplicación.

## Criterios añadidos por la revisión r363 (2026-12-19, menores 6 y 10)
- [x] CA-H036-R1 (6): `Terrain3DView.CreateTerrain` libera el nodo anterior con `RemoveChild` + `QueueFree`, no con `Free()` inmediato en mitad de `_Process` (`Terrain3DView.cs:208`); latente (hoy un solo `Build` por partida). — `27560ef3` (`fix`, sin test: Godot no carga en `Presentation.Tests`): `ReleaseTerrain()`; `_terrain` pasa a `Node?`.
- [x] CA-H036-R2 (10): las dos clases `TerrainRenderGridTests` (`tests/Presentation.Tests/Terrain/` y `.../View/`) se unen en una, junto a la clase de producción. — `f55da2d1`: queda `tests/Presentation.Tests/View/TerrainRenderGridTests.cs` (espacio de nombres de `TerrainRenderGrid`); mismos casos, 62 tests del filtro antes y después.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor y presentación pura: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Autorrevisión de r642-036 (2026-12-22), tras el filtro sin modelo (premisas sin hallazgos, batería rápida en verde). La revisión independiente de la rama, con lo idiomático de Godot en `Terrain3DView`, la hace otra sesión antes de integrar.
- Sin defectos encontrados. `BlitBlock` sin ramas por tipo (recibe el mapa destino y la imagen del bloque, como pedían las notas); `TerrainBlockImages` sin `new` por bloque; `EnsureBuilt` con `[MemberNotNull]` sustituye las tres guardas repetidas.
- Sugerencia pendiente (decisión de la principal): `Terrain3DView.cs` sigue en 322 líneas; ver la `[PREGUNTA]` de CA-H036-1.
- `ValleyView.ProbeSetupOf` usa `_uploader!`: el asignador se crea justo antes en `Attach`, el `!` no oculta un nulo posible.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
