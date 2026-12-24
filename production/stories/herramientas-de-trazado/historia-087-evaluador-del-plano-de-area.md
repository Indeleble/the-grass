# Historia 087: Evaluador de la zanja: excavar a lo largo de un trazo con ancho y profundidad

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-24)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r709-terreno-087
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r709: implementada)

## Contexto
**Origen**: plan del MVP, H3 («excavo una zanja desde el río y el agua entra») y decisión del usuario del 2026-12-23 (`production/informes/decisiones-2026-12-23-zanja.md`): la zanja se traza como un camino, con ancho y profundidad, **sin inclinación**. Es el modo lineal de la regla 18 con fondo horizontal: **cota del fondo = terreno del primer punto − profundidad**, la misma en toda la zanja; donde el terreno ya está a esa cota o por debajo no se excava («tramo sin excavar», regla 19). Las pendientes de fondo (CA-59) y la cota por vértice quedan para después.
Es el evaluador del dueño (terraformación) para la zanja, sin incremental: lo mínimo para que la herramienta la enseñe y la confirme. `[PREGUNTA: aplicada la recomendada]` Se escribe aquí y no como terraformación 021, que se queda con la terraza (CA-64) y el cálculo incremental y pasa a depender de esta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 5, 17, 18 (modo lineal), 19 (segundo punto, con pendiente 0) y 22b (los taludes, fuera del ancho, en la huella); `mundo/terraformacion` (aprobada), reglas 1, 8, 11 y 14.
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`: CA-59c, CA-57 (la parte de excavar: solo baja), CA-18 (parte del evaluador, adaptado), CA-76, CA-77b, CA-71c.
**Requisitos**: TR-terra-011 (resto: el plano se calcula en la consulta), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D5, D8 y D9; ADR-0003 (aprobado), D2 y D7.
**Resumen del ADR**: el evaluador es código de `Simulation`, sin estado, que solo lee interfaces; la vista y la revalidación lo llaman sobre una captura y el comando sale con el resultado literal.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `7ce90638`)
- `StrokeBand.Cells` (087a) da las celdas de un eje con ancho; `IWorldReaders.Terrain.Surface(cell)` la cota de cada celda de la captura; `ITerraformingReader` (086) la validación.
- `ConfirmWorkOrderCommand(Area, Walls, Batch)` (`ConfirmWorkOrder.cs:12-15`) lleva celdas con su cota (`TargetCell`); la validación extiende los taludes fuera de las celdas pedidas, anillo a anillo hasta el terreno, y los cuenta en la huella (`Batters.cs:9-11`; terraformación, regla 8). `WorkOrderRejections` da los códigos 1-10 y el glosario sus identificadores; `segment_not_excavated` ya está en el glosario (`glosario-de-identificadores.md:235`).
- `RoadPlanEvaluator` (`src/Simulation/Roads/RoadPlanEvaluator.cs`) es el patrón: `Evaluate` llena la `PlanEvaluation` y otro método público (`SurfacesOf`) da lo que arma el comando.

## Reglas que fija esta historia
- **Cada trazo es una zanja y una parte del plano; el plano entero es un solo encargo.** `[PREGUNTA: aplicada la recomendada: como en caminos, el plano acumula trazos; todos van en un `ConfirmWorkOrderCommand` sin lote]`. Cada trazo toma su fondo del terreno de **su** primer punto. Si dos trazos pisan la misma celda, vale la cota más baja.
- **Terreno del primer punto** = la cota de la celda que lo contiene en la captura `[PREGUNTA: aplicada la recomendada: la celda y no una interpolación; es lo que el encargo puede cambiar]`.
- Solo baja: una celda de la banda con el terreno a la cota del fondo o por debajo no entra en el comando (no se rellena).

## Criterios de aceptación
- [x] (`Evaluate_ATrenchAcrossAHollow_LeavesTheHollowOutAndWarnsOfIt`) CA-59c: una zanja de 1 m de profundidad y 2 m de ancho, fondo horizontal, que cruza una vaguada 2 m más baja: las celdas de la vaguada no están en el comando y la parte es Construible con el aviso `segment_not_excavated` (con la superficie sin excavar en m² como parámetro: celdas × área de la celda; el jugador nunca ve casillas, D37); toda celda del comando está en `StrokeBand.Cells` y la huella del encargo tiene celdas fuera de la banda (los taludes, regla 22b). Test antes que la implementación (aserción que falla: las celdas de la vaguada siguen en el comando).
- [x] (`Evaluate_ATrenchDownASlope_HasOneLevelBottomAndStopsWhereTheGroundFallsBelowIt`; dos trazos que se cruzan: `CommandOf_TwoStrokesThatCross_KeepsTheLowerBottomAtTheCrossing`) Fondo único: en una ladera que baja de 120 a 116 m en 40 m, una zanja de 1 m desde lo alto tiene todas sus celdas a 119,00 m; las de más abajo de 119 no se excavan y dan el aviso. (Es la consecuencia de «sin inclinación»: dibujada ladera abajo, la zanja deja de cavarse donde el suelo baja del fondo.)
- [x] (`CommandOf_ABandAt99And100And101WithABottomAt100_ChangesOnlyTheOneAt101`) CA-57 (excavar): en una banda con celdas a 99, 100 y 101 m y fondo 100 m, solo cambia la de 101.
- [x] (`Evaluate_APlanThatDigsNothing_GivesOneNotBuildablePartThatSaysSo`, 5 casos) CA-18 (adaptado a la zanja): un plano sin trazos, con un trazo de menos de dos puntos distintos o con ancho ≤ 0 da una sola parte No construible con `plan_changes_nothing` `[PREGUNTA: aplicada la recomendada: código nuevo; el glosario no tiene fila para «este plano no cambia nada» y la principal la añade]`, nunca una excepción (invariante I1 de `pruebas.md`). Con profundidad positiva el primer punto siempre se excava, así que la zanja normal nunca «no cambia nada».
- [x] (`Evaluate_AFirstPointOffTheMap_IsNotBuildableWithNotOnMap`) Un primer punto fuera del mapa da No construible con `not_on_map`.
- [x] (`CommandOf_Confirmed_GivesAnOrderWithTheFootprintAndWorkOfTheEvaluation`, sobre el estado con el manejador real y no sobre una captura: ver Desviaciones; la partida en modo validación la cubre el test de cruce) Mismos valores al confirmar (ADR-0016 D8): `CommandOf(plan, world)` da el `ConfirmWorkOrderCommand` con las celdas y la cota que se evaluaron; aplicado en una partida de prueba en modo validación, el encargo sale con la misma huella y el mismo trabajo que mostró `Evaluate` sobre la captura de esa partida.
- [x] (`Evaluate_ATrenchOverAnotherOrder_IsNotBuildableWithOverlapsWorkOrder`, `Evaluate_ATrenchUnderABuilding_IsNotBuildableWithBuildingInFootprint`, `IdOf_EachReasonOfAWorkOrder_IsItsIdInTheGlossary` ×10, `IdOf_ACodeThatIsNoReasonOfAWorkOrder_IsNull` ×2) CA-76: una zanja que pisa otro encargo y otra bajo un edificio son No construibles con `overlaps_work_order` y `building_in_footprint` (un caso por test); `WorkOrderRejections.IdOf(ReasonCode)` (nuevo, en `ConfirmWorkOrder.cs`; un código desconocido da `null`) da el identificador del glosario de cada uno de los 10 códigos, con test parametrizado. La clave de texto es de la 088b3.
- [x] (`Evaluate_ATrenchAcrossADryWadi_IsBuildableWithoutAnyNote`, `Evaluate_ATrenchWhoseBatterReachesTheRiver_IsBuildableWithoutAnyNote`) CA-77b y CA-71c: una zanja que cruza una rambla seca y otra cuyo talud llega a la orilla del río son Construibles, sin ningún motivo ni nota por el agua (terraformación, reglas 11 y 14: el evaluador no lee el agua).
- [x] (`Evaluate_ATrench_CostsTheWorkOfItsOrderAndTheEarthItCuts`) Coste en la `PlanEvaluation`: el trabajo del encargo (`Duration` de `WorkOrderEvaluation.Work`) y la tierra por sustrato que corta; dos evaluaciones del mismo plano dan la misma huella (`PlanEvaluation.Fingerprint`).
- [x] (`TrenchFromTheRiverTests.ATrenchDugFromTheLastDryCellOfTheBank_HasVisibleWaterAtItsFarEndWithinADay`, Slow, ~10 min; en verde, sin `Skip`: ver Evidencias) **Test de cruce** (práctica 5 de épica; mide el riesgo (a) del plan): en una partida de prueba con río (la del valle de `SimCli`, semilla 1), una zanja de 2 m de ancho y 20 m de largo trazada **desde la última celda seca de la orilla** hacia fuera, con la profundidad que deja el fondo 0,5 m por debajo de la lámina del río (redondeada hacia arriba al paso de 0,25 m, para que quede al menos 0,5 m por debajo), confirmada con el comando de `CommandOf` y aplicada en modo validación: antes de 1 día de juego `[PREGUNTA: aplicada la recomendada]` su celda más lejana tiene agua visible (`profundidad_visible_min_m`). El test anota en su salida los pasos que tardó y si algún tramo esperó «bajo agua» (un talud que cae en el cauce). `[Trait("Category", "Slow")]` si pasa de 10 s. **Si el agua no entra** (H3 de la previa r684: el fondo 0,5 m bajo la lámina no asegura que entre; un labio de lecho o de talud por encima del fondo, o cortes bajo agua que no se aplican, lo impedirían): el test no se arregla aquí. La sesión de la 087 (a) anota en la ficha, en **Evidencias**, el resultado medido: la cota de la lámina, el fondo, el lecho de la celda de orilla y de las del primer anillo de talud, y qué celdas quedaron sin cortar; (b) deja el test con `[Fact(Skip = "H3 riesgo (a): ver Evidencias de la 087")]` para que la batería siga en verde, y el resto de la historia (evaluador, comando, avisos) se entrega y revisa como siempre; (c) en el informe lo pone en la primera línea de «Pendiente». **La principal**, al leer el informe y antes de repartir 088b2, 088c, 089b o 088d, decide con el usuario: 1.ª opción recomendada: **historia nueva `Lista` (≤ 5 archivos) que abre los cortes bajo agua en H3 (terraformación 018, solo lo mínimo)**, y la 087 se reabre para quitar el `Skip` al integrarla; 2.ª, ajustar el fondo del test respecto al lecho de la celda vecina si el defecto es del test y no del juego (se dice en la ficha con el motivo). La 088c no se integra con su captura de H3 hasta que el test de cruce esté en verde; 088b, 088b3 y 088b2 no esperan (no dependen del agua).

## Archivos
Producción: 2 reales (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (nuevo: `TerraformingPlanEvaluator` con `Evaluate` y `CommandOf`; `TrenchPlan` y `TrenchStroke`, internos, resuelven el plano a celdas; `ISubstrateCatalogueReader` y `SubstrateCatalogue`, el catálogo con que se cobra el corte)
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs (`WorkOrderRejections.IdOf`)
- src/Simulation/World/Terraforming/TerraformingPlan.cs: sin cambios (no hizo falta)
Tests: `tests/Simulation.Tests/World/Terraforming/TerraformingPlanEvaluatorTests.cs` (nuevo), `tests/Simulation.Tests/World/Terraforming/TrenchFromTheRiverTests.cs` (nuevo, el de cruce), y la lista de la prueba de arquitectura (`tests/Simulation.Tests/Architecture/ArchitectureTests.cs`) con los tipos que la vista podrá nombrar y que esta historia abre: `TerraformingPlan`, `TerraformingAction`, `TerraformingForm`, `TerraformingPlanEvaluator`, `ConfirmWorkOrderCommand`, `ITerraformingReader` y `WorkOrderEvaluation`. `TargetCell`, `WorkOrderRejections` y `WallLine` los añaden 088b, 088b3 y 088d con sus usos.

## Fuera de alcance
- Pendiente de fondo (CA-59) y cota escrita en cada vértice: después, por decisión del usuario.
- Rellenar y otras acciones por área: 089a. Muro libre: 088d.
- El aviso `water_connection` («el agua entrará con la apertura», regla 3): `[PREGUNTA: aplicada la recomendada: fuera de H3; es una nota y no cambia lo que se puede confirmar]`.
- Excavar dentro del cauce: las celdas con agua de la banda entran en el encargo, pero sus cortes esperan Bajo agua (terraformación, regla 14; `UnderwaterProcess.cs`) y en H3 no se aplican nunca solos (terraformación 018 fuera de H3). Por eso el test de cruce empieza en la orilla seca. Un encargo así queda abierto: el jugador lo cancela con la historia 088e (H2 de la previa r684); el evaluador no avisa (CA-71c/77b siguen: Construible sin nota).
- «Respetar caminos» con franja excluida (CA-68 a CA-71b): una zanja que pisa un camino queda como la deje la validación de hoy `[PREGUNTA: aplicada la recomendada]`.
- El cálculo incremental y su hash (terraformación 021).

## Deuda
- `comprobar-deuda.ps1`: **TD-462** EXACTA en `ConfirmWorkOrder.cs` (el comando no lleva huella de confirmación; disparador «con vista previa», que esta historia cumple). `[PREGUNTA: aplicada la recomendada: queda en la 021; la revalidación de la herramienta, regla 4, cubre H3]`: el informe de la sesión lo dice y la principal decide. CARPETA en `World/Terraforming/`: TD-459, TD-483, TD-503-505, TD-508-512 (sus disparadores no se cumplen aquí; TD-512 la paga la 088d0).

## Qué cambia en el hash, la huella y el soak
Nada en el estado: el evaluador es puro y el comando ya existe. Hash del día 1 12:00 sin cambio; sin soak. El test de cruce corre una partida en un test; no cambia `SimCli`.

## Dependencias
- Depende de: 086 (plano y lector), 087a (banda).
- Desbloquea: 088b, 088b3, 088d0, 089a, 088d.
- En paralelo con: 088a y 088b0.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerraformingPlanEvaluatorTests" -m:1` con firmas que compilan (`Evaluate` lanza `NotImplementedException`; `CommandOf` es un esbozo que da la banda entera del primer trazo a la cota del fondo, sin filtrar; `IdOf` da `null`):
```
Evaluate_ATrenchAcrossAHollow_LeavesTheHollowOutAndWarnsOfIt
   Assert.DoesNotContain() Failure: Filter matched in collection      <- las celdas de la vaguada siguen en el comando
IdOf_EachReasonOfAWorkOrder_IsItsIdInTheGlossary(code: 1, id: "not_on_map")   Assert.Equal() Failure: Strings differ   (los 10 códigos)
Evaluate_* / CommandOf_* (el resto)   System.NotImplementedException
Con error! - Con error: 26, Superado: 2, Omitido: 0, Total: 28   (pasan los dos de IdOf con un código desconocido: null)
```
El test de cruce (`TrenchFromTheRiverTests`) se escribió en el mismo commit `test` (`2600bda2`). Su primera ejecución, contra el esbozo, llegó al final del día, pero cayó en el informe por un error del propio test (`Order()` sobre `CellIndex`, que no es comparable; arreglado en `514714d0`). No es un rojo por aserción, y no podía serlo: el esbozo de `CommandOf` ya da la banda entera a la cota del fondo y, en una orilla plana, eso basta. Es un test de medida del riesgo (a), no del filtro.

**Verde final**:
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerraformingPlanEvaluatorTests|FullyQualifiedName~PlanEvaluationTests|FullyQualifiedName~ArchitectureTests" -m:1`: `Correctas! - Con error: 0, Superado: 106, Total: 106`.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: `Presentation.Tests` 2297 pasan, 0 fallan; `Simulation.Tests` 9223 pasan, 0 fallan, 1 omitida (ya lo estaba). Build sin warnings.
- Lenta de lo tocado: `TrenchFromTheRiverTests` en verde en 9 min 55 s, sobre `de4f5c58`. Después solo cambió cómo se construye el evaluador (`ca2ad2a9`), no `CommandOf`. `dotnet format --verify-no-changes` sobre los archivos tocados: OK. Premisas (`comprobar-premisas.ps1`): sin hallazgos.

**Medida del test de cruce** (semilla `1`, río de `data/` de hoy, antes de la quinta parte):
- El río se llena en unos 360 pasos (118 342 celdas con agua visible; antes, 4 286 en el paso 30) y se estabiliza ahí.
- La orilla elegida (el agua más honda lejos de los bordes; desde ella, por el eje que antes sale a seco) es la celda 2106943, con lecho a 3,5576 m. La celda de río vecina, 2106942, tiene lecho a 3,5555 m y lámina a 3,6055 m (50 mm de agua). Profundidad pedida: 0,50 m; fondo a 3,0576 m, 0,548 m bajo la lámina.
- **El agua entra:** la celda más lejana (2106953, a 20 m) tiene agua visible en la primera lámina que se mira, 30 pasos después de confirmar. La celda de orilla acaba con 551 mm.
- Los 6 tramos de corte quedan `Finished`, ninguno esperó «bajo agua» y ninguna celda quedó sin cortar. Primer anillo de talud: lechos de 3,5575 a 3,5813 m, con 30 a 51 mm de agua. No hizo falta talud fuera de la banda: 0,5 m en una celda de 2 m cabe en el ángulo del limo.
- **Aviso para la principal:** en esta orilla la «celda seca» está solo 2 mm por encima del río y la llanura de alrededor tiene una película de 30 a 50 mm, justo por debajo de lo visible (`visible_min_depth_m`). El test pasa porque la zanja corta esa película, no porque cruce un labio de orilla de verdad. Con una orilla alta (un escalón de lecho por encima del fondo), lo que la previa r684 temía en H3 sigue sin medir.
- **Con el caudal a una quinta parte** (sin medir; lo aplica la r710): el test no tiene ninguna cifra del río escrita y vuelve a buscar la orilla y la lámina en la partida. Entraría igual mientras la zanja empiece junto a una celda con agua visible y su fondo quede bajo esa lámina, que es lo que el test construye. Lo previsible es que el cauce mojado sea más estrecho y la película de la llanura desaparezca, con lo que la orilla sería más alta y la prueba más exigente. Conviene repasar este test una vez, en lento, al integrar la r710.
- **Medido con el caudal a una quinta parte** (2026-12-23, `main` fusionada, semilla `1`, lento en verde, 1 m 36 s): **el agua entra.** El río se estabiliza en unas 4 288 celdas mojadas (paso 90). La orilla es la celda 2100927, con lecho a 33 466 (unidades de lecho) y la celda de río vecina 2102927 con lecho a 28 530 y lámina a 32 970: **la orilla queda 496 unidades (≈ 0,5 m) sobre la lámina**, un labio real, no la orilla plana de antes. Fondo de la zanja a 25 966, bajo la lámina. La celda lejana (2080927) tiene agua visible **a los 60 pasos** de confirmar. Un tramo (6) quedó `Underwater` y dos celdas sin cortar (2088927, 2090927), que son las del cauce mojado cruzado por la banda, previsto en «Fuera de alcance». Con esto la autorrevisión 5 queda cubierta: el test ya mide un labio de orilla.
- Hallazgo 1 de la previa r715 arreglado: `FirstDry` para en el borde del mapa y devuelve «sin orilla» por ese eje.

**Desviaciones**:
- «Mismos valores al confirmar» se prueba sobre el estado (`WorkOrderValidation` y `ConfirmWorkOrderHandler` reales), no sobre una captura de partida. La captura se monta en `Presentation` (`CaptureBuilder`), y `CaptureReaders` sobre el mismo estado ya tiene sus tests de igualdad (`PlanEvaluationTests`, `CaptureTerraformingReaderTests`). La aplicación en una partida en modo validación la hace el test de cruce.
- El evaluador recibe `ISubstrateCatalogueReader` (nuevo, en su archivo) en vez de las dos listas de la firma inicial: el test de arquitectura que ya existía, `SimulationEvaluators_ReceiveOnlyReadingInterfaces` (ADR-0016 D8), solo deja recibir interfaces de lectura. Es la misma forma que `RoadPlanEvaluator(IRoadRulesReader)`.
- `TerraformingPlan.cs` no se tocó.

**Decisiones propias**:
- `[PREGUNTA: aplicada la recomendada]` Otras acciones u otras formas (`Fill`, `FreeWall`, `Area`) lanzan `NotSupportedException` hasta sus historias (089a, 088d); la herramienta de H3 solo dibuja zanjas (`TrenchPlan.Of`).
- Un trazo que no excava ninguna celda (sin ancho, sin longitud o con profundidad ≤ 0) da su parte `plan_changes_nothing`; un plano sin trazos da una sola parte así (`TrenchPlan.Dig`).
- El primer punto fuera del mapa se comprueba antes de la banda: el trazo da `not_on_map` (el identificador sale de `IdOf(NotOnMap)`).
- El encargo es uno para todo el plano: si la validación lo rechaza, todas las partes que excavan reciben el mismo motivo (`AddPart`).
- Celdas del comando en orden ascendente de índice y sin repetir (`SortedDictionary`).
- Coste: `terraforming_work` en ms, `terraforming_cut:<sustrato>` en cm³ por cada sustrato que no es roca y `terraforming_stone` para la roca. Todo sale de los tramos que da la validación, taludes incluidos. El relleno no se cobra: una zanja no rellena.
- Superficie sin excavar en m²: celdas × (2 m × 2 m); `CellAreaM2` sale de `GridResolve.CellSizeMm`.

**Pendiente del glosario (para la principal)**: falta la fila de `plan_changes_nothing`; `segment_not_excavated` ya la tiene.

## Revisión de código
Fecha: 2026-12-23 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la sesión r709, tras `comprobar-premisas.ps1` sin hallazgos y la batería rápida; la rama necesita además su previa independiente) · Archivos: `TerraformingPlanEvaluator.cs`, `ConfirmWorkOrder.cs`, `TerraformingPlanEvaluatorTests.cs`, `TrenchFromTheRiverTests.cs`, `ArchitectureTests.cs`
1. El evaluador recibía listas y no interfaces de lectura: lo rompía `SimulationEvaluators_ReceiveOnlyReadingInterfaces` (ADR-0016 D8). Consecuencia: test de arquitectura en rojo. Propuesta: arreglado en `ca2ad2a9` (`ISubstrateCatalogueReader`).
2. `IdOf` repetía los números de los códigos. Consecuencia: si se renumera un código, el identificador diverge sin que falle nada salvo su test. Propuesta: arreglado en `f6d25773` (compara con las propiedades).
3. `Fill`, `FreeWall` y `Area` lanzan `NotSupportedException`. Consecuencia: si la vista manda una de esas antes de la 089a, la evaluación del hilo de trabajo lanza, en vez de dar una parte (invariante I1). Propuesta: deuda hasta la 089a (disparador: la herramienta ofrece rellenar o área).
4. La lista de la prueba de arquitectura no tiene `ISubstrateCatalogueReader` ni `SubstrateCatalogue`, y la vista los necesitará para construir el evaluador. Consecuencia: la 088b no compilará la vista sin añadirlos. Propuesta: que los añada la 088b con su uso, como `TargetCell`.
5. El test de cruce elige una orilla casi plana (2 mm sobre el río). Consecuencia: no mide el labio de orilla que temía la previa r684. Propuesta: repasarlo al integrar la r710 (caudal a una quinta parte) y, si la orilla sigue plana, que la principal decida si hace falta un caso con escalón.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin cambio de estado ni de hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
