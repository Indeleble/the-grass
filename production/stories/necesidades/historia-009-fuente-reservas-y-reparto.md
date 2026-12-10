# Historia 009: Elección de fuente, reservas y reparto

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha (2026-12-10; APPROVED WITH SUGGESTIONS en autorrevisión, sin `/revisar-codigo`; sin soak: no existe SimCli; rendimiento parcial)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/dev-necesidades-009
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 12, 28.5 y 29, casos 1, 3 y 7
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-22, CA-23, CA-55, CA-69, CA-70, CA-71, CA-80 y CA-82
**Requisitos**: TR-nec-003
**ADR**: ADR-0014 — Rutas, conectividad y desplazamiento (estado: aprobado); ADR-0015 — Índices espaciales y reservas (estado: aprobado); ADR-0028 — Asignación con rutas (estado: aprobado)
**Resumen del ADR**: la fuente más cercana sale de un índice espacial por recurso; las reservas se fijan en el paso de decisión y se aplican en la fase 1 siguiente; cuando muchos piden lo mismo, el reparto es por nivel y después por identificador.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la reserva fija la cantidad en el paso de decisión; si no hay existencias, el colono espera sin comandos hasta que cambien las existencias o la franja.
- Prohibido: reintentos sin fin; reservar en almacenamientos sin camino.
- Límite: coste de elegir fuente acotado por el índice (no O(N × fuentes)).

## Criterios de aceptación
- [x] CA-22 y CA-23: GIVEN dos colonos (comida 50 y 20) y 1,5 kg libres que piden a la vez WHEN se aplican las reservas THEN el de nivel más bajo reserva 1 kg y el otro 0,5 kg; con el mismo nivel y 1 kg libre gana el de menor identificador y el otro espera; entre dos almacenamientos a igual coste, el de menor identificador, y con coste distinto, el menor.
- [x] CA-55: GIVEN dos celdas de agua visible, una Inundada y otra Con agua, a distinto coste, y una Seca WHEN elige beber THEN descarta la seca y toma la de menor coste.
- [x] CA-69, CA-70 y CA-71: GIVEN un colono que decide comer en `t` con 3 kg libres WHEN corren `t` y `t + 1` THEN las libres no cambian en `t` y bajan 1 kg en la fase 1 de `t + 1`; si muere o aborta, la reserva se libera sin consumir; con 0 kg durante 100 pasos no hay comandos ni movimiento, y al entrar 1 kg el colono decide en ese paso y la reserva se aplica en el siguiente.
- [x] CA-80 y CA-82: GIVEN un almacenamiento con límite 0 o en retirada WHEN un colono quema leña THEN reserva en ambos; y GIVEN la franja `mediodia` y un colono con puesto en una zona con edificio de trabajadores THEN va al edificio más cercano a su puesto, la comida sale de la fuente más cercana a ese edificio y vuelve; un colono sin puesto elige la fuente más cercana a él.
- [x] Determinismo: el orden de emisión de reservas es por nivel y después por identificador.
- [ ] **(Parcial)** Rendimiento: la elección de fuente cumple el presupuesto de ADR-0014/0015 con 500 colonos. (Solo verificado que el coste está acotado con 500 colonos: consultas acotadas por los candidatos, y ni consultas ni asignaciones de memoria con la reserva en mano. Sin medida en ms: no hay SimCli ni coste de camino real.)

## Notas de implementación
- Las reservas usan el mecanismo de recursos y almacenamiento de ADR-0015; hasta que existan sus épicas se usan dobles.
Todo valor nuevo va a `data/` (`needs.jsonc` → radio de búsqueda de fuente si lo hay).

## Fuera de alcance
- Historia 010: la extracción de agua. Historia 006: la cantidad del servicio.

## Archivos
Código (5 de 6):
- src/Simulation/Settlers/Needs/SourceSelection.cs (nuevo)
- src/Simulation/Settlers/Needs/ReservationPlanner.cs (nuevo)
- src/Simulation/Settlers/Needs/INeedSources.cs (nuevo)
- src/Simulation/Settlers/Needs/ServiceDecision.cs
- src/Content/NeedsRules.cs

Tests:
- tests/Simulation.Tests/Settlers/Needs/SourceSelectionTests.cs (nuevo)
- tests/Simulation.Tests/Settlers/Needs/ServiceDecisionTests.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsDefinitionTests.cs

Sin cambios en `data/`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (`dotnet test TheGrass.sln --filter ...`, un ciclo por punto; el test va siempre en un commit anterior):

| Ciclo | Commit del test | Fallo |
|---|---|---|
| TD-289, TD-294 | 37fef29b | `Run_ArrivingForWarmth_...` y `Run_AWarmthServiceStartedBeforeTheNight_...`: `NotImplementedException` (2 fallan, 35 pasan) |
| TD-290 | d648ec0d | `Run_WarmthFullWithANightPending_...(20, "33.6")`: `Expected: Source 3, Actual: Home`; `Run_ArrivingForTheNightFire_...`: sin quema (2 fallan, 39 pasan) |
| Historia | aa3d5555 | `SourceSelectionTests`: `NotImplementedException` en `SourceSelection.HasReachableSource` |
| TD-291 | f279654a | `Claim_WaterNotYetAnswered_...` y `WriteState_AnAnswerOfWaterStillPending_...`: `NotImplementedException` en `WaterAnswered` (2 fallan, 23 pasan) |
| TD-281 | c72b7a12 | `Load_ASourceServedByAmountWithoutPointsNorCap_...`: `No exception was thrown` (agua y comida) |
| Autorrevisión | 14fc7997 | `Claim_TheNightFireIsNoLongerOwedOnArrival_...`: libres `1243/1250` en vez de `1` (leña retenida) |

**Verde final**: `dotnet test TheGrass.sln`: 4301 (Simulation) + 605 (Presentation) pasan, 0 fallan; las pruebas de rendimiento siguen omitidas como antes. Build sin warnings y `dotnet format --verify-no-changes` limpio.

| Criterio | Test (`SourceSelectionTests`) |
|---|---|
| CA-22 | `Reservations_ScarceFood_...`, `Reservations_ATieOfLevels_...` |
| CA-23 | `Claim_TwoStorages_...`, `Claim_AStorageWithNoPath_...` |
| CA-55 | `Claim_Water_...`, `Claim_TheWaterDriesOnTheWay_...` |
| CA-69 | `Reservations_AreAppliedInTheStepAfterTheDecision` |
| CA-70 | `SettlerDied_WithAReservationOnTheWay_...`, `Abandon_RestExhaustedBeforeArriving_...` |
| CA-71 | `Claim_NoStockForAHundredSteps_...` |
| CA-80 | `Claim_Firewood_...` |
| CA-82 | `Claim_TheMealOfTheWorkday_...`, `Claim_OutsideTheMealOfTheWorkday_...` |
| Determinismo | `Reservations_InAnyOrderOfSettlers_...`, `WriteState_ADifferentChoice_...` |
| Coste | `Claim_FiveHundredSettlers_...` |

## Desviaciones
- Soak aplazado: no existe SimCli (respuesta del usuario).
- Existencias, almacenamientos, agua, zonas y coste de camino son puertos (`INeedSources`, `INeedReservations`) con dobles: las épicas de almacenamiento y transporte no existen.
- ADR-0028 D5: el coste de camino se consulta de forma síncrona. No están las rondas con cota inferior ni el estado «eligiendo fuente», que dependen del puerto de coste real.
- No hay radio de búsqueda en `data/`: ni la especificación ni los ADR definen uno.

## Decisiones propias
- Decidido (2026-12-10): el combustible es la única fuente sin `points_per_unit` y se reconoce por la etiqueta `fuel` (constante comentada en `NeedsRules`); cualquier otra fuente de agua o de recurso sin puntos falla al cargar.
- Decidido (2026-12-10): comida de la jornada: si no hay edificio de trabajadores, o desde él no se llega a ninguna comida, se toma la fuente más cercana al colono.
- Decidido (2026-12-10): si al llegar al fuego ya no se debe calor (la franja acabó), la reserva se libera y no se quema.
- El colono que se queda sin existencias frente a otro de más prioridad sale hacia la fuente durante un paso y vuelve a elegir al siguiente (ADR-0028 D5).
- `IReachableSources` crece (`Claim`, `CanServe`, `SiteOf`, `Served`, `Abandon`) y pasa a `INeedSources.cs`; `IFuelService` desaparece (TD-289).
- `SettlerDay.Night` (`NightFire` del horario del colono y su pendiente): quien ejecuta a los colonos lo calcula al empezar la franja y lo guarda.

## Para cablear (sin historia todavía)
El proceso de necesidades que lo conecte es el mismo de TD-285 (`DeprivationDeath`) y TD-232 (cableado del paso diario), con disparador en bucle-y-hash 009.
- `SourceSelection.SendReservations()` una vez por paso, tras todos los `ServiceDecision.Run`.
- Suscribir `SourceSelection.SettlerDied` además de `ServiceDecision.SettlerDied`, y añadir sus dos secciones al hash y al guardado. `DieHandler` admite hoy un solo suscriptor (TD-287).
- El adaptador de hidrología llama a `WaterAnswered` siempre, también con 0.
- Los adaptadores de `IServiceSupply` e `IFuelBurnSupply` consumen la reserva del colono (lo reservado, no lo pedido).
- Transporte resuelve `Destination.Source` con `PlaceOf` (si trae `MealPlace`, va al edificio).
- El umbral para despertar con el descanso agotado es de la historia 011: no se ha tocado.

## Deuda de entrada
| Entrada | Estado |
|---|---|
| TD-289, TD-290, TD-291, TD-294, TD-281 | Resueltas |
| TD-282 | **Sigue abierta**: el reparto con `RationalAccumulator` va en el adaptador de `IServiceSupply`, que no existe. Disparador: la historia de comandos de recursos que escriba ese adaptador |

Deuda nueva:
| Entrada | Qué | Disparador |
|---|---|---|
| TD-297 | Si se corta el camino a un almacenamiento ya reservado, nadie libera la reserva | La historia que integre transporte y rutas |
| TD-298 | Faltan las rondas de coste de ADR-0028 D5 (consulta síncrona) | La épica de rutas o la integración con hidrología |
| TD-299 | `ServiceDecision.cs` tiene 311 líneas | Próximo cambio del archivo (necesidades 011) |

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión en línea de la sesión que implementó, sin contexto limpio, sin `/revisar-codigo` y sin subagentes) · Archivos: SourceSelection, ReservationPlanner, INeedSources, ServiceDecision, NeedsRules
Build, formato y tests en verde. Arquitectura limpia (sin Godot, diccionarios solo consultados, sin números de diseño). TDD correcto. Manifiesto 2026-12-08b vigente. ADR: deriva en ADR-0028 D5 (sugerencia 2). Godot: N/A.
1. Si se corta el camino a un almacenamiento ya reservado, `HasReachableSource` sigue dando verdadero — Consecuencia: el colono camina sin llegar y la reserva queda retenida — Propuesta: deuda (disparador: la historia que integre transporte y rutas).
2. Faltan las rondas de coste de ADR-0028 D5 — Consecuencia: con el puerto de coste real, una respuesta pendiente no tiene cómo expresarse — Propuesta: deuda (disparador: el adaptador de `IPathCost`).
3. `ServiceDecision.cs` pasa de las 300 líneas orientativas (311) — Consecuencia: ninguna hoy — Propuesta: deuda (disparador: la próxima historia que le añada una regla).
4. Al elegir, los candidatos se recorren dos veces (`HasReachableSource` y `Claim`) — Consecuencia: ninguna medida — Propuesta: descartar hasta que lo señale el soak.

## Dependencias
- Depende de: 006, 007, 008; recursos-y-materiales y entidades (épicas)
- Desbloquea: 010, 013, 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Al cierre, 2026-12-10: 4301 + 605 pasan.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli; desviación aceptada por el usuario.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica: no cambia lo visible.)
- [ ] /revisar-codigo aprobado. (No se pasó el skill: autorrevisión en línea de la misma sesión que implementó, sin contexto limpio. El usuario acepta el cierre con APPROVED WITH SUGGESTIONS el 2026-12-10.)
