# Triaje para cerrar las historias `Implementada` (2026-12-26)

Sesión `r854-triaje-cierre`, contra `main` en `3737bcc4`. Solo lectura: sin `dotnet` y sin partida. Lo que dice «vivo» o «cerrado» sale de leer el código, no de reproducirlo. Quedan fuera `r847-herr-114` (historia 114) y `r850-geo-031` (historias 031 y 027 de geometría), en curso. Continúa `plan-cierre-mvp-2026-12-25.md`.

## 1. Las 96 historias
`cerrar-lote.ps1` las da todas por NOT ASSESSED, solo por la batería. El script no mira criterios sin marcar, capturas ni hallazgos; esta tabla sí.

| Grupo | Nº | Historias |
|---|---|---|
| **A1. Cerrables con batería, soak y el sí del usuario** | 28 | caminos 033, 036 · hidrología 050, 052, 053, 054, 057 · montaje 041, 042 · publicación 019, 021, 022 · terraformación 047, 050, 050b, 050c, 050d · vegetación 007, 027, 028, 029, 030, 030b, 040 · herramientas 055b, 088b3, 104, 119 |
| **A2. Igual, pero con deuda pagable en sus archivos** | 5 | herramientas 038, 074 (TD-467, TD-497), 079b-3 (TD-242, TD-246), 093b (TD-205, 206, 229) · obras hidráulicas 002 (TD-346) |
| **B. Falta que el usuario mire o decida, o una medida** | 36 | herramientas 017b, 018a-1, 018a-2, 018b-1b, 018b-2b-3, 018b-2c, 040, 045, 055, 059, 062, 067, 069, 070, 079b-4, 079b-6, 081b, 082, 088c, 091, 094, 095, 098, 107, 108, 116 · render 023b-1, 023b-2, 023c, 028b-2, 031, 035, 036, 037-1, 040 · publicación 020 |
| **C. Necesitan arreglo antes** | 27 | caminos 031 · render 020a, 026, 037-2, 038b, 039 · terraformación 042, 045 · herramientas 017a, 027b, 018b-2a, 018b-2b-1, 018b-2b-2, 039, 046, 046b, 058, 063, 064, 066, 068, 077, 078, 079b, 081a, 088b, 105 |

- **La 028, la 029 y la 119 esperan al soak de 10 días.** No existe `baseline-s1-d10.json` (solo la de 30 días): crearla y renovarla pide el OK del usuario.
- **Orden importante:** el cierre exige que `src`, `tests` y `data` no cambien desde la batería. Hay que pasar batería y soak, y cerrar A1 **antes** de integrar la siguiente rama.
- **Criterios sin marcar aunque estén hechos:** 033, 036, 088b3 y 119, entre otras. Hay que revisarlos al cerrar.

## 2. Tandas de arreglo
Máximo dos compilando. Las dos tandas de una oleada no comparten archivos de producción. **[847]** y **[850]**: espera a que esa rama esté integrada. Rutas abreviadas: `S/` = `src/Simulation/`, `P/` = `src/Presentation/`, `G/` = `src/Game/`. Archivos sacados de las fichas: se recuentan al repartir.

### Desbloquean historias
| Oleada | Tanda | Historia o contenido | Archivos de producción | Modelo | Desbloquea |
|---|---|---|---|---|---|
| 1 | T1 | render 041 (faldón, TD-534) → 023c-2, y la cadencia real de los mips en la sonda | `P/View/SkirtStaleness.cs` (nuevo), `G/Valley/ValleyView.cs`, `G/Valley/ValleyFrameProbe.cs` | Sonnet | render 020a, 037-2 |
| 1 | T2 | herramientas 079b-5 → 079 (anillo con curvas, J3) | `S/Roads/RoadPlanTopology.cs`, `S/Roads/SectionEnds.cs`, `P/Tools/RoadPlanAssembler.cs`, `P/Tools/PlanGhost.cs`, `P/Tools/RoadPlanController.cs` | Opus | herramientas 066, 079b; en parte 077 |
| 2 | T3 | terraformación 045b → 049 (TD-457) | `S/World/Terraforming/`: `Stockpiles.cs`, `UnderwaterProcess.cs`, `CellExtractionQuery.cs`, `WorkOrders.Saving.cs`, `SegmentOrder.cs` | Opus | terraformación 045 |
| 2 | T4 | render 039b, y reloj y selector al cambiar de idioma (**sin ficha**) | `P/Camera/LineOfSight.cs`, `P/Camera/CameraConstraints.cs`, `P/View/TerrainHeightSampler.cs`, `G/Valley/ClockLabel.cs`, `G/Tools/ToolSelectorBar.cs` | Sonnet | render 039; herramientas 017a, 027b |
| 3 | T5 | terraformación 051 (piedra al acopio más cercano) | `S/World/Terraforming/`: `ApplySegmentHandler.cs`, `StockpileSurplus.cs`, `StockpileCommands.cs` | Opus | terraformación 042 |
| 3 | T6 | render 042 (el cursor coge la superficie del agua) | `S/Water/WaterSurfacePublisher.cs`, `S/Session/SessionWater.cs`, `S/Session/GameSession.cs`, `P/View/WaterCeilingMirror.cs`, `P/View/ValleyTerrainFeed.cs` | Opus | render 026, 038b |
| 4 | T7 **[847]** | caminos 032, y filas muertas de la red (TD-465, **sin ficha**; cambia el hash de partidas con caminos editados) | `S/Roads/RoadNetwork.cs`, `S/Roads/RoadNetwork.Saving.cs`, `S/Roads/EditRoadHandlers.cs` | Opus | caminos 031 |
| 4 | T8 | herramientas 106 (hilo con dueño), y test que prohíba `global using` en `Game` (TD-368); tras T2 | `P/Tools/`: `ThreadPreviewExecutor.cs`, `PlanMarkModel.cs`, `RoadPlanController.cs`, `TerrainPlanController.cs` | Sonnet | herramientas 063 |
| 5 | T9 **[847]** | herramientas 084 (TD-529) | `S/Roads/RoadPlanLimits.cs`, `S/Roads/RoadPlanEvaluator.cs`, `S/Geometry/StraightStroke.cs` | Opus | con T11 |
| 5 | T10 | herramientas 099; tras T8 | `S/World/Terraforming/TerraformingPlan.cs`, `S/World/Terraforming/TerraformingPlanEvaluator.cs`, `P/Tools/TerrainPlanController.cs`, `P/Tools/TrenchSight.cs`, `P/Tools/TrenchMarks.cs` | Opus | con T13 |
| 6 | T11 **[847]** | herramientas 068b, y una sola fórmula del alcance (TD-528) | `S/Geometry/StraightStroke.cs`, `S/Geometry/Biarc.cs`, `S/Roads/TightKinks.cs`, `S/Roads/RoadPlanLimits.cs`, `S/Roads/RoadPlan.cs` | Opus | herramientas 039, 058, 068, 077 |
| 6 | T12 | herramientas 100 (no se integra sin T13) | `P/Tools/`: `PlanStroke.cs`, `PlanHistory.cs`, `ToolPlan.cs`, `TrenchOptions.cs` | Sonnet | con T13 |
| 7 | T13 | herramientas 100b → 096 | `P/Tools/TerrainPlanController.cs`, `P/Tools/TrenchSight.cs`, `G/Tools/TerrainToolNode.cs` | Sonnet | herramientas 088b |
| 7 | T14 **[847]** | herramientas 115 (la vista previa cuenta la cola, J2) | `S/Preview/RoadsAfterOrders.cs` (nuevo), `S/Preview/CaptureReaders.cs`, `S/Preview/CaptureWorkOrderSites.cs`, `P/Tools/RoadPlanController.cs`, `P/Tools/PlanConfirmation.cs` | Opus | herramientas 018b-2a, 018b-2b-1, 018b-2b-2 |
| 8 | T15 **[850]** | herramientas 056 (piezas incrementales) | `S/Roads/`: `RoadPlanPiecesCache.cs`, `RoadPlanPieces.cs`, `RoadPlanJunctions.cs`, `RoadPlanTopology.cs`; `S/Geometry/CompoundJunction.cs` | Opus | con T17 |
| 8 | T16 **[847]** | herramientas 112 (horas de acopios en caminos), y huella del plano con versión y sin basura (TD-205, 206, 229, **sin ficha**) | `S/Preview/PlanEvaluation.cs`, `S/Preview/PlanFingerprint.cs`, `S/Roads/RoadPlanEvaluator.cs`, `S/Roads/RoadPlanSurface.cs`, `S/Roads/RoadTerraformingRequest.cs` | Opus | herramientas 093b (A2) |
| 9 | T17 | herramientas 076 (coste del fantasma y de la captura) | `P/Tools/`: `PlanGhost.cs`, `RoadPlanAssembler.cs`, `PlanMarkModel.cs`, `PlanPieceMesh.cs`; `S/Geometry/StraightStroke.cs` | Opus | herramientas 046, 046b, 105 |
| 9 | T18 **[850]** | herramientas 083 (**Borrador**: medir la causa; quizá la resolvió la 079b) | candidatos: `S/Geometry/JunctionBuilder.cs`, `S/Roads/RoadPlanJunctions.cs`, `S/Roads/RoadPlanPieces.cs` | Opus | herramientas 078 |
| 10 | T19 | herramientas 041 y 041c | `P/Tools/RoadPlanAssembler.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po` | Sonnet | con T21 |
| 10 | T20 | herramientas 117 (zanja en cola, J5) y 101 (solo si se ve el solape) | `G/Tools/`: `TerrainToolNode.cs`, `QueuedPlanMarks.cs`, `PlanMaterials.cs`, `PlanDrawing.cs` | Sonnet | cierra J5 |
| 11 | T21 | herramientas 109 (arnés visual) | `tools/captura-caminos.ps1` (la principal) y `tests/visual/` | Sonnet | herramientas 064 |
| 11 | T22 | herramientas 085 (**Borrador**: contar archivos) | por contar | Sonnet | herramientas 081a |

### Pagan deuda de los archivos tocados; no desbloquean ninguna de C
| Oleada | Tanda | Contenido | Archivos | Modelo |
|---|---|---|---|---|
| 12 | T23 **[850]** | geometría 028 (TD-213, 214), y quitar `CheckNodeSpacing`, sin llamadas en `src` (TD-427) | `S/Geometry/`: `BranchAxis.cs`, `JunctionLimits.cs`, `JunctionBuilder.cs`, `BranchHeading.cs`, `BranchBorders.cs` | Opus |
| 12 | T24 | herramientas 097 | `G/Valley/ValleyView.cs`, `G/Valley/ValleyTools.cs`, `G/Tools/TerrainToolNode.cs`, `G/Tools/TrenchOverlay.cs` | Sonnet |
| 13 | T25 | geometría 029 (TD-247) | `S/Geometry/`: `CompoundJunction.cs`, `JunctionElevation.cs`, `JunctionBuilder.cs`, `JunctionGroups.cs`, `SharedStretches.cs` | Opus |
| 13 | T26 | herramientas 075 (TD-467, **Borrador**) | `S/Roads/`: `ReuseBoundaries.cs`, `SectionResolver.cs`, `SectionEnds.cs`, `RoadPlanTopology.cs` | Opus |
| 14 | T27 | geometría 032 (TD-242), con TD-246 como criterio (comprobar antes si aún se da); 024 (TD-142); TD-152 | `S/Geometry/`: `CompoundJunction.cs`, `LooseEnds.cs`, `StepGeometry.cs`, `ArcSampling.cs` | Opus |
| 14 | T28 | subidas de cota por lotes (TD-346, **sin ficha**) | `S/World/Terrain/TerrainEditor.cs`, `S/World/Terrain/ObstacleRiseRow.cs` | Sonnet |
| 15 | T29 | herramientas 090 (TD-497) | `S/Roads/`: `RoadPlanEvaluator.cs`, `RoadPlanChecks.cs`, `RoadPlanJunctions.cs`, `PlanJunctionSet.cs`, `AxisWalk.cs` | Opus |
| 15 | T30 | una sola tangente de talud (TD-456, **sin ficha**) | `S/World/Terraforming/Batter.cs`; `S/MapGeneration/`: `WadiSection.cs`, `Outcrops.cs`, `ValleyProfile.cs`, `StartPond.cs` | Sonnet |
| 16 | T31 **[847]** | terraformación 046 (corte en roca, TD-461); cambia el hash si se corta roca | `WorkOrderValidation.cs`, `CaptureEarthworksReader.cs`, `CaptureReaders.cs`, `SessionRoads.cs`, `SessionTerraforming.cs` | Opus |
| 16 | T32 | montaje 037 (r396 m1 a m4) y `Publishers` con 6 parámetros: partir en dos | `WorldLoader.cs`, `CommandQueue.cs`, `GameSession.cs`, `SessionPorts.cs`, `SessionTerraformingPorts.cs`; el resto, en la segunda parte | Opus |
| 17-19 | T33 a T35 | herramientas 052a → 052b, luego render 023d: lo construido con el contorno real de sus uniones (r417 H2) | 4, 3 y 3, en serie | Opus |

**Fuera de las tandas, para la principal:** F-1 (`tools/comprobar-epicas.ps1:63-65` sigue comparando solo el número de ficha, sin su épica).

## 3. Clasificación
### ARREGLAR: 21 deudas y 17 hallazgos
| Qué | Prueba de que sigue | Tanda |
|---|---|---|
| TD-534 | `BuildSkirt` solo se llama al construir (`ValleyView.cs:106`) | T1 |
| Cadencia de mips en la sonda | La sonda refresca por su cuenta (`ValleyFrameProbe.cs:289-298`) | T1 |
| J3 (anillo) | `RoadPlanTopology.Ring` sigue contando nodos (`:235-245`); 4 tests en `Skip` esperan a la 079 | T2 |
| r353 M2 y M3; TD-457 | Umbral calculado en dos sitios (`Stockpiles.cs:61`, `CellExtractionQuery.cs:26`); todos los muros antes que los cortes (`SegmentOrder.cs:37-38`) | T3 |
| r363-4; r295-11; r322-15 | Paso fijo y sin borde (`LineOfSight.cs`, `ClearPitchDeg`); `ClockLabel` y `ToolSelectorBar` no escuchan `LanguageChanged` | T4 |
| r353 H1 | Decidido por el usuario; ficha 051 `Lista` | T5 |
| r357 m5, m6, m8; TD-465 | `CanCutAt` solo mira los dos extremos propios (`EditRoadHandlers.cs:297-306`) | T7 |
| P63-1; TD-368 | `PlanMarkModel.cs:63`, `ThreadPreviewExecutor.cs:279`. TD-368: hoy no hay ningún `global using`, basta un test | T8 |
| TD-529; TD-528 | `StraightStroke.cs:71` y `:129` | T9, T11 |
| J2 | Falta la 115, tras la 114 | T14 |
| r774-2; TD-205, 206, 229 | Ficha 112; `PlanEvaluation.Fingerprint` sin versión y con `Order` por parte | T16 |
| J5 | La marca en cola solo existe para caminos | T20 |
| TD-213, 214, 427 | `BranchAxis.cs`, 437 líneas; `JunctionLimits.cs:109` solo la llama un test | T23 |
| TD-247 | `CompoundJunction.cs`, 435 líneas; `JunctionBuilder.cs`, 496 | T25 |
| TD-467 | Ficha 075 | T26 |
| TD-242, 246, 152; r435 m1 | Fichas 032 y 024; `StepGeometry.cs:33` copia el lado de la celda | T27 |
| TD-346 | `ObstacleRiseRow.cs:46-47` inserta fila a fila | T28 |
| TD-497 | `RoadPlanEvaluator.cs`, 512 líneas; `RoadPlanJunctions.cs`, 660 | T29 |
| TD-456 | La misma división en cinco funciones (`Batter.cs:52`, `WadiSection.cs:69`, `Outcrops.cs:70`, `ValleyProfile.cs:175`, `StartPond.cs:91`) | T30 |
| TD-461 | Nadie asigna `SegmentWork.RockCut` | T31 |
| r396 m1 a m4; `Publishers` | Ficha 037; `SessionProcesses.cs:31` | T32 |
| r417 H2 | Fichas 052a, 052b y 023d | T33 a T35 |
| F-1 | `comprobar-epicas.ps1:63-65` | principal |

### CERRAR: 7 deudas y 36 hallazgos (los pasa la principal)
| Qué | Prueba |
|---|---|
| TD-459, 482, 505, 509, 510 | Ya pagadas u obsoletas, pero el commit `42ab3704` escribió «Cerrada» en la columna **Prioridad**: el Estado sigue «Abierta» o «Lista». Código: `WorkOrders.cs:244,259`; historias 050 y 050b; `ReleaseStalledEarth.cs` |
| TD-215 | La tira se corta en los dos extremos (`StripParts.cs:33`) |
| TD-354 | Sus tests lentos llevan `Slow` (`ValleyProfileTests.cs:43,138`) |
| r294 4-6 y 7-9; r295 6, 7, 8 y 10; r322-3; `TerraformingParameters` | Herramientas 032 a 035 y render 032 a 034, Hechas |
| r295 1, 2, 3-4 y 13; r363 6 y 10; r417 H3 | Render 028b-2, 023b-1, 023b-2 y 036 (CA-H036-1, 2, R1 y R2 marcados). Lo que falta es captura o medida |
| r322 2, 7, 14 y 16 | 018b-1; la red se republica solo si cambia su revisión (`RoadNetworkPublisher.cs:44`); `DialogInputGuard.cs`; la copia ya no repite la comprobación (`RegionMirror.cs:112-114`) |
| r357 m1; r363-7; P72-1 | TD-466, 477, 480, 496 y 519 cerradas y TD-465 reescrita; TD-530 cerrada |
| r417 H1, H5, H6, H7, H9 y H10 | Historias 038 a 046; las cuatro épicas existen; `INFORME.md:49`; índice de prototipos completo |
| Conversión a `PlanSummary`; subherramientas repetidas | `RoadToolFeed.cs:30`; historia 108 |
| r436 M1 y m1 | Historia 055; ADR-0027 D3 ya dice `[[clave]]` (`:128`) |
| D1; d2 de r478; m3 de r486 | Historias 069, 062 y 063 |
| r739-1; r740-2; región antes de confirmar (r730) | Historias 104; 094 y 095; 105 |

### DEPENDE: 17 deudas y 22 hallazgos
| Qué | De qué depende | Destino |
|---|---|---|
| TD-437 | Usuario: ids de texto de los motivos | montaje 043 |
| TD-445 | Usuario: cambia el guardado, el hash y la línea base | guardado 019 |
| TD-495 | Usuario: P5 y P8 no están en la especificación | herramientas 080 |
| r343-b; r353 M6 | Decisión del usuario | apartado 5 |
| D3 | Aplazado por el usuario (2026-12-21) hasta cerrar el diseño de las curvas | revisarlo tras T2 |
| J4 | No reproducido en tres intentos: faltan los pasos o la semilla del usuario | `hallazgos-abiertos.md` |
| TD-244, 418, 449, 463, 464, 469, 481; r353 H5 y H6; r357 m2 y m3; r363-5 | Máquina en reposo | geometría 030; herramientas 076 (TD-481); tanda C6 del triaje del 24 |
| r295-14; p99 de la 031 y de la 028b-2 | Máquina en reposo y mirar | render 036, 037-1 y 037-2 |
| TD-485, 490 | Sesión con ventana y medida de GPU | hidrología 046b, `Lista` |
| TD-406 | Sistema de suelo, o un mod con sustrato propio | su disparador |
| TD-434 | El molino | su disparador |
| TD-448 | Días del solver en el asentamiento | generación 021c, `Bloqueada` |
| TD-502; r357 m4, m7 y m9; r417 H8 | Pasarelas | caminos 010d-1 y 010d-2; épica `pasarelas` |
| TD-513; r396 M2 y m6 | Guardar y cargar desde el juego | guardado 015 |
| r343-a | Ningún evaluador da hoy aviso y ajuste en la misma parte | herramientas 037, con disparador |
| r353 H3 | Obras que gasten la reserva | primera historia de obras |
| r354 m3 a m5 | Agua del suelo | hidrología 032b y 036 |
| r357 m10; r417 H4 | Herramientas de editar, alzado y sendero | sin historia: **la principal debe darles fila en la épica** |
| r417 H11 | Contorno real de las piezas | render 023d (T35) |
| P50-1 | Modo curva | herramientas 051 |

**No revisado una a una:** las otras deudas de `comprobar-deuda.ps1 -Vencidas` (TD-159, 193, 195, 227, 279, 280, 297, 298, 300, 301, 341, 358, 366, 417, 422, 423, 428 y 474) y los hallazgos r358 y r397. No tocan los archivos de ninguna historia por cerrar; siguen en el triaje del 24. Los scripts las marcan sobre todo por carpeta.

## 4. Para el usuario: qué mirar
### Con las capturas ya hechas, sin abrir el juego
| Historia | Qué mirar |
|---|---|
| render 023b-2 | `capturas/023b2-r770/`: caminos marrones, borde irregular, cerca y lejos, sobre los cinco suelos |
| render 023c | `capturas/2026-12-25-023c-*`: caminos construidos y su cruce |
| herramientas 018b-2b-3 | `evidencias/herramientas-018b-2b-3/`: línea discontinua y «En cola»; al reanudar desaparece |
| herramientas 045, 081b, 082 y render 028b-2 | Ya dijo que están bien: falta un sí con la lista delante |

### Sentada 1: trazar caminos (se puede hoy)
| Historia | Qué hacer |
|---|---|
| 017b, 108 | Abrir Caminos y Terreno: botones en su orden; coste, problemas y avisos con un plano delante |
| 018a-1, 018a-2 | Tres clics en una ladera; luego uno cruzando el río: azul liso, rojo con aspas, cada uno con su texto |
| 018b-1b | Trazar un plano bueno y otro malo: clase y coste salen en el panel |
| 018b-2c | Pulsar Descartar: ni Espacio, ni 1-5, ni WASD, ni el borde de la pantalla hacen nada; Esc lo cierra |
| 055 | Pulsar Deshacer, dos clics e Intro: termina el trazo y no deshace otra vez |
| 040, 067 | Zigzag, ochos, lazos y rejilla: sin puntas, huecos ni trozos que falten |
| 069, 070 | Acabar un camino tocando otro, y una rama que salga en curva: se unen limpios, también construidos |
| 079b-4, 079b-6 | Dos caminos a 3 m sobre la misma calle: esquinas redondeadas. El cabo tras borrar un arco no se puede mirar hasta que el juego deje borrar |
| 059, 062 | Camino de más de 600 m con clics rápidos: sin tirones ni parpadeo |
| 094, 095, 107 | Con un plano a medias, Esc: desaparece. Abrir Terreno: se ve tenue y «pendiente». Colores como antes |
| 116 | En pausa, confirmar dos caminos que se cruzan y reanudar: el rechazo cabe en el panel. **Antes de T14**, que quita ese rechazo |

### Sentada 2: zanja y agua (se puede hoy)
| Historia | Qué hacer |
|---|---|
| 088c, 098 | Zanja recta, diagonal y con quiebro desde la orilla: bordes rectos antes de confirmar; después entra el agua |
| render 040 | Ir a la entrada y a la salida del río, de cerca, de lejos y a ras de suelo: el agua no sale del terreno |

### Después de su tanda (si se miran antes, habrá que repetir)
| Tras | Historia | Qué hacer |
|---|---|---|
| T1 | render 020a | Recorrer los cuatro bordes del mapa: ni línea oscura ni hueco |
| T4 | herramientas 017a, 027b | La barra no tapa nada; con el puntero sobre el reloj, la rueda hace zoom |
| T6 | render 026, 038b | Río de cerca y de lejos, en pausa y en marcha; agarrar y orbitar sobre la orilla |
| T14 | herramientas 018b-2a, 018b-2b-2 | En pausa, confirmar: «En cola (1)»; reanudar: se construye |
| T17 | herramientas 046b | Mover el cursor cruzando un camino construido: fantasma fluido y uniones en violeta |
| T21, T22 | herramientas 064, 081a | Aprobar las capturas de referencia. Intro con el plano en rojo: la vista va al problema |

**Medidas, sin nadie compilando (no son del usuario):** render 031, 035, 036, 037-1, 037-2 y 026 (GPU); publicación 020; herramientas 046b y 088c. La 036 pide además mirar un pico de +200 m, y la 037-2, el valle a 288×162 con zoom máximo.
**Idioma:** la 116 y la 018b-2b-2 piden verse en inglés y en español. No he encontrado en `src/Game` ningún menú que cambie el idioma: habrá que arrancar con cada uno o tomarlas con el MCP.

## 5. Para el usuario: decisiones que se notan
Todas llevan aplicada la recomendada, salvo la del verano, que está sin aplicar.

| Tema | Decisión | Recomendada |
|---|---|---|
| Hierba (épica, 17) | Sin evaporación, el verano casi no se nota | Aceptarlo en el MVP |
| Hierba (18) | Franja verde de unos 10 m junto al agua, no de 2 a 4 | Dejarla y juzgarla en pantalla |
| Hierba (13) | La hierba seca se queda pajiza hasta que vuelva el verde | Sí |
| Hierba (11) | Tras el primer verano queda un 6,5 % donde la había; la prueba pide 0 | Dejar los valores y aclarar la prueba |
| Hierba (030b) | Verde `#5f8a3a`, seca `#c2ad68`, color reforzado donde hay poca | Sí, a confirmar cuando se dibuje |
| Zanja (098) | El plano se dibuja recto, pero lo excavado en diagonal sale en escalera | Aceptarlo hasta el prototipo de suavizado |
| Zanja (088c) | Sin imán ni segundo clic para confirmar: Intro o botón | Sí por ahora |
| Zanja (088c) | No se puede cavar dentro del río | Sí por ahora (terraformación 018) |
| Zanja (088b) | AvPág sube el fondo (menos hondo) y RePág lo baja | Sí |
| Zanja (091) | Los puntos se separan al menos 2 m (ajustable de 0,1 a 10) | 2 m |
| Caminos (069) | Un extremo que toca otro camino se une a él, aunque el imán no lo marque | Sí; hay que cambiar el texto de la regla 11 |
| Caminos (079b) | Dos cruces cercanos no se funden si entre ellos hay una curva | Sí |
| Caminos (079b-3) | Una esquina sin curva a 2,8 m de una T se puede construir aunque se pisen | Dejarlo |
| Caminos (079b-4) | Borrar el arco junto a un cruce deja un cabo corto dibujado | Sí |
| Caminos (081a) | El segundo clic sobre el último punto confirma, también sin imán | Sí |
| Caminos (059) | Con la máquina cargada, el clic pasa de 2 ms; el cálculo ya va en otro hilo | Aceptarlo; 056 y 076 siguen bajando el coste |
| Avisos (r343-b) | «Intransitable ahora» no cuenta en «N avisos» | No contarlo |
| Plano pendiente (095) | Solo dice «pendiente», sin motivos | Sí |
| En cola (018b-2b-3) | Línea discontinua y texto, sin icono | Sí, hasta tener icono |
| Agua (026) | Sin olas ni reflejos, y sin agua dibujada si la gráfica no puede calcularla | Sí en el MVP |

**No se notan, pero frenan:** OK a la línea base del soak (vegetación 028 y 029); si la memoria derivada de la hierba cuenta contra el tope de 128 MB (ADR-0008, pregunta 11); TD-437, TD-445 y TD-495; las dos preguntas de r353 M6 (con qué se rellena en el modo de validación y en qué orden se usan los almacenes).

## 6. Para la principal
1. Con la máquina libre: batería, soak de 10 días y cierre de A1, antes de integrar nada más.
2. Corregir las cinco filas con «Cerrada» en la columna equivocada y pasar a cerrado lo del apartado 3.
3. Escribir las fichas que faltan: idioma (T4), TD-465 (T7), huella (T16), TD-346 (T28) y TD-456 (T30). Completar los Borradores 083, 085 y 075.
4. Pasar a `Lista` la 106 y la 117: lo que esperaban ya está en `main`. La 112 y la 115 esperan a la 114.
