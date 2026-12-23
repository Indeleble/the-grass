# Historia 087: Evaluador de la zanja: excavar a lo largo de un trazo con ancho y profundidad

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r709-terreno-087
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r709: en curso)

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
- [ ] CA-59c: una zanja de 1 m de profundidad y 2 m de ancho, fondo horizontal, que cruza una vaguada 2 m más baja: las celdas de la vaguada no están en el comando y la parte es Construible con el aviso `segment_not_excavated` (con la superficie sin excavar en m² como parámetro: celdas × área de la celda; el jugador nunca ve casillas, D37); toda celda del comando está en `StrokeBand.Cells` y la huella del encargo tiene celdas fuera de la banda (los taludes, regla 22b). Test antes que la implementación (aserción que falla: las celdas de la vaguada siguen en el comando).
- [ ] Fondo único: en una ladera que baja de 120 a 116 m en 40 m, una zanja de 1 m desde lo alto tiene todas sus celdas a 119,00 m; las de más abajo de 119 no se excavan y dan el aviso. (Es la consecuencia de «sin inclinación»: dibujada ladera abajo, la zanja deja de cavarse donde el suelo baja del fondo.)
- [ ] CA-57 (excavar): en una banda con celdas a 99, 100 y 101 m y fondo 100 m, solo cambia la de 101.
- [ ] CA-18 (adaptado a la zanja): un plano sin trazos, con un trazo de menos de dos puntos distintos o con ancho ≤ 0 da una sola parte No construible con `plan_changes_nothing` `[PREGUNTA: aplicada la recomendada: código nuevo; el glosario no tiene fila para «este plano no cambia nada» y la principal la añade]`, nunca una excepción (invariante I1 de `pruebas.md`). Con profundidad positiva el primer punto siempre se excava, así que la zanja normal nunca «no cambia nada».
- [ ] Un primer punto fuera del mapa da No construible con `not_on_map`.
- [ ] Mismos valores al confirmar (ADR-0016 D8): `CommandOf(plan, world)` da el `ConfirmWorkOrderCommand` con las celdas y la cota que se evaluaron; aplicado en una partida de prueba en modo validación, el encargo sale con la misma huella y el mismo trabajo que mostró `Evaluate` sobre la captura de esa partida.
- [ ] CA-76: una zanja que pisa otro encargo y otra bajo un edificio son No construibles con `overlaps_work_order` y `building_in_footprint` (un caso por test); `WorkOrderRejections.IdOf(ReasonCode)` (nuevo, en `ConfirmWorkOrder.cs`; un código desconocido da `null`) da el identificador del glosario de cada uno de los 10 códigos, con test parametrizado. La clave de texto es de la 088b3.
- [ ] CA-77b y CA-71c: una zanja que cruza una rambla seca y otra cuyo talud llega a la orilla del río son Construibles, sin ningún motivo ni nota por el agua (terraformación, reglas 11 y 14: el evaluador no lee el agua).
- [ ] Coste en la `PlanEvaluation`: el trabajo del encargo (`Duration` de `WorkOrderEvaluation.Work`) y la tierra por sustrato que corta; dos evaluaciones del mismo plano dan la misma huella (`PlanEvaluation.Fingerprint`).
- [ ] **Test de cruce** (práctica 5 de épica; mide el riesgo (a) del plan): en una partida de prueba con río (la del valle de `SimCli`, semilla 1), una zanja de 2 m de ancho y 20 m de largo trazada **desde la última celda seca de la orilla** hacia fuera, con la profundidad que deja el fondo 0,5 m por debajo de la lámina del río (redondeada hacia arriba al paso de 0,25 m, para que quede al menos 0,5 m por debajo), confirmada con el comando de `CommandOf` y aplicada en modo validación: antes de 1 día de juego `[PREGUNTA: aplicada la recomendada]` su celda más lejana tiene agua visible (`profundidad_visible_min_m`). El test anota en su salida los pasos que tardó y si algún tramo esperó «bajo agua» (un talud que cae en el cauce). `[Trait("Category", "Slow")]` si pasa de 10 s. **Si el agua no entra** (H3 de la previa r684: el fondo 0,5 m bajo la lámina no asegura que entre; un labio de lecho o de talud por encima del fondo, o cortes bajo agua que no se aplican, lo impedirían): el test no se arregla aquí. La sesión de la 087 (a) anota en la ficha, en **Evidencias**, el resultado medido: la cota de la lámina, el fondo, el lecho de la celda de orilla y de las del primer anillo de talud, y qué celdas quedaron sin cortar; (b) deja el test con `[Fact(Skip = "H3 riesgo (a): ver Evidencias de la 087")]` para que la batería siga en verde, y el resto de la historia (evaluador, comando, avisos) se entrega y revisa como siempre; (c) en el informe lo pone en la primera línea de «Pendiente». **La principal**, al leer el informe y antes de repartir 088b2, 088c, 089b o 088d, decide con el usuario: 1.ª opción recomendada: **historia nueva `Lista` (≤ 5 archivos) que abre los cortes bajo agua en H3 (terraformación 018, solo lo mínimo)**, y la 087 se reabre para quitar el `Skip` al integrarla; 2.ª, ajustar el fondo del test respecto al lecho de la celda vecina si el defecto es del test y no del juego (se dice en la ficha con el motivo). La 088c no se integra con su captura de H3 hasta que el test de cruce esté en verde; 088b, 088b3 y 088b2 no esperan (no dependen del agua).

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (nuevo: `IPlanEvaluator<TerraformingPlan>`, `Evaluate` y `CommandOf`; rama `Excavate` + `Line`: celdas de `StrokeBand.Cells`, fondo desde `world.Terrain`, filtro «solo baja», validación con `world.Terraforming`)
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs (`WorkOrderRejections.IdOf`)
- src/Simulation/World/Terraforming/TerraformingPlan.cs (solo si hace falta un acceso del plano para resolverlo)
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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin cambio de estado ni de hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
