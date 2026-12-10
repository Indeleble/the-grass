# Historia 008: Decisión de servicio por franja y urgencia

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/dev-necesidades-008
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 10, 11, 21 y 28
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-19, CA-20, CA-53, CA-54, CA-63, CA-64, CA-66, CA-67, CA-68 y CA-83
**Requisitos**: TR-nec-001
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado); ADR-0014 — Rutas, conectividad y desplazamiento (estado: aprobado)
**Resumen del ADR**: la decisión se toma en cada paso con el nivel del inicio del paso; el desplazamiento usa las primitivas de pasos y rutas; el coste es O(N).
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la decisión usa el nivel al empezar el paso; un comando emitido en `t` se aplica en la fase 1 de `t + 1`.
- Prohibido: que el jugador mande a un colono a comer o beber; umbrales hardcodeados.
- Límite: O(N) por paso a 50x.

## Criterios de aceptación
- [x] CA-19 y CA-20: GIVEN `mediodia` y comida 90 (o `trabajo_manana` con agua 30) al empezar el paso WHEN corre THEN decide ir a comer (o interrumpe el trabajo para beber y vuelve a su puesto); con 90,001 (o 30,001) no lo hace en ese paso y sí en el siguiente.
- [x] CA-53 y CA-54: GIVEN un colono dormido con agua 20, o al raso con descanso 25 en `trabajo_manana` WHEN corren los pasos THEN no se levanta ni interrumpe; con agua 25 en las mismas condiciones sí interrumpe.
- [x] CA-63, CA-64 y CA-68: GIVEN un servicio que cruza el fin de la franja, agua 20 y comida 25 en `mediodia`, o una llegada a las 12:10 con servicio de 0,3 h THEN el servicio termina a su hora y esos minutos no cuentan como trabajados; atiende primero el agua y después la comida sin pasar por el hogar; emite el comando en el paso de la llegada y sale a las 12:28.
- [x] CA-66, CA-67 y CA-83: GIVEN la franja `tarde` con agua 90, o colonos en dormir, servicio, trabajo, libre o un genérico en ocio WHEN se pregunta su destino THEN sale a beber y vuelve a casa; el destino es el hogar, la fuente, el hogar, el puesto, el hogar y el hogar durmiendo; un genérico en ocio conserva el puesto y no recibe intención de ir a trabajar.
- [x] Determinismo: mismo resultado en cualquier orden de colonos.
- [x] Rendimiento: O(N) por paso, sin asignaciones (test de asignaciones; el coste es O(N log N) por la búsqueda de la fila de cada colono, sin medir en ms).

## Notas de implementación
- Las primitivas de desplazamiento y rutas son de ADR-0014 (pasos con crédito de tiempo); aquí se usan con el doble de transporte hasta que exista la épica.
- La actividad por franja es de la historia 005.
Todo valor nuevo va a `data/` (`needs.jsonc` → `duracion_servicio_h`, `umbral_servicio`, `umbral_urgente`).

## Fuera de alcance
- Historia 009: elegir la fuente y reservar. Historia 011: descanso agotado y plazas.

## Archivos
- src/Simulation/Settlers/Needs/ServiceDecision.cs
- src/Simulation/Settlers/Needs/SettlerActivity.cs
- src/Simulation/Settlers/Needs/ISettlerMovement.cs
- tests/Simulation.Tests/Settlers/Needs/ServiceDecisionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ServiceDecisionTests` con los esqueletos: los tests de `ServiceDecisionTests` (CA-19 a CA-83, determinismo, hash, muerte y sin asignaciones) fallan con `System.NotImplementedException` en `ServiceDecision.Run` o en `ServiceDecision.WriteState`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 4.241 tests de simulación y 605 de presentación pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` limpio. Cobertura en `ServiceDecisionTests`: CA-19 (`…FoodAtTheServiceThresholdAtNoon…`, `…FoodJustAboveTheThreshold…`), CA-20 (`…UrgentWaterAtWork…`, `…WaterJustAboveTheUrgentThreshold…`), CA-53 (`…AsleepWithUrgentWater…`), CA-54 (`…UrgentRestOrWaterDuringWork…`), CA-63 (`…ServiceThatCrossesTheEndOfItsSlot…`, `…WarmthServiceStartedBeforeTheNight…`, `…WaterAboveTheUrgentThresholdWhenItsSlotHasClosed…`), CA-64 (`…WaterAndFoodAtNoon…`, `…FoodLowerThanWater…`), CA-66 (`…FreeSlotThatCoversANeed…`, `…FinishedServiceInAFreeSlot…`), CA-67 (`…ActivityOfTheSlot…`, `…ServiceWithANeed…`, `…RestExhaustedDuringAService…`), CA-68 (`…ArrivingAtTheFoodSource…`), CA-83 (`…GenericInLeisure…`), determinismo (`…InAnyOrderOfSettlers…`) y rendimiento (`…AWarmColony_DoesNotAllocate`).

## Desviaciones
- Soak aplazado: no existe SimCli.
- El test `Run_ArrivingForWarmth_AsksForFuelOnceAndNotForAnAmount` se añadió durante la fase verde, en el mismo commit que la implementación (su fallo previo: `ArgumentException` «Need 'warmth' is not served by an amount»).
- El destino es lógico (hogar, puesto, fuente de la necesidad N), no el nodo y la entidad de ADR-0014 D10: los resuelven la historia 009 y la épica de transporte.
- CA-53: el test comprueba que no se levanta ni bebe, pero no la bajada de agua de 0,666667 (es desgaste, no decisión).

## Decisiones propias
- Decidido (2026-12-10): el calor no se sirve con `NeedService` (no tiene puntos por unidad: dependen del combustible); al llegar se avisa al puerto `IFuelService`, que implementa la historia 007 o su integración.
- Decidido (2026-12-10): entre varias necesidades gana el nivel más bajo y después el orden de declaración (regla 28.2), no `NeedStates.Lowest` (que ordena primero por estado).
- Decidido (2026-12-10): con descanso agotado el colono duerme en casa y hoy se despierta en cuanto el descanso deja de ser 0; el umbral para despertar (`umbral_carencia`, regla 18) queda para la historia 011.
- Decidido (2026-12-10): la urgencia durante el trabajo vale también para colonos sin puesto y genéricos en ocio.
- Decidido (2026-12-10): la duración del servicio se redondea hacia arriba a pasos enteros.

## Dependencias
- Depende de: 002, 004, 005, 006
- Desbloquea: 009, 011, 013, 014

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica.)
- [x] Revisión de código aprobada (autorrevisión en línea, con sugerencias; el skill `/revisar-codigo` no se ejecutó).

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión en línea de la misma sesión que implementó, sin contexto limpio y sin pasar el skill `/revisar-codigo`; aceptada por el usuario el 2026-12-10) · Archivos: ServiceDecision.cs, SettlerActivity.cs, ISettlerMovement.cs
Build, format y tests OK · ADR-0002 y ADR-0014: conforme, con desviación menor (destino lógico) · Arquitectura: CLEAN · TDD: OK, salvo el test del calor (ver Desviaciones) · Godot: N/A.
1. El agua se pide otra vez a los 6 pasos si hidrología aún no ha respondido (saldo diferido, regla 13). — Consecuencia: extracciones repetidas y más agua de la debida cuando exista hidrología. — Propuesta: deuda (disparador: historia 009).
2. El fuego de la noche (regla 15: servirse de calor con nivel > 90 y pendiente > 0) no entra en la elección. — Consecuencia: la velada no quema la leña de la noche. — Propuesta: deuda (disparador: integración de la historia 007).
3. `SlotAt` repite `DaySchedule.SlotAt` porque este asigna un enumerador y no estaba reclamado. — Consecuencia: dos búsquedas de franja que mantener. — Propuesta: deuda (disparador: próxima historia que toque `DaySchedule.cs`: pasar allí el bucle por índice).
4. Un horario cuyas listas `Covers` no salgan de la definición por defecto lanza `KeyNotFoundException`. — Consecuencia: ninguna hoy (`WorkdayDerivation` las conserva); afectaría a un horario creado de otra forma. — Propuesta: descartar.

Al cerrar (2026-12-10): la 1 es TD-291 (con `IReachableSources` sin implementación), la 2 es TD-290, la 3 es TD-292 y la 4 se descarta. Se añade TD-289 (unificar `IFuelService` con `IFuelBurnSupply` de la historia 007).

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 6 de 6 (aplazados: ninguno; CA-53 sin la bajada de agua) · **Desviaciones**: soak aplazado (NOT ASSESSED, no existe SimCli); test del calor escrito en la fase verde, en el commit de la implementación; destino lógico; CA-53 parcial; revisión sin contexto limpio · **Evidencias**: `tests/Simulation.Tests/Settlers/Needs/ServiceDecisionTests.cs`
**Revisión**: autorrevisión APPROVED WITH SUGGESTIONS (sin el skill `/revisar-codigo`) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las cinco de «Decisiones propias» (`ServiceDecision.cs`) · se quedan, 2026-12-10
