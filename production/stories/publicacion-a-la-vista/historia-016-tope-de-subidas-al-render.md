# Historia 016: Tope de subidas de trozos al render por fotograma

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/publicacion-a-la-vista-016-tope-de-subidas-al-render
> **Versión del manifiesto**: 2026-12-07
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: criterios de validación 2 (la parte de la cola) y las «Pautas de implementación» de ADR-0017
**Requisitos**: TR-terra-001 (agrupar y topar las ediciones por fotograma)
**ADR**: ADR-0017 — Render del terreno (estado: aprobado), D3; ADR-0010 (estado: aprobado), D4
**Resumen del ADR**: cada fotograma se suben los trozos sucios de como mucho 2 regiones y 32 trozos (datos de presentación), primero lo visible y cercano al pivote; ningún trozo sucio se descarta.
**Versión del ADR**: ADR-0017 2026-12-07 · ADR-0010 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tope por fotograma (`terrain_upload_regions_per_frame_max` y `terrain_uploads_per_frame_max`) sin descartar trozos sucios; lo visible se construye solo desde `ViewMirror`.
- Prohibido: retener un span o una publicación tras `Release`.
- Límite: subidas ≤ 2 ms de CPU por fotograma (se mide con el adaptador del terreno).

## Criterios de aceptación
- [ ] CA-PUB016-1: GIVEN trozos sucios en 5 regiones y límites 2 y 32 WHEN se pide el lote del fotograma THEN salen trozos de 2 regiones como mucho y 32 como mucho.
- [ ] CA-PUB016-2: el orden es: regiones con trozos en el campo de visión, de más cerca a más lejos del pivote; dentro de cada región, sus trozos igual; después el resto; los empates, por índice de región y de trozo.
- [ ] CA-PUB016-3: GIVEN más sucios que el tope WHEN pasan fotogramas sin cambios nuevos THEN todos salen exactamente una vez; un trozo que se ensucia otra vez antes de salir sale una sola vez, con su versión más nueva.
- [ ] CA-PUB016-4: un límite ≤ 0 lanza `ArgumentOutOfRangeException`; sin sucios, el lote está vacío.
- [ ] Determinismo: mismas entradas, mismo lote.

## Notas de implementación
- Los dos límites llegan al construir; sus valores (2 y 32, provisionales) van en datos de presentación. `[PREGUNTA: aplicada la recomendada: el archivo de `data/` y su esquema los crea la primera historia de la épica de render del terreno, donde el usuario decide la carpeta]`
- El campo de visión y el pivote llegan como datos planos: sin cámara de Godot.
- El tope compartido de teselas de camino (ADR-0017 D7) y la subida real (`ITerrainView`) quedan fuera.

## Fuera de alcance
- Terrain3D, `ITerrainView`, caminos y la carga desde `FullSnapshot` (épica de render del terreno, sin crear).

## Archivos
- src/Presentation/View/UploadScheduler.cs
- src/Presentation/View/ViewMirror.cs
- tests/Presentation.Tests/View/UploadSchedulerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/View/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "UploadSchedulerTests|ViewMirrorChunkEventTests"` — fallan con `System.NotImplementedException` (`MarkDirty`, `NextBatch`), con «Assert.Throws() Failure: No exception was thrown» (límites ≤ 0) y el evento `ViewMirror.ChunkApplied` no se dispara.
**Lo que no cuadraba**: la historia figuraba `Bloqueada` por la 012 (réplica de la vista), que ya está en el código (`ViewMirror`, con sus tests en verde): cuenta como cumplida. `UploadScheduler` no puede saber qué trozos cambian sin un aviso de la réplica: se añade `ViewMirror.ChunkApplied` (el archivo ya figuraba en la historia).
**Verde final** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "UploadSchedulerTests|ViewMirror"` — 37 pasan, 0 fallan · build sin warnings · format OK. Batería completa al final de la sesión. Soak N/A (solo Presentation).
**Commits**: test `65e27a63` → feat `54542d1b`.
**Criterios**: [x] CA-PUB016-1 — `NextBatch_DirtyChunksInFiveRegions_TakesTwoRegionsAtMost`, `NextBatch_MoreDirtyChunksThanTheCap_TakesTheCap` · [x] CA-PUB016-2 — `NextBatch_RegionsInView_…` (dos), `NextBatch_WithinARegion_…`, `NextBatch_NothingInView_…` · [x] CA-PUB016-3 — `NextBatch_AcrossFramesWithNoNewChanges_…`, `…DirtiedTwiceBeforeItLeaves_LeavesOnce`, `…DirtiedAgainAfterItLeft_LeavesAgain` (la versión más nueva la lee quien sube, de `ViewMirror.ChunkVersion`) · [x] CA-PUB016-4 — `Constructor_ALimitOfZeroOrLess_Throws`, `NextBatch_WithNothingDirty_IsEmpty` · [x] Determinismo — `NextBatch_SameCallsOnTwoSchedulers_…` · además cero asignaciones y `ViewMirror.ChunkApplied`.
**Decisiones propias** `[PREGUNTA: aplicada la recomendada]`: (1) campo de visión = caja de suelo (`VisibleMin`/`VisibleMax`, metros) y un trozo está a la vista si su cuadrado la solapa; la distancia de una región es la de su centro al pivote y la de un trozo, la de su centro. (2) Los límites (2 y 32) llegan por constructor (`UploadLimits`); **no se creó el archivo de `data/`**: ni existe la carpeta de datos de presentación ni está reclamada. Hay que crearlo en la épica de render (donde el usuario decide la carpeta) y pasar sus valores al construir. (3) El planificador solo guarda qué trozos están sucios (por índice, sin capa); quien lo conecta suscribe `ViewMirror.ChunkApplied` y llama a `MarkDirty`. (4) Se añade el evento `ViewMirror.ChunkApplied` (el archivo ya figuraba en la historia).

## Revisión de código
Autorrevisión según `/revisar-codigo` (misma sesión): sin Godot, sin retener spans ni publicaciones, sin asignaciones por fotograma (test), determinista (desempates por índice), test antes que implementación. **Sin cambios obligatorios.**
Sugerencia: `TryRankOf` y `CollectDirtyChunks` recorren los trozos de la región dos veces por selección; sobra con 9 regiones, pero con el mapa real habría que medirlo. Disparador: adaptador del terreno (render 016) y su medida de ≤ 2 ms.

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-012-replica-de-la-vista.md
- Desbloquea: adaptador del terreno (épica de render del terreno, sin crear)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
