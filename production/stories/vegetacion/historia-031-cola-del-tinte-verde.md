# Historia 031: El verde llega al terreno por partes

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1006-veg031
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (parte)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado)
**Resumen del ADR**: 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21).
**Versión del ADR**: 0017 = 2026-12-07 (nota 2026-12-16)
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [x] La réplica de la vista (`ValleyTerrainFeed.NewMirror`) incluye las dos capas de la 030, verde y seca; un test comprueba que sus identificadores son los que publica la simulación. — `NewMirror_ReplicatesTheTwoLayersOfGrass…`
- [x] El verde y la hierba seca viajan juntos en cada trozo. — `UploadFrame_AChunkOfWhichOneLayerChanged_TakesBothLayersTogether`, `UploadFrame_BothLayersOfAChunk_GoUpOnce`
- [x] El verdor tiene su propia cuota y tope por fotograma, aparte de relieve y sustrato (R21): los de `TerrainView.Grass` (`grass_regions_per_frame_max` y `grass_uploads_per_frame_max`, 030b). Esta historia no cambia los valores: se miden en la 032b. — planificador propio en `GreeneryFeed`; la cuota de `data/` se lee en el test de vaciado y quien la pasa en el juego es la 032b
- [x] Con todos los trozos pendientes, cada fotograma sube primero lo cercano y nunca más que la cuota. Un trozo que vuelve a cambiar mientras espera sube una vez, con su dato nuevo. — `UploadFrame_EverythingPending_TakesTheNearestFirst…` (orden dentro de una región; entre regiones manda la del planificador), `UploadFrame_AChunkThatChangedAgainWhileWaiting…`
- [x] Vaciado, sin dejar trozos atrás al llegar el día siguiente: en un mapa de 4 km (125 × 125 trozos, regiones de 64 de lado) con todos los trozos pendientes y la cuota de `data/`, la cola queda vacía en como mucho `techo(trozos / cuota)` fotogramas más uno por región, y ese número es menor que los fotogramas de un día a 50x (`presentation.jsonc`, a 60 fps). Con 32 por fotograma: 489 + 4 = 493, frente a 720. El test lee la cuota de `data/`, no la repite, y anota los fotogramas que salen. — `UploadFrame_AWholeMapOfFourKilometres…`: **salen 489** (cota 493, día a 50x 720)
- [x] Nada de verdor sube antes de que el terreno esté construido (`ValleyTerrainFeed.Built`). — `Frame_BeforeTheTerrainIsBuilt_UploadsNoGreenery`
- [x] Excavar sigue llegando a pantalla igual de rápido mientras se sube verdor. — `Frame_AReliefChunkWithGreenStillPending_GoesUpInTheSameFrame`
- [x] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- La cuantización ya la fija la publicación (`HerbaceousPublisher`, 15 pasos). Cuenta previa del ADR: 15.625 trozos a 32 por fotograma son unos 8 s.
- A 8 km la cola no se vacía a 50x (62.500 trozos, unos 32 s; ADR-0017, nota del 2026-12-07, H2). El criterio de vaciado solo cubre 4 km; se reabre cuando el juego ofrezca mapas de 8 km.
- Las capas son `VegetationViewLayers.GrassGreen` (8) y `GrassDry` (9), de `byte`. La vista las repite como `LayerId`, igual que `ReliefLayer` (`ValleyTerrainFeed.cs:50-51`). `SkirtStaleness` ya las ignora.
- El reparto puede reutilizar `UploadScheduler` con los dos topes del verdor. `ValleyTerrainFeed` recibe la cola como parámetro opcional; quien la crea en el valle es la 032b.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Presentation/View/GreeneryFeed.cs (nuevo)
- src/Presentation/View/IGreeneryTarget.cs (nuevo)
- src/Presentation/View/ValleyTerrainFeed.cs
- src/Game/Valley/ValleyView.cs (solo la llamada al constructor, por `ValleyConsumers`)
- Test: tests/Presentation.Tests/View/GreeneryFeedTests.cs (nuevo)
- Test (refactor del constructor): tests/Presentation.Tests/View/ValleyTerrainFeedTests.cs, ValleyRoadFieldTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~GreeneryFeedTests" -m:1`, con firmas inertes (la cola no sube nada y `NewMirror` no replica la hierba): 13 de 13 fallan por aserción. Entre ellas:
- `NewMirror_ReplicatesTheTwoLayersOfGrass…`: `Expected: LayerId { Value = 8 }` / `Actual: LayerId { Value = 0 }`.
- `Frame_WithTheWholeSnapshot_PaintsTheGrass…`: `Expected: ["snapshot", "terrain 0", "greenery 4"]` / `Actual: ["snapshot", "terrain 0"]`.
- `UploadFrame_AWholeMapOfFourKilometres_DrainsWithinADay…`: `Expected: 15625` / `Actual: 0`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3188 pasan, Simulation 10908 pasan (1 omitido), 0 fallan. Lentas de `View` en Release: 1 pasa. Build sin warnings y `dotnet format --verify-no-changes` limpio. Sin soak: no cambia la simulación ni `data/`.

**Decisiones propias** (sin usuario delante):
- [PREGUNTA: aplicada la recomendada] Los consumidores opcionales de `ValleyTerrainFeed` (agua, caminos, muros, verdor) van en `ValleyConsumers` en lugar de un séptimo parámetro; commit `refactor` aparte y antes del test. Arrastra `ValleyView.cs`, reclamado para esto.
- `GreeneryFeed` recibe los topes como `UploadLimits`; los dos campos de mipmaps no se usan (quien la cree pone 0).
- Es `ValleyTerrainFeed` quien suscribe la cola a `ViewMirror.ChunkApplied`; la 032b solo la crea y la pasa.
- El verdor sube en el mismo fotograma que el lote de relieve y después de él, sin turnarse; `Frame` sigue devolviendo solo los trozos de terreno. Su coste en el motor se mide en la 032b.

**Para la 032b:** en `ValleyView.Start`, `NewMirror(layout, out relief, out substrate, out var greenery)`, crear `GreeneryFeed` con `TerrainView.Grass` y pasarla en `ValleyConsumers { Greenery = … }`; implementar `IGreeneryTarget`. La sonda (`ValleyFrameProbe`) no da el calentamiento por terminado hasta que `GreeneryFeed.HasPendingWork` sea falso: la cola inicial del verde dura unos 489 fotogramas. *(Ya no vale desde la [032c](historia-032c-la-cola-del-verde-no-repite.md): la construcción del terreno pinta el verde inicial y la cola se vacía.)*

## Revisión de código
Autorrevisión de la sesión r1006-veg031 sobre `13d3815f7..5a613a46e` (2026-12-27); **falta la revisión independiente** antes de integrar.
- Filtro sin modelo: `comprobar-antes-de-revisar.ps1` sin `using` sobrantes ni premisas; `comprobar-deuda.ps1` sin deuda en lo tocado.
- Arquitectura: la vista solo lee lo publicado; no nombra tipos de `Simulation.Vegetation` (ids repetidos y atados por test). Sin azar ni números de diseño.
- Sin reservas de memoria por fotograma: el lote es el búfer de `UploadScheduler` y los trozos se leen de la réplica.
- Veredicto: APROBADA, sin defectos ni sugerencias pendientes.
- Revisión previa (`production/informes/revisiones/previa-r1006-veg031.md`): 3 hallazgos arreglados. El test de vaciado anota los fotogramas sin exigirlos; `UploadFrame_MarkingAndUploadingOnceWarm_AllocatesNothing` vigila las reservas (pasa desde el principio: el código ya cumplía); `HasPendingWork` se añadió con su test antes (fallo inicial: `Expected: True` / `Actual: False`). Pendiente el repaso.

## Dependencias
- Depende de: 030, 030b (Hechas).
- Desbloquea: 032.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo; la hierba en grava se revisa aparte (032b queda abierta)
