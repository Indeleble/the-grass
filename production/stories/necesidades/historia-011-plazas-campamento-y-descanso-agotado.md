# Historia 011: Plazas de vivienda, campamento y descanso agotado

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-necesidades-011
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 16 y 18, casos 5 y 6
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-18, CA-24, CA-25, CA-57, CA-58 y CA-95
**Requisitos**: TR-nec-001
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado); ADR-0006 — Tablas propias de entidades (estado: aprobado)
**Resumen del ADR**: la asignación de plazas corre en el paso diario (fase 3) tras aplicar las demoliciones de la fase 1; tablas propias con id creciente.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la asignación es por identificador de colono; nadie pierde una plaza que tiene; un colono sin plaza duerme al raso en el campamento.
- Prohibido: asignación manual por el jugador (regla 25).
- Límite: O(colonos) por día.

## Criterios de aceptación
- [x] CA-24 y CA-25: GIVEN 3 viviendas de 4 plazas y 13 colonos sin plaza WHEN se asignan en el paso diario THEN los 12 primeros tienen plaza por identificador y el 13 queda al raso; al aparecer una vivienda nueva nadie pierde la suya y el 13 recibe una; si se demuele la de los colonos 1 a 4 se aplica primero la demolición (fase 1) y después la asignación.
- [x] CA-95: GIVEN 12 colonos, 5 sin vivienda WHEN se lee «colonos sin plaza» del resumen THEN vale 5 y no cambia con las plazas de trabajo.
- [x] CA-18: GIVEN un colono sin plaza que empieza con descanso 100 a las 06:00 del día 1 WHEN pasan los días THEN vale 76 a las 06:00 del día 7, 16 a las 22:00 del día 6 y a las 21:15 del día 7 entra En carencia.
- [x] (en la pieza `ExhaustedRest`; sin cablear en `ServiceDecision`, ver Desviaciones) CA-57 y CA-58: GIVEN un colono con descanso 0 fuera de `dormir` WHEN pasan los pasos THEN termina el servicio empezado, vuelve a su hogar y duerme; con plaza el descanso vale 15,0 al terminar el paso 72 y sigue durmiendo el 73, retomando su franja en el 74; al raso (7,5 puntos por hora) vale 15,0 al terminar el paso 120.
- [x] Determinismo: la asignación es la misma en cualquier orden de recorrido.
- [x] Rendimiento: O(colonos) por día.

## Notas de implementación
- Las plazas las publica edificios (regla 9 de edificios); aquí se leen por un puerto con doble.
Todo valor nuevo va a `data/` (`needs.jsonc` → `factor_descanso_al_raso`, `umbral_descanso_agotado_forzado`).

## Fuera de alcance
- Historia 014: los efectos del nacimiento y de la muerte sobre las plazas.

## Archivos
- src/Simulation/Settlers/Needs/ShelterAssignment.cs
- src/Simulation/Settlers/Needs/ExhaustedRest.cs
- src/Simulation/Settlers/Needs/IHousingPlaces.cs
- src/Simulation/Settlers/Needs/DaySchedule.cs (TD-292)
- tests/Simulation.Tests/Settlers/Needs/ShelterAssignmentTests.cs
- tests/Simulation.Tests/Settlers/Needs/DayScheduleTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

TD-292 (antes de tocar `DaySchedule.cs`), `dotnet test TheGrass.sln --filter "FullyQualifiedName~SlotAt_InEverySlotOfTheDay"`:
```
SlotAt_InEverySlotOfTheDay_DoesNotAllocate [FAIL]  Assert.Equal() Failure: Expected: 0  Actual: 57600
```
Historia, `dotnet test TheGrass.sln --filter "FullyQualifiedName~ShelterAssignmentTests"`:
```
System.NotImplementedException   (en ShelterAssignment y ExhaustedRest)
Con error!  - Con error: 19, Superado: 0, Total: 19
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 605 (Presentation) y 4.289 (Simulation) pasan, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` limpio.

Tests por criterio (`ShelterAssignmentTests`): CA-24 `Run_ThirteenSettlersAndTwelvePlaces_*`; CA-25 `Run_ANewDwelling_*` y `Run_ADemolishedDwelling_*`; CA-95 `CountShelterless_*`; CA-18 `Run_ASettlerSleepingRough_*`; CA-57 `Override_RestRunOutDuringAService_*`; CA-58 `Override_RestRunOut_SleepsUntil*`; determinismo `Run_InAnyOrder*`; rendimiento `Run_AColonyAlreadyAssigned_DoesNotAllocate`.

**Desviaciones**
- Soak aplazado: no existe SimCli.
- `ServiceDecision` (reclamada por la 009) aún no usa `ExhaustedRest`: hoy corta el servicio empezado y despierta en cuanto el descanso deja de ser 0. En el juego, CA-57 y CA-58 no se cumplen hasta cablearlo.
- La nota «`umbral_descanso_agotado_forzado`» no se usa: la regla 18 manda despertar al superar `umbral_carencia`, que ya está en `data/` (`shortage_threshold` del descanso). `factor_descanso_al_raso` es `shelterless_rest_factor`. Sin claves nuevas.

**Decisiones propias**
- [PREGUNTA: aplicada la recomendada, la vivienda de menor identificador] entre varias con plaza libre.
- [PREGUNTA: aplicada la recomendada, solo por identificador] las familias no se agrupan, aunque el ciclo de vida ya guarda padres y pareja (regla 16: «familias juntas si ciclo-de-vida lo publica»).
- [PREGUNTA: aplicada la recomendada, `HasPlace` sigue siendo cierto hasta el paso diario] entre la demolición (fase 1) y el paso diario (caso 5).

**Ganchos para otras historias**
- 009 o la principal: `ServiceDecision.Run` debe llamar a `ExhaustedRest.Override` en lugar de `IsRestExhausted` (y ajustar `Run_RestExhaustedDuringAService_EndsItAndSleepsAtHome`, que contradice CA-57); `ExhaustedRest.IsResting` es el «no disponible para su puesto» de trabajo. De paso, quitar `ServiceDecision.SlotAt`, que ya duplica `DaySchedule.SlotAt` sin motivo (TD-292).
- Cableado: registrar `ShelterAssignment.Descriptor` con su proceso (`Run` con `SettlerTable.LivingIds`) y ambos como `IHashableState`; `ExhaustedRest` como `IDeathEvents`.
- 014: efectos de la muerte y del nacimiento sobre las plazas (las filas de los fallecidos se quedan; no ocupan plaza porque solo cuentan los vivos).
- Inicio y fin: `IHomeCapacity` (plazas libres del hogar, campamento incluido) sigue sin implementar.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión, sin agentes) · Archivos: ShelterAssignment, ExhaustedRest, IHousingPlaces, DaySchedule y sus tests
Comprobaciones OK · ADR-0002 y ADR-0006: conforme (tablas hijas propias porque el registro de columnas de la ficha está cerrado, como `ServiceDecision`) · Arquitectura limpia · TDD en orden · Godot: N/A.
1. `ExhaustedRest` no está cableada en `ServiceDecision` — Consecuencia: en el juego el colono agotado abandona el servicio y se despierta al primer paso de sueño — Propuesta: arreglar en la 009 o al integrarla.
2. `ExhaustedRest` exige una necesidad de fuente `activity` (`First`), y `ServiceDecision` admite que no haya — Consecuencia: unos datos de mod sin necesidad de sueño fallan al arrancar la partida — Propuesta: deuda (disparador: historia de mods de necesidades).
3. `ShelterAssignment` y `ExhaustedRest` no se importan de un guardado — Consecuencia: ninguna hoy, no hay guardado — Propuesta: deuda (disparador: necesidades 016).

## Dependencias
- Depende de: 002, 006, 008
- Desbloquea: 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
