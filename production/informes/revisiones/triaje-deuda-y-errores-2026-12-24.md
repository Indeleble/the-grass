# Triaje de deuda y errores (2026-12-24)

Sesión `r749-triaje-deuda`. Solo lectura del código y de las fichas: no se ha ejecutado ningún test ni la partida.

## Resumen

- **Deuda abierta: 336.** PAGAR **250**, ESPERA SEGURA **43**, OBSOLETA **43**.
- **Errores sin historia: 36 filas** (algunas agrupan varias deudas). **Con historia: 26 filas.**
- **Tandas: 68.** 22 de errores (A), 39 de deuda con código (B), 6 de tests y medidas (C) y 1 de documentos para la principal (D).
- De las 250 por pagar, 44 no se arreglan hoy con código, casi siempre porque falta el sistema: se pagan dándoles un destino escrito (tanda D1).

**Qué cuenta como espera segura.** Una historia viva que la arregla, o un disparador sobre un archivo exacto que nadie ha tocado desde que se anotó: `integrar.ps1` pasa `comprobar-deuda.ps1` y la deuda sale. Los disparadores del tipo «la primera historia que use X» son PAGAR, porque esa historia toca otros archivos y el script no la relaciona.

**Fuera del recuento.** Nueve deudas vivas tienen el estado «Lista (…)» en vez de «Abierta»: TD-217, 218, 219, 331, 332, 372, 373, 403 y 531. Sus historias existen y las recogen (textos 026, bucle 029 y 030, guardado 018, herramientas 074). `comprobar-deuda.ps1` solo lee las «Abierta», así que no las vigila.

## Decisiones aplicadas

- `[PREGUNTA: aplicada la recomendada]` Una historia Bloqueada o en Borrador cuenta como viva si recoge la deuda.
- `[PREGUNTA: aplicada la recomendada]` La deuda sin sistema donde arreglarla se paga con un criterio o una fila de épica, no con código adelantado.
- `[PREGUNTA: aplicada la recomendada]` Lo que solo falta medir va a una única sesión con la máquina en reposo (C6).

## 1. Errores

### Sin historia

«Latente»: hoy no se puede dar en una partida normal, pero el código lo permite. Los S no están en el registro de deuda.

| Estado | Defecto | Tanda |
|---|---|---|
| Vivo | TD-319: el agua bebida no sale del valle ni vuelve: `WaterExtraction` no tiene llamadas para `Receive` ni `DepositDay` | A7 |
| Vivo | TD-325: los fundadores no se dan de alta en los niveles de necesidades (`CreateFounderHandler.cs:33`) | A7 |
| Vivo | TD-321: si la celda sirve 0 l, el colono tarda unos 6 pasos en elegir otra | A7 |
| Vivo | TD-457: todos los muros van antes que los cortes, contra D36 (`SegmentOrder.cs:36-39`) | A1 |
| Vivo | TD-461: cortar roca cuesta como cortar tierra: nadie asigna `SegmentWork.RockCut` | A1 |
| Vivo | TD-482: la cara de un muro oblicuo se mide por el lado de la celda (`Walls.cs:361`) | A1 |
| Vivo | TD-503: la previsión de acopios no cuenta el material de los muros demolidos | A1 |
| Vivo | TD-511: vaciar un acopio solo mueve lo libre (`StockpileCommands.cs:210,299`) | A2 |
| Vivo | TD-505, TD-509: piedra o tierra comprometida que no se suelta | A2 |
| Vivo | S1: al confirmar una zanja solo se compara `Fingerprint()` y se envía la huella recalculada, que el jugador no ha visto (`TerrainPlanController.cs:349-351`) | A3 |
| Vivo | S2: la herramienta de caminos calcula la región antes de recoger la confirmación, y no está comprobado que los taludes quepan en ella (r730) | A3 |
| Vivo | TD-283: `lethal: false` con horas letales mata igual (`NeedsRules.cs:54`) | A5 |
| Vivo (mods) | TD-284, TD-301: una necesidad letal nueva o la falta de sueño en los datos tumban la partida (`DeprivationDeath.cs:120-125`, `ExhaustedRest.cs:19`) | A5 |
| Vivo | TD-293, TD-407: un ID de recurso mal escrito en necesidades no se rechaza | A6 |
| Vivo | TD-379: cualquiera puede cancelar la reserva de otro | A8 |
| Vivo | TD-257: una orden cuyo manejador lanza no queda en el registro | A9 |
| Vivo | TD-444: `DueStep` se carga sin validar y ese cierre del día puede no salir | A9 |
| Vivo | TD-530, TD-532, TD-533: rampa demasiado empinada en curva cerrada; cota y contacto junto a un cruce | A10 |
| Vivo | TD-465: mover, partir o desmantelar deja filas muertas en el estado y en el hash | A11 |
| Vivo | TD-399, TD-420, TD-424: ramblas casi sin hondura, depresiones junto a ellas y celdas por encima de la altura máxima | A12 |
| Vivo (mods) | TD-393, TD-394, TD-395, TD-422: datos incoherentes que se aceptan | A13 |
| Vivo | TD-388, TD-411: los fallos de textos no llegan a ningún registro | A14 |
| Latente | TD-410: el primer texto base con género bloquea el arranque | A14 |
| Vivo | S5: el reloj y el selector no cambian sus textos al cambiar de idioma (r295-11, r322-15) | A15 |
| Latente | TD-268, TD-522: producto exacto de probabilidades que puede desbordarse | A16 |
| Latente | TD-160, TD-161, TD-164: arcos de kilómetros, ancla que se suelta, límites negativos sin error | A17 |
| Latente | TD-306, TD-441: cotas que no casan en un tramo corto entre dos uniones | A18 |
| Latente | TD-334, TD-335, TD-338, TD-363, TD-364: un publicador defectuoso no da error | A19 |
| Latente | TD-439, TD-486, TD-517: al cargar o crear se pierden subpasos, el solver de GPU y el mapa generado | A20 |
| Latente | TD-488, TD-489: un fallo a mitad de paso deja agua o lecho a medias | A21 |
| Por comprobar | TD-508: un tramo de camino nace Terminado antes de mover la tierra | A22 |
| Latente | TD-168: un arco que se sale del mapa lanza en vez de rechazarse | B28 |
| Latente | TD-297: si se corta el camino a un almacén, la reserva no se libera | D1 |
| Latente | S4: mover un nodo conserva la flecha de sus arcos; el usuario decidió que se reajuste (r357 m10). La herramienta de mover nodos aún no existe | D1 |
| Latente | S6: el relleno o muro terminado no consume su reserva (r353 H3); hoy nadie emite `reserve_earth` | D1 |
| Script | S10: `comprobar-epicas.ps1` da por aplazadas fichas que no lo están (F-1) | C1 |

### Con historia

| Defecto | Historia |
|---|---|
| El diálogo de descartar no bloquea el teclado (r322-14) | herramientas 018b-2c, hecha en la rama r747 |
| Plano de caminos visible sin herramienta y sin marca de «pendiente» (r740-2) | herramientas 094 (hecha en r747), 095 y 096 |
| Las horas de preparar acopios frenan la confirmación (r739-1) | herramientas 104 (en cola) |
| Enter no termina el trazo con un botón enfocado (r436 M1) | herramientas 055 |
| Una parte con aviso y ajuste no cuenta su aviso (r343-a) | herramientas 037 (Bloqueada: falta contar archivos) |
| Zanja en escalera; ancho por trazo; zanjas que se cruzan | herramientas 098; 099, 100 y 100b; 101 |
| Tira invertida con dos quiebros muy cerrados | herramientas 068 |
| TD-531: extremos que se unen entre sí | herramientas 074 |
| Reutilizar parte del trazo; coste del fantasma; curva de nodo único | herramientas 075, 076 (con 056) y 080 (Borrador) |
| Unir donde empieza una curva; llevar la vista al problema | herramientas 083 y 085 (Borrador) |
| Solape falso junto a un cruce | herramientas 079b (bloqueada en la rama r691) y 079 |
| Clic suave junto a un quiebro sin sitio (TD-529) | herramientas 084 |
| Tierra de cultivo en las capturas de caminos | herramientas 052a y 052b; render 023b-2, 023c y 023d |
| Cadencia sin conectar; especies del difunto; carga incoherente entre fichas | ciclo de vida 030, 031 y 032 (en marcha) |
| Rangos de atributos en `double` | recursos 019 |
| Carga de la red sin validar; separación al dividir (r357 m5, m6, m8) | caminos 032 |
| Umbral del agua y carga de muros (r353 M2, M3) | terraformación 045b |
| Base de afloramiento y taludes que no se sueltan | terraformación 039 |
| Garantías del valle con datos extremos; punto de inicio | generación 034 y 035 |
| Carga que lanza en vez de «dañado»; neutros sin declarar | montaje 037 |
| Cabecera y secciones sin validar enteras | guardado 018 |
| El río apagado no se guarda | guardado 015, CA-GUA015-R1 |
| Régimen del agua fuera del cauce | hidrología 051 |
| Contratos de lámina y carga; subpasos de GPU | hidrología 053 y 046b |
| Línea de visión en el borde del mapa | render 039b |
| El faldón no sigue al terreno (TD-534) | render 041 |

### Menores sin historia que no cambian el resultado

- S3 (P63-1): `PreviewWorker.Shared` sigue como valor por defecto (`PlanMarkModel.cs:86`, `ThreadPreviewExecutor.cs:279`): A4.
- S7 (r322-16): comprobar si una columna es demasiado profunda copia el trozo dos veces (`CaptureBuilder.cs:105,120`): B24.
- S8: `Publishers` recibe 6 parámetros: B34. S9: lista de subherramientas duplicada entre el panel y `ToolSelector`: B39.
- S11: procesos que recorren todos los tramos cada paso (r353 H5 y H6, r357 m2 y m3), alturas del sombreador (r363-5) y cadencia de los mips en la sonda: C6.
- S12: los documentos dicen `⟦clave⟧` y el código `[[clave]]` (`TextCatalogue.cs:227`): D1, con `/propagate-design-change`.

### Registro de hallazgos desfasado

En `hallazgos-abiertos.md` siguen «Abierto» hallazgos de las previas de herramientas 039, 040, 057 y 059. Las ramas están integradas y sus previas acaban en APROBADA con 0 abiertos. También está cumplido r322-2 (CA-H018b1-5). Los cierra la principal.

## 2. Plan por tandas

Máximo 5 archivos de producción por tanda; los tests no cuentan. «Nuevo» es un archivo por crear. Los archivos salen del registro y del código, y se recuentan al escribir cada ficha. Rutas de `src/Simulation/` abreviadas.

### A. Errores (van primero)

| Tanda | Módulo | Qué | Paga | Archivos de producción | Orden y avisos |
|---|---|---|---|---|---|
| **A1** | Terraformación | Orden de muros y cortes, roca y cara del muro | TD-457, TD-461, TD-482, TD-503 | `World/Terraforming/SegmentOrder.cs`<br>`World/Terraforming/SegmentWork.cs`<br>`World/Terraforming/SegmentVolumes.cs`<br>`World/Terraforming/Walls.cs`<br>`World/Terraforming/StockpileSurplus.cs` | Tras la 104. Cambia el hash si la partida base corta roca: soak corto |
| **A2** | Terraformación | Vaciar un acopio y soltar lo comprometido | TD-505, TD-509, TD-510, TD-511 | `World/Terraforming/StockpileCommands.cs`<br>`World/Terraforming/ClearingOfStores.cs`<br>`World/Terraforming/CommittedEarth.cs`<br>`World/Terraforming/ApplySegmentHandler.cs`<br>`World/Terraforming/ReleaseStalledEarth.cs` (nuevo) | Tras A1. Primero el refactor de la 510 |
| **A3** | Herramientas | Confirmar solo lo que se vio, y región de la herramienta | S1, S2 | `src/Presentation/Tools/TerrainPlanController.cs`<br>`src/Presentation/Tools/RoadPlanController.cs`<br>`src/Presentation/Tools/RoadToolFeed.cs`<br>`src/Presentation/Tools/TerrainToolFeed.cs` | Tras 094-096 |
| **A4** | Herramientas | Hilo de trabajo con dueño obligatorio | S3 | `src/Presentation/Tools/ThreadPreviewExecutor.cs`<br>`src/Presentation/Tools/PlanMarkModel.cs`<br>`src/Presentation/Tools/RoadPlanController.cs`<br>`src/Game/HostedGame.cs` | Tras A3 y 095 |
| **A5** | Necesidades | Necesidades de mods que matan mal o tumban la partida | TD-283, TD-284, TD-301 | `src/Content/NeedsRules.cs`<br>`src/Content/NeedsTyping.cs`<br>`Settlers/Needs/NeedsDefinition.cs`<br>`Settlers/Needs/DeprivationDeath.cs`<br>`Settlers/Needs/ExhaustedRest.cs` | Libre |
| **A6** | Necesidades | Recursos citados con `x-ref` | TD-279, TD-293, TD-407 | `data/settlers/needs/needs.schema.json`<br>`data/settlers/needs/needs.jsonc`<br>`src/Content/NeedsRules.cs` | Tras A5 |
| **A7** | Necesidades | El agua bebida sale del valle y vuelve; niveles de los fundadores | TD-319, TD-321, TD-325 | `Settlers/Needs/WaterExtraction.cs`<br>`Settlers/Needs/NeedsStepProcess.cs`<br>`Settlers/Needs/NeedLevels.cs`<br>`Settlers/Lifecycle/CreateFounderHandler.cs`<br>`Session/SessionProcesses.cs` | Tras A5 y ciclo de vida 030-032. Cambia el hash: OK del usuario y soak |
| **A8** | Recursos | Cancelar una reserva exige ser su dueño | TD-379 | `Resources/Reservations.cs`<br>`Resources/ReservationCommands.cs`<br>`Resources/ReservationCommandCodecs.cs` | Libre |
| **A9** | Bucle y comandos | Repetición del registro y cierre diferido al cargar | TD-257, TD-258, TD-259, TD-444 | `Commands/CommandQueue.cs`<br>`Commands/OrderLog.cs`<br>`Commands/OrderLogReplay.cs`<br>`Commands/PlayerCommandInbox.cs`<br>`Loop/DeferredDayState.cs` | Libre |
| **A10** | Caminos | Rampa en curva cerrada y contacto junto a un cruce | TD-530, TD-532, TD-533 | `Roads/RoadPlanRamps.cs`<br>`Roads/RoadPlanJunctions.cs`<br>`Roads/RoadPlanEvaluator.cs` | Tras 079b (bloqueada) y 090; `CurveNodeContact.cs` llega con la 079b |
| **A11** | Caminos | Filas muertas de la red | TD-465 | `Roads/RoadNetwork.cs`<br>`Roads/RoadNetwork.Saving.cs`<br>`Roads/EditRoadHandlers.cs` | Junto a caminos 032. Cambia el hash de partidas editadas |
| **A12** | Generación | Ramblas y remate: hondura, depresiones y altura máxima | TD-399, TD-420, TD-424 | `MapGeneration/NoiseMask.cs`<br>`MapGeneration/DryStreams.cs`<br>`MapGeneration/WadiSection.cs`<br>`MapGeneration/Drainage.cs` | Tras generación 035. Cambia el valle: OK del usuario |
| **A13** | Contenido | Datos incoherentes que se aceptan | TD-393, TD-394, TD-395, TD-422 | `src/Content/WaterCoreBinding.cs`<br>`src/Content/MapGenerationRules.cs`<br>`src/Content/SpeciesBinding.cs`<br>`src/Content/StarterPlantRules.cs` | Libre |
| **A14** | Textos (Game) | Fallos de textos que nadie ve y arranque con género | TD-387, TD-388, TD-410, TD-411, TD-412 | `src/Presentation/Text/TextCatalogue.cs`<br>`src/Presentation/Text/LanguageChooser.cs`<br>`src/Game/Text/GameTexts.cs`<br>`src/Game/Text/TextBootstrap.cs`<br>`src/Game/Text/LanguageSwitcher.cs` | Libre |
| **A15** | Textos (Game) | Reloj y selector al cambiar de idioma | S5 | `src/Game/Valley/ClockLabel.cs`<br>`src/Game/Tools/ToolSelectorBar.cs` | Tras A14 |
| **A16** | Ciclo de vida | Productos exactos que se desbordan | TD-132, TD-267, TD-268, TD-271, TD-522 | `Settlers/Lifecycle/RatioMath.cs`<br>`Settlers/Lifecycle/DeathRisk.cs`<br>`Settlers/Lifecycle/ConceptionChance.cs`<br>`Settlers/Lifecycle/PartnerFormation.cs`<br>`Settlers/Lifecycle/ConceptionRoll.cs` | Tras 030-032 |
| **A17** | Geometría | Curvas imposibles y límites sin validar | TD-160, TD-161, TD-164 | `Geometry/CurveModes.cs`<br>`Geometry/ArcFromTangent.cs`<br>`Geometry/FittedPart.cs` | Toca `ArcFromTangent.cs`: hace saltar TD-162 y TD-163 |
| **A18** | Geometría | Cotas de unión en tramos cortos | TD-304, TD-306, TD-441 | `Geometry/JunctionElevation.cs`<br>`Roads/RoadPlanRamps.cs` | Tras A10 |
| **A19** | Publicación | Publicadores defectuosos que hoy pasan sin error | TD-334, TD-335, TD-338, TD-363, TD-364 | `Publication/PublicationWriter.cs`<br>`Publication/StepPublication.cs`<br>`Publication/FullSnapshot.cs`<br>`Publication/PublisherRegistry.cs`<br>`Publication/IStatePublisher.cs` | Libre |
| **A20** | Raíz y sesión | Lo que la carga y la creación pierden | TD-439, TD-486, TD-492, TD-517 | `Session/SessionLoad.cs`<br>`Session/SessionCreation.cs`<br>`Session/SessionCreationSteps.cs`<br>`Session/SessionWater.cs`<br>`World/Terrain/InitialTerrain.cs` | Tras montaje 037 |
| **A21** | Hidrología | Fallo a mitad de paso en los dos solvers | TD-488, TD-489 | `src/WaterGpu/GpuWaterSolver.cs`<br>`Water/CpuWaterSolver.cs` | Tras hidrología 046b, 052 y 053 |
| **A22** | Terraformación | Tramo que nace Terminado | TD-508 | `World/Terraforming/WorkOrders.Roads.cs`<br>`World/Terraforming/WorkOrders.cs` | Tras A2 y terraformación 025. Comprobar el escenario primero |

### B. Deuda con código

| Tanda | Módulo | Qué | Paga | Archivos de producción | Orden y avisos |
|---|---|---|---|---|---|
| **B1** | Comandos | Cola: acceso, errores y tamaño | TD-173, TD-175, TD-227, TD-315 | `Commands/CommandQueue.cs`<br>`Commands/CommandQueueSaving.cs`<br>`Commands/CommandSink.cs`<br>`Commands/PendingCommandApplier.cs` | Tras A9 |
| **B2** | Comandos | Identificadores de traspaso y de emisor | TD-178, TD-179, TD-180, TD-184 | `Commands/StockFlowOwners.cs`<br>`Commands/StockFlowId.cs`<br>`Commands/CommandTypeRegistry.cs`<br>`Commands/RejectionCounters.cs`<br>`Commands/EmitterTable.cs` | Tras B1 |
| **B3** | Comandos | Retirar un lote entero y órdenes tras cargar | TD-226, TD-316, TD-513 | `Commands/PlayerCommandInbox.cs`<br>`Commands/PlayerCommandBatch.cs`<br>`Commands/CommandQueueSaving.cs`<br>`src/Presentation/Tools/OrderTracker.cs` | Tras B1 |
| **B4** | Comandos | Arrays anidados y basura por comando | TD-187, TD-253, TD-254 | `Commands/CommandTypeRegistry.cs`<br>`Commands/ModCommandScope.cs` | Tras B2. Hace saltar TD-185 y TD-228 |
| **B5** | Mods | Puente de mods: motivos, hilo y azar | TD-114, TD-261, TD-262, TD-263, TD-357 | `Mods/ModCommandBridge.cs`<br>`Mods/ModContext.cs`<br>`Mods/ModRandom.cs`<br>`src/ModApi/IModRandom.cs` | Tras B4. Cambia la API pública de mods |
| **B6** | Mods | Motivos de rechazo por sistema en la raíz | TD-437 | `Session/GameSession.cs`<br>`Mods/ModHost.cs` | Tras B5 y A20 |
| **B7** | Publicación | Búferes retrasados y dato diario | TD-336, TD-337, TD-367 | `Publication/PublicationPool.cs`<br>`Publication/StepPublication.cs`<br>`Publication/PublicationWriter.cs` | Tras A19 |
| **B8** | Comandos | Huella del plano: versión, memoria y coste | TD-205, TD-206, TD-229 | `Preview/PlanEvaluation.cs`<br>`Preview/PlanFingerprint.cs` | Tras A3 y herramientas 076 |
| **B9** | Contenido | Capas de mods y marcas del esquema | TD-120, TD-123, TD-238 | `src/Content/LayerValidator.cs`<br>`src/Content/SchemaConventions.cs`<br>`src/Content/QuantityConverter.cs`<br>`src/Content/LayerComposer.cs`<br>`src/Content/ErrorMessages.cs` | Hace saltar TD-239 y TD-240 |
| **B10** | Contenido | Presentación, claves ausentes y objetos cerrados | TD-028, TD-386, TD-524 | `src/Content/ContentLoader.cs`<br>`src/Content/PresentationData.cs`<br>`src/Content/SchemaValidator.cs`<br>`src/Content/SchemaLinker.cs`<br>`Resources/ResourceSites.cs` | Tras B9 y B15 |
| **B11** | Contenido | Un solo lector de cantidades y reales | TD-455 | `src/Content/ValueReading.cs`<br>`src/Content/SubstrateBinding.cs`<br>`src/Content/RoadTypeBinding.cs`<br>`src/Content/RoadMovementBinding.cs`<br>`src/Content/HydrologyBinding.cs` | Tras A13 |
| **B12** | Contenido | Datos de caminos que faltan | TD-112, TD-428 | `data/logistics/roads/junctions.jsonc`<br>`data/logistics/roads/junctions.schema.json`<br>`data/logistics/roads/limits.jsonc`<br>`data/logistics/roads/limits.schema.json`<br>`src/Content/RoadJunctionBinding.cs` | Tras B11 |
| **B13** | Entidades | Columnas solo con valores | TD-079, TD-080, TD-102, TD-371 | `Entities/EntityTable.cs`<br>`Entities/Column.cs`<br>`Entities/WideColumn.cs`<br>`Entities/ChildTable.cs`<br>`Entities/ContentRefColumn.cs` | Libre |
| **B14** | Recursos | Códecs con la lista de IDs delante | TD-430 | `Resources/LotVariantCodec.cs`<br>`Resources/StockFlowCodec.cs`<br>`Resources/ResourceCommandCodecs.cs`<br>`Saving/ContentIdList.cs` | Tras A8. Cambia el formato de guardado |
| **B15** | Recursos | Copias en cada hash y atributos por texto | TD-375, TD-376 | `Resources/ResourceState.cs`<br>`Resources/ResourceSites.cs`<br>`Resources/Lot.cs` | Tras B14 |
| **B16** | Recursos | Consultas y auditoría de existencias | TD-377, TD-432, TD-523 | `Resources/StockQueries.cs`<br>`Resources/Stock.cs`<br>`Resources/ConservationAudit.cs` | Tras B15 |
| **B17** | Ciclo de vida | Una sola lectura de `Ratio` | TD-433 | `Settlers/Lifecycle/LifecycleCommandCodecs.cs`<br>`Settlers/Lifecycle/LifecycleStateCodec.cs`<br>`Settlers/Needs/NeedsCommandCodecs.cs` | Tras A16 |
| **B18** | Ciclo de vida | Fundadores, muertes y gestaciones | TD-190, TD-193, TD-194, TD-274 | `Settlers/Lifecycle/CreateFounderHandler.cs`<br>`Settlers/Lifecycle/SettlerTable.cs`<br>`Settlers/Lifecycle/DieHandler.cs`<br>`Settlers/Lifecycle/PregnancyTable.cs` | Tras A7 |
| **B19** | Ciclo de vida | Coste con muchos fallecidos y nombres en NFC | TD-127, TD-381, TD-382, TD-383 | `Settlers/Lifecycle/SettlerPublication.cs`<br>`Settlers/Lifecycle/LifecycleSummary.cs`<br>`Settlers/Lifecycle/LifecycleSavableState.cs`<br>`src/Content/LifecycleBinding.cs`<br>`data/settlers/lifecycle/names.schema.json` | Tras 030-032. En TD-127, la parte (b) la cierra la 031 |
| **B20** | Necesidades | Tope de la escala y calor de noche pendiente | TD-295, TD-296 | `Settlers/Needs/NeedService.cs`<br>`Settlers/Needs/FuelBurning.cs`<br>`Settlers/Needs/NightFire.cs`<br>`Settlers/Needs/NeedsWear.cs`<br>`Settlers/Needs/WarmthWear.cs` | Tras A7 |
| **B21** | Necesidades | Familias juntas al asignar plaza | TD-300 | `Settlers/Needs/ShelterAssignment.cs`<br>`Settlers/Needs/ShelterProcess.cs` | Tras B20. Comprobar qué publica ciclo de vida |
| **B22** | Rejilla | Edición cerrada, cargas y partir `TerrainGrid` | TD-342, TD-344, TD-346, TD-348 | `World/Terrain/TerrainGrid.cs`<br>`World/Terrain/TerrainEditor.cs`<br>`World/Terrain/FillStrata.cs`<br>`World/Terrain/ObstacleRiseRow.cs` | Libre |
| **B23** | Rejilla | Tipos de dueño de huella registrados | TD-389 | `World/Terrain/GridFootprint.cs`<br>`World/Terrain/FootprintIndex.cs` | Tras B22 |
| **B24** | Herramientas | La profundidad de columna no copia el trozo dos veces | S7 | `src/Presentation/Tools/RegionMirror.cs`<br>`src/Presentation/Tools/CaptureBuilder.cs` | Tras A4 |
| **B25** | Generación | Constantes de los afloramientos a datos | TD-425 | `MapGeneration/Outcrops.cs`<br>`MapGeneration/MapGenerationData.cs`<br>`src/Content/MapGenerationBinding.cs`<br>`data/world/map_generation/map_generation.jsonc`<br>`data/world/map_generation/map_generation.schema.json` | Tras A12. El valle no debe cambiar |
| **B26** | Generación | Una sola tangente de talud | TD-456 | `World/Terraforming/Batter.cs`<br>`MapGeneration/WadiSection.cs`<br>`MapGeneration/Outcrops.cs`<br>`MapGeneration/ValleyProfile.cs` | Tras B25 y A2 |
| **B27** | Generación | Sustrato, estratos, progreso y trozo rehecho | TD-340, TD-350, TD-419, TD-518 | `MapGeneration/Substrate.cs`<br>`MapGeneration/StrataAssignment.cs`<br>`MapGeneration/ColumnBase.cs`<br>`MapGeneration/ValleyGeneration.cs`<br>`MapGeneration/ChunkRegeneration.cs` | Tras B26. Mover `Substrate` toca sus usos: partir si pasa de 5 |
| **B28** | Geometría | Índice de la red | TD-165, TD-166, TD-167, TD-168 | `Geometry/NetworkChunkIndex.cs`<br>`Roads/RoadNetwork.cs` | Tras A11 y herramientas 052a |
| **B29** | Geometría | Partir uniones y no muestrear arcos | TD-213, TD-214, TD-247 | `Geometry/JunctionBuilder.cs`<br>`Geometry/CompoundJunction.cs`<br>`Geometry/JunctionLimits.cs`<br>`Geometry/BranchAxis.cs` (nuevo)<br>`Geometry/SideBySideRoads.cs` (nuevo) | Tras A18. Solo refactor |
| **B30** | Geometría | Uniones compuestas: tramo interior, absorción y solape | TD-215, TD-242, TD-244, TD-246, TD-427 | `Geometry/CompoundJunction.cs`<br>`Geometry/JunctionLimits.cs`<br>`Geometry/JunctionBuilder.cs`<br>`Roads/RoadPlanJunctions.cs` | Tras B29 y A10 |
| **B31** | Geometría | Perfil del camino sin doble recorrido | TD-152 | `Geometry/ArcSampling.cs` | Puede unirse a B28 |
| **B32** | Caminos | Consultas repetidas y calzada que cruza una unión | TD-442, TD-469 | `Roads/RoadPlanLimits.cs`<br>`Roads/RoadPlanTopology.cs`<br>`Roads/RoadPlanEvaluator.cs` | Tras B30 y herramientas 090 |
| **B33** | Bucle | Qué puede hacer cada fase | TD-308, TD-309 | `Loop/SimulationStep.cs`<br>`Loop/ProcessDescriptor.cs`<br>`Loop/ProcessSchedule.cs` | Tras A9 |
| **B34** | Raíz y sesión | Neutros que se declaran solos y una sola petición de partida | TD-471, TD-475, S8 | `Session/SessionPorts.cs`<br>`Session/AbsentCreationSteps.cs`<br>`Session/SessionProcesses.cs`<br>`tools/SimCli/Program.cs`<br>`src/Content/BaseGameContent.cs` | Tras A20 y B6 |
| **B35** | Guardado | Versiones antiguas y fallos de mods al cargar | TD-443, TD-445, TD-447 | `Saving/FormatVersionCheck.cs`<br>`Saving/ModSetCheck.cs`<br>`Session/SessionLoad.cs`<br>`Session/GameSession.cs`<br>`Mods/ModHost.cs` | Tras guardado 018 y B34 |
| **B36** | Textos (Presentation) | Validador de patrones y pseudoidioma | TD-129, TD-145, TD-146, TD-147 | `src/Presentation/Text/PatternValidator.cs`<br>`src/Presentation/Text/PatternIssue.cs`<br>`src/Presentation/Text/PseudoLanguage.cs`<br>`src/Presentation/Text/QuantityFormatter.cs` | Libre |
| **B37** | Textos (Presentation) | Catálogo partido y diagnósticos juntos | TD-133, TD-134, TD-144 | `src/Presentation/Text/TextCatalogue.cs`<br>`src/Presentation/Text/MessageComposer.cs`<br>`src/Presentation/Text/WorldDateFormatter.cs`<br>`src/Presentation/Text/EntryValidator.cs` | Tras A14, B36 y textos 026 |
| **B38** | Textos (Game) | Pseudoidioma, solapes y glifos sin ojo humano | TD-413, TD-414, TD-415, TD-416, TD-417 | `src/Game/Text/FontGlyphProbe.cs`<br>`src/Game/Text/ControlTreeLayout.cs`<br>`src/Game/Text/PseudoLanguageSwitch.cs`<br>`src/Game/Text/GameTexts.cs`<br>`src/Game/Text/TextBootstrap.cs` | Tras A14 |
| **B39** | Herramientas | Marcas de diseño a datos y subherramientas sin duplicar | TD-519, S9 | `src/Game/Valley/PivotMarker.cs`<br>`src/Game/Tools/PlanDrawing.cs`<br>`src/Content/DrawingToolBinding.cs`<br>`data/game/tools/drawing.jsonc`<br>`data/game/tools/drawing.schema.json` | Tras 094-097. La lista duplicada, en commit aparte si cabe |

### C. Tests y medidas

| Tanda | Módulo | Qué | Paga | Archivos de producción | Orden y avisos |
|---|---|---|---|---|---|
| **C1** | Tests: arquitectura | Comprobadores que dejan pasar casos | TD-116, TD-148, TD-197, TD-198, TD-199, TD-368, TD-470, TD-479, S10 | `tools/comprobar-epicas.ps1` | El script, por la principal |
| **C2** | Tests: comandos y tiempo | Huecos de comandos | TD-159, TD-177, TD-181, TD-189, TD-230, TD-231, TD-520 | Ninguno | Tras B1-B4 |
| **C3** | Tests: colonos | Huecos y dobles repetidos | TD-192, TD-237, TD-275, TD-326 | Ninguno | Tras A16 y B18 |
| **C4** | Tests: textos | Huecos de textos y semilla | TD-153, TD-154, TD-222, TD-333 | Ninguno | Libre |
| **C5** | Tests: bucle, azar y mapa | Órdenes doradas, solapes y tests lentos | TD-143, TD-313, TD-317, TD-354, TD-396, TD-423, TD-472 | Ninguno | Libre |
| **C6** | Medidas | Una sesión de medida con la máquina en reposo | TD-117, TD-176, TD-183, TD-223, TD-339, TD-362, TD-418, TD-449, TD-464, TD-490, TD-500, TD-506, S11 | Ninguno | Sin ninguna otra sesión compilando. Lo que se note pasa a historia; lo que no, se cierra con la cifra |

### D. Documentos

| Tanda | Módulo | Qué | Paga | Archivos de producción | Orden y avisos |
|---|---|---|---|---|---|
| **D1** | Documentos (principal) | Criterio o fila en una historia o épica viva | 44 deudas (lista en el apartado 4); S4, S6, S12 | Ninguno | Solo la principal; sin código |

### Qué puede ir a la vez

Dentro de una oleada, las tandas no comparten archivos ni módulo. De cada oleada se lanzan solo las que quepan: una sola sesión compilando a la vez salvo medida, como hasta ahora. Una tanda que espera a una historia externa (columna «Orden y avisos») se queda atrás sin frenar a las que no dependen de ella.

| Oleada | Tandas |
|---|---|
| 1 | A1, A3, A5, A8, A9, A10, A12, A13, A14, A16, A17, A19, A20, A21, B13, B22, B36 |
| 2 | A2, A4, A6, A11, A15, A18, B1, B7, B9, B14, B17, B23, B25, B33, B37 |
| 3 | A7, A22, B2, B11, B15, B19, B24, B26, B28, B38 |
| 4 | B3, B10, B16, B18, B20, B27, B29, B39 |
| 5 | B4, B12, B21, B30 |
| 6 | B5, B8, B31, B32 |
| 7 | B6 |
| 8 | B34 |
| 9 | B35 |

- **Se puede empezar ya**, sin esperar a ninguna historia: A5, A8, A9, A13, A14, A17, A19.
- **C1 a C5** llenan huecos cuando no hay otra sesión en su módulo. **C6** va sola. **D1** la hace la principal cuando quiera; conviene pronto, porque es la que evita que esa deuda se vuelva a perder.
- Las tandas que cambian el hash (A1, A7, A11, A12 y las que lo digan al hacerlas) comparten un solo soak por oleada.

## 3. Para la principal

1. Cerrar en el registro las OBSOLETAS del apartado 6.
2. Pasar a «Lista (historia X)» lo PAGAR según se escriban las fichas de cada tanda.
3. Hacer que `comprobar-deuda.ps1` lea también las deudas en estado «Lista (…)».
4. Corregir la cabecera del registro: dice 353 abiertas y hay 336.
5. Poner al día `hallazgos-abiertos.md`.

## 4. PAGAR (250)

| Deuda | Qué es | Por qué hay que pagarla | Tanda |
|---|---|---|---|
| TD-028 | `MissingNames` saca las claves ausentes del mensaje de JsonSchema.Net: los tests lo cubren, pero hay que revisarlo si cambia la… | Nada garantiza que se note: «cambio de versión de JsonSchema.Net» | B10 |
| TD-079 | «Columnas de plantas y montones, solo `unmanaged`» no se comprueba | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B13 |
| TD-080 | La vista de lectura no protege lo referenciado | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B13 |
| TD-102 | `where TRow : struct` admite structs con referencias dentro (mismo caso que TD-079 y TD-080) | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B13 |
| TD-112 | La regla de «sin `double` público» solo mira `Simulation.Geometry`, y `GeoRound` es `internal` | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B12 |
| TD-114 | Los mods no pueden reutilizar la base de azar (`IModRandom` no la ofrece) | Nada garantiza que se note: «primer mod que tire azar en masa» | B5 |
| TD-116 | El comprobador de hashes no sigue iteradores o `async` genéricos, el texto que llega a un campo `object` por parámetro,… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C1 |
| TD-117 | Medido el 2026-12-06 (entidades 016, equipo libre, Release) | Nada garantiza que se note: «si se pide bajar del orden de 1 ms por compactación» | C6 |
| TD-120 | Medido el 2026-12-06 (registro-de-contenido 031, equipo libre, primera carga, 1.000 cambios por mod): un mod cumple los 500 ms de… | Nada garantiza que se note: «decisión del usuario sobre varios mods; antes de abrir la carga de mods al público» | B9 |
| TD-129 | Validador de patrones de `Presentation` | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B36 |
| TD-132 | `Ratio` (ModApi) no tiene aritmética | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A16 |
| TD-133 | Textos: las categorías de plural obligatorias de `en` y `es` (`one`) y la lista de tablas que no son contenido (`ui`, `alerts`,… | Nada garantiza que se note: «un tercer idioma del juego base o una tabla de texto nueva» | B37 |
| TD-134 | `TextCatalogue` (~190 líneas) mezcla resolución, composición y diagnósticos | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B37 |
| TD-123 | Marca `x-flujo` (tasa o duración) | Nada garantiza que se note: «el cargador de mods admite esquemas propios (junto con TD-105)» | B9 |
| TD-124 | Durabilidad del renombrado de `AtomicFileWrite` ante un corte de luz sin verificar (ADR-0025 D3) | Nada garantiza que se note: «medición de la historia guardado-y-carga 015» | D1: criterio en guardado 015 |
| TD-127 | Validación débil de ciclo de vida | Nada garantiza que se note: «(a) un mod que traiga listas de nombres; (b) historia de ciclo-de-vida 018 con el catálogo de vegetación» | B19 |
| TD-136 | `NearestSearch` sin ningún candidato elegible recorre todo el mapa (1,4-2,2 ms con 100.000 entidades). Un consumidor que la… | Nada garantiza que se note: «primer consumidor de `NearestSearch`» | D1: fila en la épica `rutas-y-transporte-de-colonos` |
| TD-138 | `StepCost.Milliseconds` divide en `Int128` en cada paso | Nada garantiza que se note: «historia de la rejilla de rutas» | D1: fila en la épica `rutas-y-transporte-de-colonos` |
| TD-141 | `IWallFaces` solo habla de muros y ADR-0014 D2 corta también con pared de roca | Nada garantiza que se note: «historia que implemente `IWallFaces`» | D1: fila en la épica `rutas-y-transporte-de-colonos` |
| TD-143 | El diagrama de ADR-0015 pone `storage.indexes` y `resources.indexes` antes de `zones.allocation`, pero ni la tabla D2 ni la nota… | Nada garantiza que se note: «registrar `zones.allocation` o los procesos reales de índices» | C5 |
| TD-144 | `WorldDateFormatter` repite la marca `⟦clave⟧` de `TextCatalogue` y lleva su propia lista de diagnósticos | Nada garantiza que se note: «enlace en `Game` del catálogo y los formateadores, integración de textos 010, o cambio de `TextCatalogue`» | B37 |
| TD-145 | En `FormatCounted` las cifras visibles las pone `{count, number}` del patrón, no `decimals`, que solo redondea | Nada garantiza que se note: «primera unidad contada con decimales» | B36 |
| TD-146 | Las reglas ICU del apóstrofo están dos veces (`PseudoLanguage.Writer.WriteApostrophe` y `PatternValidator.StepApostrophe`): un… | Nada garantiza que se note: «la próxima historia que toque `PatternValidator`» | B36 |
| TD-147 | `PseudoLanguage.Translate` solo admite patrones (las entradas `*.gender` y `language.*` no son textos), y… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B36 |
| TD-148 | La guarda del literal 40 solo salta las líneas que empiezan por `//` | Nada garantiza que se note: «primer fallo falso» | C1 |
| TD-152 | `WritePointsAtSpacing` recorre la polilínea dos veces (contar y escribir) | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B31 |
| TD-153 | El tipo de `{x_gender}`/`{x_sex}` se deduce del texto inglés | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C4 |
| TD-154 | La forma solo se comprueba en `ui.*.label` y `ui.*.button`: una etiqueta sin ese sufijo, un título o una descripción emergente no… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C4 |
| TD-159 | CA-15e está cubierto solo en parte | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C2 |
| TD-160 | Una curva tangente casi recta hacia atrás da un arco de cientos de kilómetros en vez de «sin solución» | Nada garantiza que se note: «historia del fantasma o del evaluador, que conoce los límites del mapa» | A17 |
| TD-161 | Al abrir un arco, el final deja de estar en el punto pedido aunque estuviera anclado a un nodo o tramo, y `FittedPart` no dice… | Nada garantiza que se note: «historia geometria-compartida 013» | A17 |
| TD-164 | `CurveLimits` no valida: con radio o tolerancia negativos, la conversión a `UInt128` da la vuelta y salen curvas erróneas sin… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A17 |
| TD-165 | `CandidatesNear` reserva memoria en cada consulta (conjunto, iterador y arreglo) | Nada garantiza que se note: «primera historia de la herramienta de caminos, que mide imán y pilares» | B28 |
| TD-166 | Una recta diagonal muy larga comprueba todos los trozos de su rectángulo envolvente (hasta el mapa entero), con coste sin medir | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B28 |
| TD-167 | El índice copia cada eje, que el dueño de la red probablemente también guarde | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B28 |
| TD-168 | Un arco junto al borde que se salga del mapa hace que `Add` lance una excepción | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B28 |
| TD-169 | Un trazo cerrado (inicio = fin) no es tangente en el cierre | Nada garantiza que se note: «uniones y herramienta de caminos» | D1: fila en la épica `herramientas-de-trazado` (trazo libre) |
| TD-170 | Con ruido de ±0,3 m salen «ajustadas» cerca del 40 % de las partes (157 de 394) | Nada garantiza que se note: «primera prueba jugable del trazo libre» | D1: fila en la épica `herramientas-de-trazado` (trazo libre) |
| TD-171 | El ajuste rehace el trazo entero en cada llamada | Nada garantiza que se note: «primera llamada a `StrokeFitting` desde la herramienta (modo libre, ADR-0016 D3); hoy no tiene ninguna en `src» | D1: fila en la épica `herramientas-de-trazado` (trazo libre) |
| TD-173 | `CommandQueue` es pública | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B1 |
| TD-175 | Si un manejador lanza, la llamada siguiente a `ApplyPending` dice que se aplica un comando desde otro | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B1 |
| TD-176 | Coste por comando poco medido (599 ns y 0 B en régimen estable, una sola pasada corta) | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C6 |
| TD-177 | El test del desbordamiento usa reflexión sobre `_lastSequence` | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C2 |
| TD-178 | `Check` acepta un recurso que no existe si el tipo está declarado «para todos» | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B2 |
| TD-179 | `Check` busca el tipo por texto en cada cambio, con coste sin medir | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B2 |
| TD-180 | La forma `<system>.<name>` repite la expresión de `CommandTypeRegistry` | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B2 |
| TD-181 | CA-23h no se cubre en comandos 010 porque necesita la cola y su aplicación | Nada garantiza que se note: «(c2) épica de avisos; (d) bucle-y-hash 022» | C2 |
| TD-183 | Tiempo de `ShapeCells` sin medir | Nada garantiza que se note: «la herramienta de caminos o el primer /perf-profile» | C6 |
| TD-184 | `RejectionCount` identifica al emisor por su índice y no por su ID de texto, y `EmitterTable` no permite volver del índice al ID | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B2 |
| TD-187 | Cada comando retenido crea un objeto y cada llamada su lista | Nada garantiza que se note: «anfitrión de mods o historia bucle-y-hash 025, midiendo» | B4 |
| TD-189 | `StepScratchTests.ResetRentSearchAndRefresh_OnceSized_DoNotAllocate` falló en la suite completa dentro del worktree de comandos… | Nada garantiza que se note: «si vuelve a fallar en `main` o en una pasada de integración; entonces ejecutar esos tests en una colección de » | C2 |
| TD-190 | `CreateFounderHandler.Apply` calcula el id del fundador como `Count + 1` para sortear los rasgos antes de abrir la ficha | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B18 |
| TD-192 | `CreateFounderTests` repite la `LifecycleDefinition` y las listas de nombres de prueba de `SettlerTraitsRollerTests` | Nada garantiza que se note: «el próximo test de ciclo de vida que necesite esos datos» | C3 |
| TD-193 | `IDeathEvents` se llama dentro de `Apply` y nada dice que quien escuche solo debe escribir su propio estado o emitir comandos… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B18 |
| TD-194 | `DieRejections` numera sus motivos 1 y 2 sin espacio propio | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B18 |
| TD-197 | El análisis textual no ve un `new("…")` cuando el tipo no es evidente (colecciones de `TextKey`, ternarios, `return`) | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C1 |
| TD-198 | No se revisan los textos pasados por método (`AddItem`, `SetItemText`, `SetText`) | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C1 |
| TD-199 | Las excepciones de depuración solo se ven con salida detallada (`--logger "console;verbosity=detailed"`) | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C1 |
| TD-202 | `ModTextIssue.Kind` es texto libre y no un enumerado | Nada garantiza que se note: «historia textos-traducibles 022» | D1: criterio en textos 022 |
| TD-203 | `FailureCount` cuenta dos fallos del mismo tipo y clave con distinto detalle | Nada garantiza que se note: «historia textos-traducibles 022» | D1: criterio en textos 022 |
| TD-205 | `AddCost` busca por texto en cada llamada y el coste en planos grandes está sin medir | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B8 |
| TD-206 | La forma canónica de la huella no tiene versión | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B8 |
| TD-213 | `BranchAxis` merece su propio archivo (ahora lo usan también `JunctionLimits` y `CompoundJunction`) y `Between` pasa de 30 líneas | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B29 |
| TD-214 | El límite de ángulo muestrea los arcos sin necesitarlo | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B29 |
| TD-215 | La tira llega hasta el otro extremo de la rama | Nada garantiza que se note: «la red de caminos como estado» | B30 |
| TD-220 | Un hueco perdido se notifica como `UnknownParameter` | Nada garantiza que se note: «historia textos-traducibles 022» | D1: criterio en textos 022 |
| TD-222 | `ModTextEndToEndTests.cs` pasa de 500 líneas y parte de sus casos irían en `LanguageMetadataValidatorTests.cs`: los tests de… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C4 |
| TD-223 | El presupuesto de carga de 500 ms por mod (ADR-0007) no se midió con la validación de metadatos de un mod | Nada garantiza que se note: «la historia de carga de mods» | C6 |
| TD-226 | No se puede retirar un lote entero de una vez | Nada garantiza que se note: «la historia de presentación de la herramienta que retire un plano en cola» | B3 |
| TD-227 | `ApplyPending` vacía el buzón también en las rondas de creación de la partida (ADR-0024) | Nada garantiza que se note: «historia estado-de-la-partida 004» | B1 |
| TD-229 | `PlanEvaluation.Fingerprint()` asigna memoria en cada cálculo (Release | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B8 |
| TD-230 | El manejador falso de `PlanEvaluationTests` declara su propio «el resultado ha cambiado» como `ReasonCode(1)` en vez de… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C2 |
| TD-231 | Nada obliga a un dueño a usar `RejectionReasons.ResultChanged`, a comparar con `Matches` ni a declarar motivos positivos | Nada garantiza que se note: «el primer manejador real con vista previa» | C2 |
| TD-237 | CA-86 solo comprueba que la lista sale vacía y la ficha no cambia | Nada garantiza que se note: «historia ciclo-de-vida 013» | C3 |
| TD-238 | El mensaje `NotAListOfScalars` vive en `LayerComposer.cs` y no en `ErrorMessages.cs`: quien revise o cambie los textos para… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B9 |
| TD-241 | Sin decidir cómo declara el archivo de un mod la operación de capa (`add_to`, `remove_from`) y la tabla | Nada garantiza que se note: «la historia que escriba el lector de archivos de mod» | D1: fila en la épica de mods, que no existe: crearla aplazada |
| TD-242 | En una unión compuesta se comprueba que la plataforma cubre los nodos, pero no todo el tramo interior | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B30 |
| TD-244 | El coste de la comprobación de solape (`JunctionOverlap`, todas las aristas entre sí en cada unión) en el fantasma está sin medir | Nada garantiza que se note: «la herramienta de caminos o el primer /perf-profile» | B30 |
| TD-246 | La absorción no tiene límite de longitud y puede chocar con la regla «Junto a un camino» | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B30 |
| TD-247 | `SideBySideRoads` merece archivo propio, y `CompoundJunction.cs` (460 líneas) y `JunctionBuilder.cs` (610) pasan de 300: cuesta… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B29 |
| TD-248 | Falta la revisión del systems-designer de la curva `min_junction_distance_by_width` (1,5 m → 8 m, 4 m → 10 m, lineal entre… | Nada garantiza que se note: «antes de aprobar el balance de caminos» | D1: revisión de `systems-designer` |
| TD-249 | Las horas letales de privación son «seguidas» y vuelven a 0 al salir de Agotada, y desde el 2026-12-08 son la única muerte… | Nada garantiza que se note: «la épica de necesidades» | D1: decisión del usuario sobre necesidades |
| TD-250 | `riesgo_extra_anual` debe desaparecer | Nada garantiza que se note: «la especificación de `colonos/salud`» | D1: fila en la épica de salud, que no existe: crearla aplazada |
| TD-253 | Un `ImmutableArray` anidado dentro de un elemento, o un `ImmutableArray<T>?`, no se comprueba al emitir | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B4 |
| TD-254 | Ningún test mide que emitir un comando con array no asigne memoria (el comentario lo afirma sin medición) | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B4 |
| TD-255 | Con el mismo instante y el mismo emisor manda el orden de emisión, y todos los colonos comparten emisor | Nada garantiza que se note: «la primera historia de transporte que emita traspasos» | D1: fila en la épica `rutas-y-transporte-de-colonos` |
| TD-256 | La cola no comprueba que `TripId` sea único entre los colonos de un emisor | Nada garantiza que se note: «la primera historia de transporte que emita traspasos» | D1: fila en la épica `rutas-y-transporte-de-colonos` |
| TD-257 | Una orden cuyo manejador lanza una excepción no llega al registro, porque se anota después de aplicar | Nada garantiza que se note: «la repetición en SimCli o el primer informe de bug que la use» | A9 |
| TD-258 | La repetición no comprueba que el resultado y la secuencia obtenidos sean los registrados | Nada garantiza que se note: «bucle-y-hash 022, que compara el hash» | A9 |
| TD-259 | Nada impide que la presentación dé órdenes durante una repetición | Nada garantiza que se note: «la historia que conecte la repetición al bucle» | A9 |
| TD-261 | La tabla de motivos del puente de mods se indexa por el entero de `ReasonCode`, propio de cada dueño | Nada garantiza que se note: «la primera fachada de comandos de mod (edificios u obras)» | B5 |
| TD-262 | Un motivo sin ID de texto lanza dentro de la llamada del mod y parecería un fallo del mod (`mod_failure`) cuando es un fallo de… | Nada garantiza que se note: «la primera fachada de comandos de mod» | B5 |
| TD-263 | No se detecta que un mod emita desde otro hilo mientras su llamada está abierta (ADR-0021 D7) | Nada garantiza que se note: «bucle-y-hash 023» | B5 |
| TD-267 | `YearlyRate` (la usan muerte, pareja y concepción) vive en `DeathRisk.cs`: quien la busque por el nombre del archivo no la… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A16 |
| TD-268 | Si las dos edades de una pareja tienen 6 o más decimales, la probabilidad exacta (`Ratio` × `Ratio` de dos fertilidades… | Nada garantiza que se note: «la historia que sortee la edad de los fundadores» | A16 |
| TD-271 | La comparación de la tirada (`PartnerRoll.IsBelow`) la usan ya pareja y concepción | Nada garantiza que se note: «un tercer uso de la comparación» | A16 |
| TD-274 | La gestación de una madre fallecida sigue en `PregnancyTable` hasta el cierre del día (la borra el paso diario, no `DieHandler`) | Nada garantiza que se note: «historia ciclo-de-vida 023» | B18 |
| TD-275 | `PregnancyTests` repite dobles y preparación de `ConceptionRollTests` | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C3 |
| TD-279 | Faltan por verificar las partes de CA-01 (`lena` con 6.000 puntos/m³, `comida` con etiqueta `alimento`), CA-26 (`combustible` sin… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A6 |
| TD-280 | El manifiesto pide repartir `k` con `RationalAccumulator` | Nada garantiza que se note: «la historia de comandos de recursos que escriba los adaptadores de `IServiceSupply` e `IFuelBurnSupply` (no ex» | D1: criterio en montaje 012 |
| TD-282 | Si el adaptador entrega menos de lo pedido por redondeo (5.707 g de 5.707,03), el nivel queda en 99,99… y no en 100 | Nada garantiza que se note: «la historia de comandos de recursos que escriba el adaptador de `IServiceSupply` (no existe; ahí va el reparto» | D1: criterio en montaje 012 |
| TD-283 | El validador admite `lethal | Nada garantiza que se note: «el próximo cambio de `NeedsRules.cs`» | A5 |
| TD-284 | Las causas de muerte son un conjunto cerrado y `DeprivationDeath` las asigna por el ID de la necesidad | Nada garantiza que se note: «historia ciclo-de-vida 011» | A5 |
| TD-288 | `IEffectiveHealthSource` no tiene implementación | Nada garantiza que se note: «la historia que escriba el proceso de necesidades de la fase 2 (cablear los niveles) y épica de atributos (sal» | D1: fila en la épica de salud, que no existe: crearla aplazada |
| TD-293 | Ni `fuels[].resource` ni `ash_resource` de `needs.jsonc` se comprueban contra ningún catálogo | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A6 |
| TD-295 | El tope de la escala (100) se repite en `NeedService`, `FuelBurning`, `NightFire` y otras clases de necesidades | Nada garantiza que se note: «el próximo cambio que toque el tope» | B20 |
| TD-296 | `FuelBurning` y `NightFire` no guardan estado | Nada garantiza que se note: «historias necesidades 015 y 016» | B20 |
| TD-297 | Si se corta el camino a un almacenamiento ya reservado, nadie libera la reserva | Nada garantiza que se note: «la historia que integre transporte y rutas» | D1: fila en la épica `rutas-y-transporte-de-colonos` |
| TD-298 | Faltan las rondas de coste con cota inferior y el estado «eligiendo fuente» de ADR-0028 D5 | Nada garantiza que se note: «la épica de rutas o la integración con hidrología» | D1: fila en la épica `rutas-y-transporte-de-colonos` |
| TD-300 | La asignación de plazas no junta a las familias (regla 16 de necesidades, «si ciclo-de-vida lo publica») | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B21 |
| TD-301 | `ExhaustedRest` exige una necesidad de fuente `activity` | Nada garantiza que se note: «historia necesidades 015, mods» | A5 |
| TD-304 | Las tiras de las uniones no tienen vértices donde acaba la rampa | Nada garantiza que se note: «la historia de la malla de caminos» | A18 |
| TD-306 | Cada unión hace su rampa sin mirar la del otro extremo del tramo | Nada garantiza que se note: «el evaluador de caminos» | A18 |
| TD-308 | Un proceso declarado en la fase `Commands` corre tras aplicar la cola, y ni ADR-0002 D2 lo prevé ni hay test | Nada garantiza que se note: «el primer proceso que se declare en `Commands`» | B33 |
| TD-309 | Un proceso declarado en la fase `ClockAndClimate` puede escribir estado, y el manifiesto dice que clima es lo único que cambia en… | Nada garantiza que se note: «el primer proceso que se declare en la fase 5, o la historia de clima» | B33 |
| TD-313 | La lista dorada de `ProcessScheduleTests` declara `alerts.floods` como `DayClose` y ADR-0002 la hace diferida | Nada garantiza que se note: «la primera historia de hidrología o de avisos que escriba su proceso diario» | C5 |
| TD-315 | `CommandQueue` suma unas 520 líneas en dos archivos (umbral 300) | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B1 |
| TD-316 | Tras cargar nadie puede saber los tiques de las órdenes en cola | Nada garantiza que se note: «la primera historia de presentación de la cola o de CA-43c» | B3 |
| TD-317 | Hay dos `CanonicalReaderTests` (`Hashing/` y `Guardado/`) que se solapan en la ida y vuelta y en el final prematuro | Nada garantiza que se note: «la próxima historia que toque el lector» | C5 |
| TD-319 | Nada llama a `WaterExtraction.SendWithdrawals`, `Receive` ni `DepositDay` | Nada garantiza que se note: «la historia que escriba el proceso de necesidades» | A7 |
| TD-320 | `IWaterSource` es un puerto propio en lugar de los comandos de hidrología que pide ADR-0003 | Nada garantiza que se note: «la épica de hidrología, que debe declarar `Withdraw` y `Deposit` como comandos suyos» | D1: cambio o excepción en ADR-0003 |
| TD-321 | CA-30 parcial: si la celda sirve 0 l, el colono vuelve a elegir al acabar el servicio en curso (unos 6 pasos), no en el paso… | Nada garantiza que se note: «la historia que conecte la extracción con hidrología (épica de hidrología)» | A7 |
| TD-322 | Cada paso, cada colono Urgente o peor pregunta por una fuente y, sin camino, se prueba cada candidata | Nada garantiza que se note: «la historia que implemente `INeedSources` con transporte de colonos» | D1: fila en la épica `rutas-y-transporte-de-colonos` |
| TD-324 | Desviación de ADR-0022: los tipos de aviso y su gravedad están en `needs.jsonc` y no en `data/ui/alerts/`, se publican por… | Nada garantiza que se note: «la épica de avisos: mover los tipos a su catálogo y adaptar el puerto» | D1: fila en la épica de avisos, que no existe: crearla aplazada |
| TD-325 | Los fundadores no publican nacimiento y se quedan sin niveles si no se llama a `NeedLevels.Add`: la decisión de servicio fallaría… | Nada garantiza que se note: «la historia que cablee la creación de los fundadores» | A7 |
| TD-326 | El test monta tres de los seis oyentes de muerte de `NeedsLifecycleEvents` | Nada garantiza que se note: «la historia que cablee necesidades en el bucle» | C3 |
| TD-329 | `StepContext` no expone `IPartitionRunner` aunque ADR-0002 lo incluye | Nada garantiza que se note: «el primer proceso que quiera paralelizar, épica de entidades» | D1: decisión sobre ADR-0002 (quién paraleliza) |
| TD-330 | El ejecutor no se detiene tras un paso con aviso crítico nuevo (ADR-0002 D8) | Nada garantiza que se note: «la historia de `alerts.resolve`» | D1: fila en la épica de avisos, que no existe: crearla aplazada |
| TD-333 | Si SimCli o `Game` activan `InvariantGlobalization`, .NET deja de normalizar sin avisar (`string.Normalize` devuelve el texto… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | C4 |
| TD-334 | `Rows<T>()` junta en una sección todo lo escrito con el mismo tipo de fila | Nada garantiza que se note: «publicadores de mods, ADR-0021» | A19 |
| TD-335 | `PublisherId` no se valida (vacío o nulo) | Nada garantiza que se note: «publicadores de mods, ADR-0021» | A19 |
| TD-336 | Lo fusionado solo llega a la vista con el paso siguiente que encuentra un búfer libre | Su historia, montaje 013, ya está Hecha y no la cerró | B7 |
| TD-337 | Una referencia guardada tras `Release` deja de detectarse cuando la vista vuelve a tomar ese búfer | Nada garantiza que se note: «primer consumidor de `ISimulationView` en `Presentation`» | B7 |
| TD-338 | `Share` y `Shared<T>()` usan el tipo declarado | Su historia, publicacion-a-la-vista 012, ya está Hecha y no la cerró | A19 |
| TD-339 | Vaciar los trozos cuesta según el máximo de trozos que ha tenido ese búfer, no los del paso (`Dictionary.Clear`): tras una… | Su historia, publicacion-a-la-vista 010 (Lista), no la recoge en sus criterios | C6 |
| TD-340 | `Substrate` está en `Simulation.MapGeneration` (la ruta que daba la historia), pero lo leerán suelo y agua | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B27 |
| TD-341 | Faltan en el glosario de identificadores los nombres en inglés de los parámetros de generación y de las propiedades de sustrato,… | Nada garantiza que se note: «la próxima pasada de documentos» | D1: completar el glosario |
| TD-342 | `FillStrata.Push` inserta cada fila inicial en su sitio | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B22 |
| TD-344 | `TerrainGrid.Lay` y `Dig` son `internal` | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B22 |
| TD-346 | La tabla de subidas de cota inserta y borra fila a fila (n·m en una edición larga) | Nada garantiza que se note: «la primera orden que suba cientos de celdas a la vez» | B22 |
| TD-348 | `TerrainGrid` ronda las 270 líneas, cerca del umbral de 300 | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B22 |
| TD-350 | El progreso de la generación no incluye la fracción dentro de un paso ni los pesos por fase de ADR-0009 D12 | Nada garantiza que se note: «historia de interfaz de «partida nueva»» | B27 |
| TD-354 | `ValleyProfileTests` tarda unos 40 s, casi todo en dos tests | Su historia, generacion-del-mapa 019, ya está Hecha y no la cerró | C5 |
| TD-357 | Los servicios de `ModContext` no comprueban el hilo | Nada garantiza que se note: «historia del cargador de mods» | B5 |
| TD-362 | La publicación completa mete cada trozo por un diccionario (62.500 por capa a 4 km) sin medir | Su historia, publicacion-a-la-vista 010 (Lista), no la recoge en sus criterios | C6 |
| TD-363 | Un publicador que ignore `WholeLayers` deja su capa fuera de la publicación completa sin error | Nada garantiza que se note: «primera historia que publique una capa real, con su test» | A19 |
| TD-364 | Dos marcos con el mismo `SettlerId` no se rechazan | Nada garantiza que se note: «historia que publique los colonos reales» | A19 |
| TD-365 | `ColonistFrame` no lleva la velocidad real que pide el panel | Nada garantiza que se note: «historia que añada necesidades, puesto y actividad al marco» | D1: fila en la épica `publicacion-a-la-vista` (panel del colono) |
| TD-366 | Los textos de cadencia `daily` y `per_step` no están en el glosario de identificadores | Nada garantiza que se note: «la próxima pasada de documentos» | D1: completar el glosario |
| TD-367 | Un dato diario publicado con `PublicationWriter.Publish` no pasa por `LayerSnapshots` | Nada garantiza que se note: «primera capa diaria real; las capas usan `IDailyLayerSource`» | B7 |
| TD-368 | `Game` se vigila leyendo sus fuentes | Nada garantiza que se note: «reescrito (previa r640): un `global using` en `src/Game` o un falso fallo de la prueba; el anterior se cumplió» | C1 |
| TD-371 | `ContentRefColumn.Write` escribe la lista de IDs por su cuenta en lugar de usar `ContentIdList.Write`: si cambia un formato y no… | Nada garantiza que se note: «próximo cambio en `ContentRefColumn`» | B13 |
| TD-375 | `ResourceState.WriteState` y `ResourceSites.Copy` copian todos los sitios, lotes y `Hold` en cada hash | Nada garantiza que se note: «primera medida del hash con SimCli» | B15 |
| TD-376 | `Lot.ValueOf`, `SumOf` y `Carries` buscan el atributo por texto | Nada garantiza que se note: «primer consumidor que lea atributos cada paso» | B15 |
| TD-377 | `StockQueries` recorre las variantes de todos los recursos y `StockFilter.Matches` asigna con LINQ en cada una | Nada garantiza que se note: «primera consulta de existencias dentro de un bucle del paso, o la primera medida con SimCli» | B16 |
| TD-379 | Cancelar una reserva no comprueba quién reservó | Su historia, recursos-y-materiales 009, ya está Hecha y no la cerró | A8 |
| TD-381 | La edad y la etapa de cada vivo se calculan dos veces por paso (filas y resumen) | Nada garantiza que se note: «primera medida del coste de publicar con SimCli» | B19 |
| TD-382 | El registro de fallecidos y el resumen recorren todas las fichas tras cada cambio de ficha | Nada garantiza que se note: «primera medida del coste de publicar con SimCli» | B19 |
| TD-383 | `LifecycleSavableState.WriteState` reconstruye las filas y escribe un texto por ficha en cada hash | Nada garantiza que se note: «primera medida del coste del hash con SimCli o con 10 000 fichas» | B19 |
| TD-386 | No hay marca de presentación para archivos de parámetros sueltos | Nada garantiza que se note: «primera historia que cargue parámetros de presentación» | B10 |
| TD-387 | Hay dos eventos de cambio de idioma | Su historia, textos-traducibles 018, ya está Hecha y no la cerró | A14 |
| TD-388 | El diagnóstico `SubscriberFailed` guarda la excepción y nadie lo lee | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A14 |
| TD-389 | `FootprintOwner.Kind` es un `byte` libre sin registro de tipos | Nada garantiza que se note: «primera historia que dé de alta una huella» | B23 |
| TD-393 | No se comprueba `pendiente_max_grados` ≤ `pendiente_max_transitable_grados` de caminos (no es de F4) | Nada garantiza que se note: «historia de datos de caminos» | A13 |
| TD-394 | No se comprueba que la distancia mínima al agua y la edad mínima de una especie no superen las máximas | Nada garantiza que se note: «historia generacion-del-mapa 016» | A13 |
| TD-395 | `StarterPlantRules` lee las cantidades del JSON y las trunca a cm³ aparte de `Quantities` | Nada garantiza que se note: «cuando los validadores cruzados reciban tablas tipadas» | A13 |
| TD-396 | `Run_WholeBattery_FitsTheTimeBudget` mide tiempo real y ha fallado con la suite completa en máquinas cargadas | Nada garantiza que se note: «la próxima vez que falle al integrar» | C5 |
| TD-399 | En la franja de rampa junto a una rambla en ladera, el ruido puede dejar el terreno más bajo que el borde de la rambla | Su historia, generacion-del-mapa 012, ya está Hecha y no la cerró | A12 |
| TD-404 | El aviso de orden de carga compara el guardado con la lista tal como la entrega el anfitrión, sin aplicar F2 | Nada garantiza que se note: «historia del cargador de mods, que entrega el orden efectivo» | D1: fila en la épica de mods, que no existe: crearla aplazada |
| TD-405 | Los rangos de `organic_matter_pct` y `ph` de `resources.jsonc` quedarán duplicados cuando suelo tenga sus parámetros | Nada garantiza que se note: «primera historia de datos de suelo» | D1: fila en la épica de suelo, que no existe: crearla aplazada |
| TD-406 | Un mod que añade un sustrato de suelo no amplía los valores de `substrate` de `earth` (regla 4) | Nada garantiza que se note: «primer mod o contenido que añada un sustrato de suelo» | D1: fila en la épica de suelo, que no existe: crearla aplazada |
| TD-407 | Los IDs de recurso y las etiquetas que cita `settlers/needs` no llevan `x-ref` al catálogo | Nada garantiza que se note: «la historia que cablee el consumo de necesidades con recursos» | A6 |
| TD-410 | `TextBootstrap` pasa firmas de parámetros vacías al validador | Nada garantiza que se note: «primer texto con esos sufijos en `data/locale/`» | A14 |
| TD-411 | Los diagnósticos del catálogo en ejecución no se escriben en ningún registro | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A14 |
| TD-412 | Al cambiar de idioma los controles se notifican dos veces (`SetLocale` y `PropagateNotification`) | Nada garantiza que se note: «primera medida de un cambio de idioma con pantallas reales» | A14 |
| TD-413 | CA-22 sobre la tipografía real no es un test automático | Nada garantiza que se note: «cuando haya prueba headless del motor en `/smoke-check`» | B38 |
| TD-414 | `ControlTreeLayout` solo salta los `CanvasItem` ocultos | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B38 |
| TD-415 | El recorrido del árbol de controles no tiene test automático ni lo lanza nada | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B38 |
| TD-416 | `PseudoLanguageSwitch.ReadMargin` repite el enlace de `TextBinding` | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B38 |
| TD-417 | `TextStartup.Catalogue` sigue accesible además de `GameTexts.Catalogue`: una vista que use el primero no se vería en pseudoidioma | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B38 |
| TD-418 | Medir con SimCli. Generación a 4 km: remate y dos drenajes, hueco de cancelación en `MapFinishing.Pieces`, estratos, transformada… | Su historia, generacion-del-mapa 022 (Bloqueada), no la recoge en sus criterios | C6 |
| TD-419 | `espesor_capa_m` no está en `data/` | Nada garantiza que se note: «primera historia de terraformación o la que monte el arranque de partida» | B27 |
| TD-420 | El umbral de boca deja las ramblas en ≤ 0,16 m de hondo en los 120 m del lecho seco, frente a `profundidad_rambla_m` = 1 | Nada garantiza que se note: «primera captura del valle» | A12 |
| TD-421 | El contrato provisional de especies no trae `distancia_min_m` ni fertilidad | Nada garantiza que se note: «épica de vegetación» | D1: fila en la épica de vegetación, que no existe: crearla aplazada |
| TD-422 | No se cruzan `gpu_budget_ms_per_frame` ≤ `storm_gpu_budget_ms_per_frame` ni los subpasos de activación con el mínimo | Nada garantiza que se note: «hidrologia 003 o primer mod que cambie estos valores» | A13 |
| TD-423 | La rama de densidad de CA-11g (100 plantas de ribera o más) no se ejercita | Nada garantiza que se note: «cambio de los datos de ribera o épica de vegetación» | C5 |
| TD-424 | El drenaje puede dejar una celda rellenada unos milímetros sobre `altura_max_m` y las garantías sobre semillas no lo comprueban | Su historia, generacion-del-mapa 019, ya está Hecha y no la cerró | A12 |
| TD-425 | La forma del domo, las teselas y el hueco entre afloramientos son constantes del código | Nada garantiza que se note: «primer ajuste del aspecto de los afloramientos» | B25 |
| TD-427 | `Merge` no llama a `CheckNodeSpacing`, y `CheckNodeSpacing` no excluye los pares de nodos ya unidos por un camino (CU-07) y… | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B30 |
| TD-428 | Faltan en `data/` `longitud_suavizado_m`, `radio_rescate_max_m`, `material_muro_camino` y, en las uniones, el ángulo mínimo, las… | Nada garantiza que se note: «caminos 005 (uniones), 006 (suavizado) y 020 (rescate), lo que use cada valor» | B12 |
| TD-430 | Los códecs de recursos escriben cada ID de texto en línea, sin la lista de IDs delante (ADR-0012 D1), y ante un ID desconocido… | Nada garantiza que se note: «primera historia de migración de guardados o de alias, y como tarde el vertical slice» | B14 |
| TD-432 | `ConservationCheck._seen` usa el hash sintetizado de un record con texto (semilla por proceso) | Nada garantiza que se note: «la próxima historia que toque `ConservationAudit`» | B16 |
| TD-433 | `Ratio` se lee en tres sitios con validaciones distintas | Nada garantiza que se note: «la próxima historia que guarde un `Ratio`» | B17 |
| TD-434 | CA-15g de hidrología (molino que lee el caudal de una celda) sin historia | Nada garantiza que se note: «historia o épica que traiga el molino» | D1: fila en la épica `obras-hidraulicas` (molino) |
| TD-435 | CA-28b de hidrología (cuánto cambia el valle entero con 10, 15 y 90 días) sin historia | Nada garantiza que se note: «spike R-04» | D1: criterio en hidrología 037 |
| TD-436 | La validación de `tormentas_por_estacion` de CA-33 de hidrología sin historia | Nada garantiza que se note: «primera historia que añada `tormentas_por_estacion` a `data/`» | D1: fila en la épica de clima, que no existe: crearla aplazada |
| TD-437 | La raíz pasa `ReasonIds` vacío a `ModHost`, porque los códigos de rechazo de cada sistema repiten los de los demás | Nada garantiza que se note: «primer mod de código o aviso `mod_failure`» | B6 |
| TD-439 | `SubstepsPerNaturalDay` de la cabecera no se lee | Nada garantiza que se note: «la historia que dé los subpasos a la hidrología por la raíz» | A20 |
| TD-440 | La carga no comprueba la versión del generador, el hash del valle ni las versiones de azar de la cabecera | Nada garantiza que se note: «historia guardado-y-carga 015 (escribe la cabecera con `GeneratorVersion` y `ValleyHash`; hoy nadie los rellen» | D1: criterio en guardado 015 |
| TD-441 | En un tramo compartido `HeightOnStrip` mide la distancia con el punto e ignora `distanceMm` | Nada garantiza que se note: «la historia de la malla de caminos» | A18 |
| TD-442 | Una calzada que atraviesa otra unión sin unirse se dibuja con la huella cortada en diagonal en vez de rechazarse | Su historia, caminos 005, ya está Hecha y no la cerró | B32 |
| TD-443 | `FormatVersionCheck` rechaza toda sección con otra `StateVersion`, también una antigua que el sistema sabe leer (ADR-0012 D10) | Nada garantiza que se note: «compatibilidad de guardados, vertical slice» | B35 |
| TD-444 | `DeferredDayState.ImportState` no comprueba que `DueStep` sea posterior al paso cargado | Nada garantiza que se note: «la próxima historia que toque el diferido, y como tarde el vertical slice» | A9 |
| TD-445 | Los fallos de mods (`ModFailures`) no se guardan y tras cargar la lista empieza vacía | Nada garantiza que se note: «la historia que traiga los avisos (`mod_failure`)» | B35 |
| TD-446 | Tras cargar con otro `data/`, la partida usa el paso guardado pero `GameSession` no lo expone | Nada garantiza que se note: «la historia que construya la cabecera al guardar o monte `Game` (montaje 013)» | D1: criterio en guardado 015 |
| TD-447 | La carga no compara la huella de los mods | Nada garantiza que se note: «el cargador de mods» | B35 |
| TD-449 | La lámina de régimen solo está probada en un cauce recto | Su historia, generacion-del-mapa 021 (Partida), no la recoge en sus criterios | C6 |
| TD-452 | El resumen del paso no informa de la lluvia caída | Su historia, hidrologia 036 (Lista), no la recoge en sus criterios | D1: criterio en hidrología 036 |
| TD-455 | Los ayudantes de lectura de cantidades y reales se copian en cada binding de datos (sustrato, tipo de camino, desplazamiento,… | Nada garantiza que se note: «el siguiente binding de parámetros (refactor en commit aparte)» | B11 |
| TD-456 | La tangente en grados de `Batter.Tangent` se repite en `WadiSection`, `Outcrops` y `ValleyProfile` | Nada garantiza que se note: «la próxima historia que toque `MapGeneration` o necesite otra copia» | B26 |
| TD-457 | `SegmentOrder` es más estricto que la regla 3 | Su historia, terraformacion 012-3, ya está Hecha y no la cerró | A1 |
| TD-459 | Los tramos de un encargo bloqueado aceptan «en ejecución» y «terminado» | Su historia, terraformacion 025 (Lista), no la recoge en sus criterios | D1: criterio en terraformación 025 |
| TD-461 | El corte en roca cuesta como el de tierra | Su historia, terraformacion 013, ya está Hecha y no la cerró | A1 |
| TD-463 | La consulta de solape recorre todos los encargos, también los terminados, por cada celda de la huella, y el reparto reserva la… | Su historia, terraformacion 023 (Bloqueada), no la recoge en sus criterios | D1: criterio en terraformación 023 |
| TD-464 | Cada celda del borde recorre su talud muestra a muestra | Su historia, terraformacion 021 (Lista), no la recoge en sus criterios | C6 |
| TD-465 | Mover un nodo, partir un tramo o desmantelar dejan filas muertas (tramos y nodos) en el estado y en el hash | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A11 |
| TD-469 | `RoadPlanChecks` consulta la red varias veces por tramo y nodo | Nada garantiza que se note: «la vista previa de caminos o la primera medida con planos largos» | B32 |
| TD-470 | El test de raíz única busca texto | Nada garantiza que se note: «la primera historia que añada otro anfitrión» | C1 |
| TD-471 | SimCli construye su propia petición de partida en lugar de usar `BaseGameContent.NewGame`, como `Game`: pueden divergir | Disparador cumplido: el código que esperaba ya existe o ya se tocó | B34 |
| TD-472 | Cada ejecución de SimCli en los tests genera el mapa de 4 km en Debug (10–12 s) | Nada garantiza que se note: «la batería completa registrada pasa de la hora, o se añaden más pruebas de proceso. Triaje r722: sigue (SimCli» | C5 |
| TD-475 | `settlement`, `campsite` y `founders` están fijos en `SessionPorts.AbsentSystems`: nada falla si se sustituye un neutro sin… | Nada garantiza que se note: «el primer paso real de creación (generación 021)» | B34 |
| TD-479 | La regla de los lectores de solo lectura da por copia cualquier método con un `Span<T>` | Nada garantiza que se note: «el primer lector nuevo con un `Span<T>`» | C1 |
| TD-482 | La cara de cada celda de muro sale solo del lado alto (2 m o 2,828 m), no del trazo | Su historia, terraformacion 012-3, ya está Hecha y no la cerró | A1 |
| TD-486 | La entrada del solver de GPU es solo de `NewGameRequest` | Nada garantiza que se note: «la historia que ponga la carga en `Game`» | A20 |
| TD-488 | Si el `BeginStep` de la GPU falla después de despachar las fuentes, el solver no queda inválido | Nada garantiza que se note: «la historia que trate los fallos del dispositivo de GPU» | A21 |
| TD-489 | Si el paso que falla traía `ElevationEdits`, el lecho ya los tiene aplicados y `Load` no los deshace | Nada garantiza que se note: «la historia que decida qué hace la simulación ante el fallo» | A21 |
| TD-490 | Un paso con un embalse de 30 m a 4 km cuesta 1159 ms de GPU (865 subpasos) | Nada garantiza que se note: «la partida en marcha en `Game`» | C6 |
| TD-492 | `RiverlessWaterSolver` copia la entrada campo a campo y `DryRiverSolver` de las pruebas lo duplica | Nada garantiza que se note: «un campo nuevo en `WaterStepInput`» | A20 |
| TD-499 | La rejilla de rutas relee vegetación y barro en `roads.daily`: si quien los cambia corre después en el cierre, va un día por… | Su historia, montaje 019 (Partida), no la recoge en sus criterios | D1: criterio en montaje 019c-1b |
| TD-500 | `ApplyDailyCosts` recorre el mapa entero (4 millones de celdas a 4 km, tope de 50 ms del cierre) | Nada garantiza que se note: «montaje 019c-1b (mete la rejilla de rutas en la raíz): medir allí el cierre del día. Triaje r722: el bucle sig» | C6 |
| TD-503 | La previsión de horas de preparar acopios automáticos solo cuenta los cortes, no el material de los muros demolidos | Nada garantiza que se note: «la historia de obras» | A1 |
| TD-505 | La piedra comprometida de un muro parado no se libera (`release_stalled_earth` solo mira rellenos) | Nada garantiza que se note: «la historia de obras que emite el comando» | A2 |
| TD-506 | `ReservableLotsOf` recorre todos los sitios, contra la intención de ADR-0015 | Nada garantiza que se note: «la historia de `logistica/almacenamiento`» | C6 |
| TD-507 | Las existencias que no son acopios no tienen posición | Nada garantiza que se note: «el cableado de `logistica/almacenamiento`» | D1: fila en la épica `recursos-y-materiales` (almacenamiento) |
| TD-508 | Un tramo cuyas celdas ya planea entero otro anterior nace Terminado, antes de moverse la tierra | Su historia, caminos 010c, ya está Hecha y no la cerró | A22 |
| TD-509 | Cancelar un tramo de un camino no suelta hasta el siguiente relleno o corte lo que otros cortes guardan para sus rellenos | Su historia, terraformacion 016 (Partida), no la recoge en sus criterios | A2 |
| TD-510 | `CommittedEarth.cs` pasa de 300 líneas; separar el comando `release_stalled_earth` | Disparador cumplido: el código que esperaba ya existe o ya se tocó | A2 |
| TD-511 | Vaciar un acopio solo traslada lo libre | Su historia, terraformacion 026, ya está Hecha y no la cerró | A2 |
| TD-513 | Las órdenes en cola de una partida cargada reciben tiques nuevos y no se guarda de quién eran | Nada garantiza que se note: «guardar y cargar desde el juego, con la marca «en cola» de herramientas-de-trazado 018» | B3 |
| TD-517 | La partida solo recibe el terreno de la generación | Sin disparador | A20 |
| TD-518 | `ChunkRegeneration.cs:7,42-44`: el trozo rehecho no trae estratos ni marcas de roca (ADR-0009 D8 habla del trozo entero) y ningún… | Sin disparador | B27 |
| TD-519 | Los valores de diseño de la marca de la órbita (radio de 24 px, grosor y color) están en el código (`PivotMarker.cs:10-12`) con… | Sin disparador | B39 |
| TD-520 | `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames(5)` falló con la máquina cargada (r355 y r423 | Sin disparador | C2 |
| TD-522 | `DeathRisk.YearlyRisk`/`DailyChance` (`DeathRisk.cs:45-60`) encadena interpolación × factor de salud × factor de carencias +… | Sin disparador | A16 |
| TD-523 | `ConservationAudit.Check` (`ConservationAudit.cs:83-88`) hace `sites.Copy()` y agrupa cada paso | Sin disparador | B16 |
| TD-524 | (a) Ningún test obliga a cerrar los objetos de un esquema nuevo con `additionalProperties`/`unevaluatedProperties` (hoy los 26 lo… | Sin disparador | B10 |
| TD-525 | Cuando alguien cargue una partida en el juego o en SimCli | Sin disparador | D1: fila en la épica `montaje` (cargar desde el juego) |
| TD-530 | La rampa de unión en curva cerrada se mide en los bordes por la distancia del eje | Nada garantiza que se note: «se juega o se prueba un cruce con curva automática a menos de la rampa de unión más el corte, o se pide medir » | A10 |
| TD-532 | La cota del giro suave de los nodos de curva usa el radio mínimo más grande de todos los tipos | Nada garantiza que se note: «un tipo con `min_curve_radius_m` distinto (previa r612)» | A10 |
| TD-533 | La exención del contacto en el nodo de curva junto a un cruce (079b) solo es simétrica dentro del plano | Nada garantiza que se note: «un plano que era construible antes de la 079 da overlap junto a un camino construido redondeado, o el primer c» | A10 |

## 5. ESPERA SEGURA (43)

| Deuda | Qué es | Quién la hace visible |
|---|---|---|
| TD-128 | `ReplayState` (test de medida de entidades 016) copia los bucles de `IdIndex.RemoveRows` y `OwnerIndex.Unlink`: si esos índices… | `comprobar-deuda.ps1` (EXACTA) al tocar IdIndex.cs y OwnerIndex.cs; sin tocar desde que se anotó |
| TD-142 | El lado de la celda (`CellSizeMm`, y su diagonal) es privado de `StepGeometry`, y ADR-0008 D1 quiere que lo dé la rejilla | geometría 024 (Lista) |
| TD-150 | `TextCulture` (historia 007) valida y normaliza el código de carpeta por su cuenta, igual que `LanguageCode` | `comprobar-deuda.ps1` (EXACTA) al tocar TextCulture.cs; sin tocar desde que se anotó |
| TD-162 | `ArcFromTangent.cs` tiene 290 líneas y seis tipos | `comprobar-deuda.ps1` (EXACTA) al tocar ArcFromTangent.cs; sin tocar desde que se anotó |
| TD-163 | `Exact.Rounded` y `Exact.ToGrid` repiten en enteros la regla de `GeoRound` (mitades lejos de cero, lanzar fuera de `int`) | `comprobar-deuda.ps1` (EXACTA) al tocar ArcFromTangent.cs; sin tocar desde que se anotó |
| TD-174 | Un tipo registrado sin manejador solo falla al emitirlo, no al arrancar | montaje 037, CA-H037-2 (Lista) |
| TD-182 | `StepGeometry.cs:33` conserva su propio `CellSizeMm = 2000` y la historia pide una constante compartida | geometría 024 (Lista) |
| TD-185 | `CommandQueueAllocationTests` solo mide comandos aplicados, no rechazados | `comprobar-deuda.ps1` (EXACTA) al tocar CommandQueueAllocationTests.cs; sin tocar desde que se anotó |
| TD-186 | Un tipo sin manejador solo falla en `Commit`, tras haber enviado los comandos anteriores, y `Open` pide el registro aparte | montaje 037, CA-H037-2 (Lista) |
| TD-195 | Las causas de muerte y sus códigos están en el código | ciclo de vida 011 (Lista) |
| TD-221 | `LanguageMetadataValidator.cs` tiene 348 líneas (umbral ~300) | `comprobar-deuda.ps1` (EXACTA) al tocar LanguageMetadataValidator.cs; sin tocar desde que se anotó |
| TD-228 | `PlayerOrder<TCommand>` repite la idea de `HeldCommand<TCommand>` de `ModCommandScope` | `comprobar-deuda.ps1` (EXACTA) al tocar ModCommandScope.cs; sin tocar desde que se anotó |
| TD-233 | `LifecycleDailyProcess.Run` recorre también a los fallecidos y lee cada ficha entera | ciclo de vida 026 (Lista) |
| TD-239 | `LayerValidator` hace pasar `add_to` y `remove_from` por `patch` para no tocar `LayerTableSchema.cs`: algo propio de `patch` se… | `comprobar-deuda.ps1` (EXACTA) al tocar LayerTableSchema.cs; sin tocar desde que se anotó |
| TD-240 | `LayerComposer` junta componer capas y operar sobre listas | `comprobar-deuda.ps1` (EXACTA) al tocar LayerComposer.cs; sin tocar desde que se anotó |
| TD-251 | La distancia de edad media al morir entre vivir bien y con carencia baja de unos 17 a unos 10 años (cifras a mano) | ciclo de vida 026 (Lista) |
| TD-252 | `LifecycleDefinition.MortalityFreeUntilAgeYears` es opcional (0) | ciclo de vida 030, hecha en la rama r748, sin integrar |
| TD-260 | `LoggedOrder<TCommand>` compara por referencia los `ImmutableArray` del comando | montaje 015 (Lista) |
| TD-264 | `result_changed` y `trip_discarded` están escritos en el puente, lejos de `RejectionReasons` | `comprobar-deuda.ps1` (EXACTA) al tocar RejectionReasons.cs; sin tocar desde que se anotó |
| TD-310 | Un mod que emite un tipo registrado pero sin manejador pasa la retención y lanza en `ModCommandScope.Commit`, fuera de la… | montaje 037, CA-H037-2 (Lista) |
| TD-351 | Con `sinuosidad_max` cercana a 1,0 el eje, que tiene una curva, ya la supera aunque el cauce salga recto | generación 034 (Lista) |
| TD-352 | V25 y V26 no se comprueban al arrancar y el eje supone `distancia_cauce_centro_max_m` menor que el radio mínimo | generación 034 (Lista) |
| TD-358 | `IStepSubscriber` con origen `Mod` y `ModHost` son dos vías para anunciar a un mod, y solo la antigua captura fallos | montaje 014 (Lista) |
| TD-380 | `publication_cadence` está en `data/` y en su esquema, pero nada la carga ni la lee | ciclo de vida 030, hecha en la rama r748, sin integrar |
| TD-384 | `DeathCauses.CodeOf` e `IdOf` repiten la misma tabla y no admiten causas de mod | ciclo de vida 011 (Lista) |
| TD-401 | Las transiciones publican el estado sin fase, progreso ni error | estado de la partida 005, CA-08 (Lista) |
| TD-426 | `CpuWaterSolver`: `RequestSheet` de un paso ya pasado se ignora sin avisar, `Load` a mitad de paso descarta los subpasos… | hidrología 053 (Lista) |
| TD-448 | Ningún tipo implementa `IWaterSettlingDay` fuera del test y ninguna historia lo asigna (agua del suelo y acuífero incluidos) | generación 021c (Bloqueada, viva) |
| TD-467 | La reutilización es por trozo entero entre nodos | herramientas 075 (Borrador) |
| TD-474 | Una creación que falle por algo distinto del rechazo de la petición devuelve sesión nula sin motivo | estado de la partida 005, CA-08 (Lista) |
| TD-481 | `PointAt` busca la cuerda en orden y la altura de un nodo sobre un tramo existente rehace su perfil | herramientas 076, CA-H076-7 (Borrador) |
| TD-485 | Un paso de agua en GPU va entero en un fotograma y cuesta unos 3 | hidrología 046b (Lista) |
| TD-487 | `GpuWaterSolver.cs` tiene 429 líneas (búferes, fuentes, núcleo, resumen y lámina en una fachada) | hidrología 052 (Lista) |
| TD-494 | La pendiente de la rampa de unión no se comprueba contra el máximo del tipo | herramientas 072 (Implementada, sin cerrar) |
| TD-495 | Al partir un tramo, o construir parte de un arco, se guardan las cuerdas rectas | herramientas 080 (Borrador) |
| TD-497 | `RoadPlanEvaluator.cs` pasa de 400 líneas, `RoadPlanJunctions` de 300 y `RoadPlanChecks` está repartida en dos archivos | herramientas 090 (Lista) |
| TD-498 | No hay adaptador real de `IRouteCellSource` ni de `IRouteDirtyCells` | montaje 019c-1b (Bloqueada, viva) |
| TD-502 | `BuildRoadHandler` pediría terraformación y no reservaría madera para un tramo pasarela, y guardaría el modo en alzado pedido | caminos 010d, CA-H010d-R3 (Bloqueada, viva) |
| TD-521 | La raíz de composición crece por encima de los umbrales | montaje 019c-1a (Lista) |
| TD-526 | `RebuildDerived` corre en orden ordinal de `SystemId` (`StateSectionSet.cs:73-76`): `roads.passability` reconstruye antes que… | montaje 019c-1b (Bloqueada, viva) |
| TD-528 | `LeavesRoomForItsArc` repite la fórmula del alcance de `Fillet.Round`: un cambio de la fórmula del arco exige tocar dos sitios y… | `comprobar-deuda.ps1` (EXACTA) al tocar Biarc.cs; sin tocar desde que se anotó |
| TD-529 | Un clic suave que cae exactamente donde empieza el arco del quiebro vecino se acepta como construible sin sitio (a 1 mm más se… | herramientas 084 (Lista) |
| TD-534 | El faldón del mapa (`MapSkirt`) se construye una sola vez | render 041 (Lista) |

## 6. OBSOLETA (43)

Rutas de `src/Simulation/` abreviadas.

| Deuda | Qué era | Evidencia |
|---|---|---|
| TD-130 | Los propósitos de azar `lifecycle.sex`, `lifecycle.orientation` y `lifecycle.name` no están en ningún arranque | `Session/GameSession.cs:149-159` |
| TD-131 | `SettlerTable.AliveCount` no se reconstruye al cargar un guardado | `Settlers/Lifecycle/LifecycleSavableState.cs:81` |
| TD-139 | Una pendiente fuera de ±1000 ‰ lanza excepción, y los tramos de un mismo camino no tienen límite de pendiente (ADR-0014 D2) | Pendiente acotada en su único uso: `Roads/Passability.cs:51`, `Roads/SurfaceSlowness.cs:67-68` |
| TD-140 | Falta calcular la pendiente en ‰ a partir de las dos cotas (ADR-0016 D10) y su redondeo no está decidido | Calculada, con el redondeo decidido: `Roads/StepPassability.cs:88-94` |
| TD-149 | `TextParameters` vive en `Content`, que `Presentation` no referencia | `Game` lee el margen y lo pasa: `src/Game/Text/GameTexts.cs:45` |
| TD-191 | `CreateFounderCommand` no tiene códec, que ADR-0003 exige a todo comando (`ICommandCodec` aún no existe) | Hay códecs: `Session/SessionCommands.cs:84` y `RequireCodecs` en `:96` |
| TD-196 | `DieCommand` no tiene códec, que ADR-0003 D11 exige a todo comando (`ICommandCodec` aún no existe) | Hay códecs: `Session/SessionCommands.cs:84` y `RequireCodecs` en `:96` |
| TD-225 | El buzón no deja leer ni restaurar las órdenes en cola ni su contador | `Commands/CommandQueueSaving.cs:27,119,149` |
| TD-232 | `LifecycleDailyProcess.Run` calcula la fecha desde `completedSteps` y no comprueba que ese número cierre un día | Montado: `Session/SessionProcesses.cs:98-142`, `Session/SessionCommands.cs:68` |
| TD-234 | `lifecycle.daily` va después de `attributes.daily`, que aún no existe | `Session/SessionProcesses.cs:25` declara `AbsentAttributesDaily` |
| TD-266 | Nada llama todavía a `PartnerFormation.Run`: en el juego no se forman parejas hasta que el paso diario lo llame tras las muertes,… | Se llama desde `Settlers/Lifecycle/LifecycleDailyProcess.cs:49-51` |
| TD-269 | Nada llama todavía a `ConceptionStep.Run`: en el juego no hay gestaciones hasta que el paso diario lo llame tras muertes y… | Se llama desde `Settlers/Lifecycle/LifecycleDailyProcess.cs:49-51` |
| TD-270 | `PregnancyTable` no entra aún en el hash de ningún arranque, y el guardado debe llevar sus dos tablas (gestaciones y últimos… | `Settlers/Lifecycle/LifecycleStateCodec.cs:84-85` |
| TD-273 | Nada llama todavía a `BirthEmitter.Run`: en el juego no nace nadie hasta que el paso diario lo llame tras muertes, parejas y… | Se llama desde `Settlers/Lifecycle/LifecycleDailyProcess.cs:49-51`; manejador en `Session/SessionCommands.cs:67` |
| TD-285 | Nada llama todavía a `DeprivationDeath.Run` ni le pasa las muertes (falta el proceso de necesidades) | Se llama desde `Settlers/Needs/NeedsStepProcess.cs:42-65` |
| TD-286 | Los contadores de agotamiento entran en el hash pero no se cargan de un guardado | Lo importa `Settlers/Needs/NeedsSavableState.cs` (`Import`) |
| TD-287 | `DieHandler` admite un solo suscriptor de muertes (`IDeathEvents`) | Reparte a varios: `Settlers/Lifecycle/LifecycleSubscribers.cs:17` |
| TD-302 | `ShelterAssignment` y `ExhaustedRest` entran en el hash pero no se importan de un guardado | Lo importa `Settlers/Needs/NeedsSavableState.cs` (`Import`) |
| TD-312 | El diferido pendiente no se importa de un guardado | Se guarda e importa: `Loop/DeferredDayState.cs:52` |
| TD-323 | El anfitrión tiene que llamar a `NeedAlerts.Observe` tras el desgaste y a `Publish` una vez por paso, y avisarle de las muertes | Se llama desde `Settlers/Needs/NeedsStepProcess.cs:42-65` |
| TD-327 | Nada de la aplicación carga aún el contenido | `src/Content/BaseGameContent.cs:153` |
| TD-345 | Si la raíz de composición no incluye `TerrainGrid.ChangeRecorder` en el bucle, no se publica el `TerrainChangeSet` (agua y vista… | `Session/SessionProcesses.cs:23` |
| TD-355 | Los generadores `mapgen.axis` y `mapgen.channel` se declaran en `MapGenRollPurposes.TextIds` pero ninguna composición los reúne… | `Session/GameSession.cs:149-159` |
| TD-356 | El ejecutor en hilo propio no se ha probado dentro de Godot mono al cerrar o recargar | Se libera: `src/Game/SessionHost.cs:74`, `src/Game/HostedGame.cs:97` |
| TD-360 | `PublishContext` no entrega el interés a los publicadores | `Publication/IStatePublisher.cs:19` lleva `ToolRegionChunks` |
| TD-361 | Una publicación repetida entre pasos tiene el mismo `Step` que la anterior | `src/Presentation/View/PublicationConsumer.cs:40` |
| TD-374 | Las cargas y las obras vacías no se borran y no hay forma de retirar un sitio | `Resources/ResourceSites.cs:193-222`, `World/Terraforming/StockpileCommands.cs:247`, `World/Terraforming/ClearingOfStores.cs:99` |
| TD-378 | Los cuatro comandos de recursos no tienen `ICommandCodec` | `Resources/ReservationCommandCodecs.cs`, registrados en `Session/SessionCommands.cs:87` |
| TD-385 | Quien registre los sistemas puede apuntar `LifecycleSavableState` y además `SettlerTable` (mismo `SystemId`) | El ciclo de vida entra una sola vez: `Session/SessionStates.cs` (`Hashed`) |
| TD-392 | `MapGenerator.Create` recibe `bankFlatWidthM` a mano y ya existe `RoadLimitParameters.MinNodeSpacingM`: el generador podría usar… | Sale de los datos: `Session/SessionValley.cs:34` |
| TD-397 | `AbandonedMeanders.ApexClearM` (200 m) es un parámetro de diseño en el código | Viene de datos: `MapGeneration/AbandonedMeanders.cs:72` |
| TD-398 | Las constantes del ruido (amplitudes, escala y octavas) están en el código y ADR-0009 D14 las quiere en `data/` | `MapGeneration/NoiseMask.cs` usa los datos (`_shape`); en `MapGeneration/GradientNoise.cs` solo quedan constantes matemáticas |
| TD-400 | `ISimulationView` solo se obtiene de `PublisherRegistry` | `Session/SessionProcesses.cs` (`Publishers`) recibe el canal ya creado |
| TD-402 | `SaveCoordinator.RequestSave` no es seguro desde otro hilo con `ThreadedSimulationRunner` (`SimulationWorld.AtBoundary` sin… | Se pide entre pasos: `Loop/ISimulationRunner.cs:45`, `Loop/ThreadedSimulationRunner.cs:134` |
| TD-409 | Nada registra `ResourceCommands` ni `ResourceOwnership` fuera de los tests | `Session/SessionCommands.cs:70`, `Session/SessionStates.cs:123-124` |
| TD-431 | Los códecs de ciclo de vida, necesidades y recursos ignoran `version` | Solo pasa la versión 1: `Settlers/Lifecycle/LifecycleCommandCodecs.cs:9-11` |
| TD-450 | `CpuWaterSolver.Load` no restablece la cota | Resuelta en la rama r713 (`previa-r713`); `Water/CpuWaterSolver.cs` |
| TD-451 | La lámina publicada es nula tras cargar hasta el primer paso y el último resumen publicado no va en la instantánea | `Water/WaterPublication.cs` (`WriteState`/`ReadState`) |
| TD-453 | Un traslado de agua repetido con otro destino tumba el paso | Se rechaza y se avisa: `Water/WaterProcesses.cs:166,183,257` (hidrología 049) |
| TD-454 | `water.step` atiende el agua en línea | El puerto pasa por el hilo de render: `src/WaterGpu/GpuWaterPort.cs:117` |
| TD-473 | «Pausa a 1x» depende de que la vista cree el `StepPlanner` | `src/Game/HostedGame.cs:67` crea el planificador con la partida |
| TD-483 | `SlopeCheck` no conoce los muros | Conoce los muros: `World/Terraforming/SlopeCheck.cs:25,114-115` |
| TD-491 | Un día del valle en SimCli con la gemela seguía en unos 6 min con 24 hilos tras optimizar | Medida ya superada: 30 días en unos 40 min (`production/informes/soak/soak-s1-d30-2026-12-16.md:12`) |
