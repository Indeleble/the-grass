# Revisión previa: sesion/r1189-evaluador (obras 014, evaluador del plano de acequias)

> **Fecha**: 2026-12-30 · **Revisor**: sesión r1192-revisar-014 (solo lectura, Opus) · **Diff**: `main...sesion/r1189-evaluador` (`4e4862437` test → `8de1db404` feat → `ac103d951` fix → `7c017f6ee` docs → `96422341e` refactor)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Tras el segundo repaso (r1195, al final): cerrados los siete. La primera ronda daba 6 abiertos y 2 de deuda; el primer repaso (r1193) cerró esos seis y abrió el 7, que había entrado con el arreglo (1 y 1).

Las reglas del trazo (`DitchSurvey`) son de verdad comunes y conservan el orden de motivos del manejador anterior. Lo que no es común es **qué celdas tienen camino**: ahí el plano y el manejador discrepan (hallazgos 1 y 2). Los dos salen de leer el código; no se han reproducido con un test, porque esta sesión no escribe fuentes.

## Filtro sin modelo
- `comprobar-antes-de-revisar.ps1`: 2 avisos: falta «Revisión de código» (hallazgo 6) y código posterior a la ficha (`96422341e` solo quita `using`; sin efecto). Premisas, using y documentos, limpios. `comprobar-deuda.ps1`: nada. `git diff --check`: limpio.
- Tests repetidos: `Preview` y `HydraulicWorks`, 228 superados; `CaptureBuilderTests`, 26. La batería rápida entera y el hash los cita la ficha; no se han repetido.

## Hallazgos
1. **[SERIO] El plano da por construible una acequia sobre los taludes de un camino construido, y el manejador la rechaza.**
   - **Dónde**: `src/Simulation/Preview/DitchPlanEvaluator.cs:121-140` (`DirtRoadCells`).
   - **Causa**: el manejador usa `RoadFootprints.At`, que para un tramo vivo con encargo da toda la huella del encargo, taludes incluidos, también cuando ha terminado (`WorkOrders.Roads.cs:58-70`; `_footprints` no se vacía al terminar). La captura recibe los encargos terminados con la huella **vacía** (`WorkOrders.Roads.cs:262-265`), así que el plano solo ve la franja.
   - **Escenario**: camino con desmonte o terraplén, ya construido; el jugador traza una acequia por una celda del talud, fuera del ancho. Plano: Construible, con comando. Manejador: `FaceOccupied`. Incumple el criterio 4 («mismo motivo») y el de ida.
   - **Arreglo**: que la captura sepa la huella del encargo de cada tramo vivo. Propuesta: publicar la huella de los encargos de camino terminados y qué encargo tiene cada tramo. Dos cuidados: `PublishedEarthworks.Holds` tiene que pasar a mirar `IsUnfinished`, porque hoy se apoya en la huella vacía; y `RememberWorkOrder`/`ForgetWorkOrder` no suben `Revision`, así que la red no se volvería a publicar. No vale filtrar por `RoadGroup`: un camino puede tener tramos vivos y demolidos.
   - No se arregla recortando el manejador a la franja: cambia una regla ya integrada.
   - **Tamaño**: con los 6 archivos de la rama se pasa del límite; va como historia de arreglo **en esta misma rama**, antes de integrar.
2. **[MEDIO] Motivo distinto sobre el cierre de un camino cancelado a medias.**
   - **Dónde**: mismo método, `:123`: toma los encargos con `RoadGroup != 0` sin mirar si su tramo sigue vivo.
   - **Escenario**: se cancela un camino empezado; el encargo queda en `Closing`, sin terminar y publicado con su huella (`CancelWorkOrderHandler.cs:69-83`), y el tramo pasa a `Cancelled`. Plano: `ditch_face_occupied`. Manejador: el tramo ya no cuenta, así que `ditch_face_under_works`.
   - **Arreglo**: el mismo enlace tramo → encargo del 1.
3. **[MEDIO] La huella de los encargos de camino no tiene ningún test.**
   - **Dónde**: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests.cs`: `LayRoad` nunca crea encargo y `NoOrders` lanza si se le pregunta. Quitar las líneas `:123-126` del evaluador no pone nada en rojo. Es lo que ha dejado pasar 1 y 2. `BuildDitchTests` tiene el mismo hueco en el manejador (`:682`, también con `NoOrders`).
   - **Arreglo**: con `RoadWorkOrders` reales, y en rojo antes de arreglar: camino con encargo sin empezar, en obra, terminado (celda de talud) y cancelado en cierre; cada uno compara plano y manejador. Añadir el de talud a `BuildDitchTests`.
4. **[MEDIO] Un comando por trazo incumple la regla 27, y ninguna historia lo recoge.**
   - **Qué exige**: `extension.md:77` (aprobada; decisión del usuario, 2026-11-30): «un solo comando atómico por plano» en acequias, que «se rechaza entero». ADR-0020 D2 describe el comando con un trazo, pero no autoriza partir el plano.
   - **Escenario**: plano con dos acequias; entre la captura y el paso, algo ocupa la segunda. Se construye la primera y se rechaza la segunda. Desde la 041 le pasa a **un solo trazo** que cruza una zanja.
   - **Dónde más**: viene de la 005 (`BuildDitchCommands.cs:19`); la 015 lo repite y se contradice («un comando por acequia… que se rechaza entero si una falla»), y la 041 habla de «comandos».
   - **Dónde arreglarlo**: en **historia propia**, no en la 014: cambia el formato de `ditches.build` (versión 3, lista de trazos), su codificación, el manejador (cada trazo ve las caras de los anteriores, como ya hace `planned`) y lo que devuelve el evaluador; unos 4 archivos.
   - **Para cerrarlo aquí**: ficha `Lista` escrita (la principal, o la rama si se le reclama), delante de la 041 y la 015; corregir en esas dos el texto, y en la 014 y en el comentario `DitchPlanEvaluator.cs:31` citar esa historia en vez de una `[PREGUNTA]`: la especificación ya lo decidió. Solo el usuario puede cambiar la regla.
5. **[MENOR] 22 líneas de más de 120 caracteres en archivos tocados.** Todas anteriores; la rama no añade ninguna. `.editorconfig` no fija máximo, pero se han partido en revisiones de esta épica (r1166).
   - `CaptureBuilder.cs:62, 86, 121, 168, 170`; `CaptureTerrainReader.cs:15, 81`; `WorldCapture.cs:63`; `CaptureBuilderTests.cs:233, 417, 418, 444, 445, 447, 555, 557, 558, 563`; `CaptureReadersTests.cs:44, 105, 201, 206`.
   - **Arreglo**: partirlas en un commit `refactor` aparte.
6. **[MENOR] Limpieza de la rama.**
   - `CaptureTerrainReader.cs:60` crea un `FaceChannels` (con sus tres columnas) en cada lectura de una cara con canal: guardarlo en un campo, como `DitchFaceUse`.
   - La ficha está `Implementada` sin `## Revisión de código`: `integrar.ps1` la pararía.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| 1. Canales y alzado en la captura | Cumple. |
| 2. Clase, motivos y arco ajustado | Cumple, salvo caminos con encargo (1 y 2). |
| 3. Ida: evaluar → comando → manejar | Cumple en lo probado; falla en el talud (1). |
| 4. Mismo motivo | **No cumple** con caminos con encargo (1 y 2). El resto, 14 motivos con test contra el manejador real. |
| 5. Ancho, hondo, toma, bocas | Cumple. |
| 6. Perfil de datos de hoy | Cumple; ningún motivo mira el agua. |

## Observaciones descartadas
- **Test escrito después** (`Evaluate_UnderAFootbridge_IsBuildable`): se acepta. La ficha lo declara, el resto de tests sí va antes, y vigila algo real: sin la condición de `DitchPlanEvaluator.cs:133` la franja daría `FaceOccupied`. No hay más tests posteriores declarados.
- **Encargos de pasarela**: no existen (`RoadTerraformingRequest.cs:410`), así que ahí no hay discrepancia.
- **Tramos demolidos**: salen del índice por trozos (`RoadNetwork.cs:205-208`), y el plano no los ve.
- **`CheckRecords` frente al editor**: misma cuenta que `TerrainEditor.FitsTheGpuRecord`; ancho, largo y boca los descartan antes las otras comprobaciones.
- **Para la 015**: un arco abierto desplaza lo que le sigue; la región que declare la herramienta tiene que cubrir el trazo ajustado, porque una celda sin capturar lanza excepción. Con el radio de 2 m del juego lo absorbe el margen de la región.

## Repaso de los arreglos (r1193-repaso-014, 2026-12-30)
Commits `d26e3eb52` (test), `ec752b758` (fix), `5929038a6`, `39ffb2720` y `21fe8aeaa`.

| Hallazgo | Resultado |
|---|---|
| 1 y 2 | **Cerrados.** `DitchPlanEvaluator.cs:120-140` va de cada tramo vivo a su encargo, como `RoadFootprints.TakenBy`; tomar o dejar un encargo sube `Revision` y la red se vuelve a publicar. |
| 3 | **Cerrado.** Cinco casos en el plano y el del talud en `BuildDitchTests`, con `RoadWorkOrders` real. |
| 4 | **Cerrado** por la historia 052 (en `main`), de la que dependen la 041 y la 015; ficha y comentario la citan. |
| 5 | **Cerrado.** Ninguna línea de más de 120 en los `.cs` de la rama. |
| 6 | **Cerrado.** `FaceChannels` en un campo; la ficha tiene «Revisión de código». |

7. **[SERIO, nuevo] La hierba deja de crecer para siempre en los taludes de un camino terminado, retirado o cancelado.**
   - **Dónde**: `src/Simulation/Vegetation/FreeCells.cs:166-169` (`FreeSoilMap.MarkTaken`).
   - **Causa**: es el quinto lector de la huella, y no pasa por `PublishedEarthworks.Holds`: recorre `WorkOrders.OrdersToPublish()` y marca ocupada toda `order.Footprint` sin mirar `IsUnfinished`. Se apoyaba en que un encargo terminado salía con la huella vacía; desde `ec752b758` (`WorkOrders.Roads.cs:264`) sale entera. El barrido de la ficha solo miró `PublishedEarthworks`, `Presentation` y `Game`.
   - **Escenario**: camino con desmonte o terraplén, ya construido. El paso diario de la hierba (`HerbaceousDayStep.cs:53`) da sus taludes por ocupados siempre; antes quedaban libres al terminar la obra. Si el camino se retira, o su encargo se cancela, tampoco vuelve en la franja. Los encargos sin camino no se ven afectados: terminados no se publican.
   - **Además**: `FreeCells.IsFree` (`:54`, `TryGetUnfinishedAt`) sigue diciendo que la celda está libre, así que las dos respuestas, que deben ser la misma, discrepan.
   - **Por qué no lo ve nada**: el hash del día 1 no tiene caminos, y ningún test de `Vegetation` tiene un encargo de camino terminado. Cambia el estado (y el hash) de toda partida con un camino así.
   - **Arreglo**: en `MarkTaken`, saltar los encargos con `!order.IsUnfinished`. Antes, en rojo: en `HerbaceousDayStepTests`, un encargo con `group` terminado, cuya celda tiene que reverdecer como dice `IsFree`. Corregir el barrido de la ficha. Un archivo de producción; al ser `src/Simulation`, no vale la vía corta.

**Lectores de los encargos terminados**: `IsOverlapped`, `IsOfEarlierSegment`, `IsPlannedByRoad` y `AutomaticsFor` pasan por `Holds`, bien; `GoesWith` y `TerrainOrderCancel` no leen la huella; `RoadFootprints` lee el estado, no lo publicado. Solo falla el del 7.

**Tests**: `Preview`, `HydraulicWorks`, `EarthworksPublisher`, `RoadNetworkPublisher`, `WorkOrder` y `RoadFootprints` (sin lentas): 644 superados. El 7 sale de leer el código; no se ha reproducido con un test, porque esta sesión no escribe fuentes.

## Segundo repaso: el hallazgo 7 (r1195-repaso-014b, 2026-12-30)
Commits `6f693151c` (test), `4a3594e01` (fix), `fc5886d0b` (test) y `215148df3` (ficha).

**7: cerrado.** `FreeCells.cs:167` solo marca los encargos con `IsUnfinished`, que se publica como `!IsEnded` (ni `Finished` ni `Cancelled`): la misma condición que `TryGetUnfinishedAt`, así que `FreeSoilMap` y `FreeCells.IsFree` vuelven a coincidir. Un encargo en cierre sigue ocupando sus celdas en los dos.
- **Test**: `Run_AfterTheWorkOfARoadEnds_GreensItsBattersAgain` (`Finished` y `Cancelled`) va en un commit anterior al arreglo; comprueba el talud, `IsFree` y que la franja del camino sigue sin hierba. El fallo inicial lo cita la ficha; no se ha repetido.
- **Barrido**: repetido con `git grep` en `src`; no aparece ningún lector de la huella publicada fuera de la tabla de la ficha.
- **Tests repetidos** en `215148df3`: `Vegetation`, `EarthworksPublisher` y `Preview` (sin lentas), 419 superados. Las rápidas enteras, las lentas y el hash los cita la ficha; no se han repetido.

**Apuntado, no es de esta rama**: `ClosingSurroundings` (`IsOccupied`, `CanReceive`) no tiene test con otro encargo al lado. Es anterior a la rama y lo apunta la principal.
