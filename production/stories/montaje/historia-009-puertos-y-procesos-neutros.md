# Historia 009: Puertos neutros y procesos neutros (`attributes.daily`, `work.assign`)

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r19-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: transversal; `colonos/necesidades`, `colonos/ciclo-de-vida` (aprobadas)
**Requisitos**: TR-ciclo-005
**ADR**: ADR-0029 (aprobado), D5, D7 y D10 historia 9
**Resumen del ADR**: un neutro por puerto, en un solo sitio junto a la raíz, llamado `Absent…`, con un comentario que dice a qué sistema espera; dice «no hay nada», no tiene estado ni lee `data/`. `attributes.daily` se registra como proceso neutro con su identificador real; la misma regla para cualquier arista hacia un sistema sin código. Frío en casa y declive no se montan.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (carpeta `src/Simulation/Session/`, autorizada en ADR-0029 D1)
**APIs de Godot**: Ninguna
**Resuelve**: C6, C3
**Comprobado en el código (2026-12-12)**: puertos con solo dobles de test: `INeedSources`, `IWaterSource`, `IHomeCellSource`, `INeedReservations`, `ISettlerMovement`, `IHousingPlaces`, `IHomeCapacity`, `IHomeColdSource`, `IDeclineAges`, `IClockAndClimatePhase` (ya opcional en `SimulationStep`). `ISubscriberErrorSink` desaparece con 014; `ISettlerAgeSource` es real (007). `src/Simulation/Session/` no existe.

## Criterios de aceptación
- [x] CA-MON009-1: existe un neutro por cada puerto de la tabla de D7 que se monta (`INeedSources`, `IWaterSource`, `IHomeCellSource`, `INeedReservations`, `ISettlerMovement`, `IHousingPlaces`, `IHomeCapacity`): sin candidatas, sin coste, sin agua, ninguna reserva concedida, nadie llega, sin viviendas ni plazas. — `Sources_…, Water_…, Reservations_…, Movement_…, Homes_…`
- [x] CA-MON009-2: ningún neutro implementa `IHashableState` ni recibe contenido de `data/` (test de arquitectura por reflexión sobre los tipos `Absent…`). — `AbsentTypes_HaveNoStateNoHashAndNoInputs`
- [x] CA-MON009-3: procesos neutros `attributes.daily` (cierre del día, sin aristas propias) y `work.assign` (fase 2) que no hacen nada; un `SimulationStep` con ellos, `lifecycle.daily` y `needs.step` se construye sin error. — `Processes_Declare…, Step_WithTheNeutrals…_RunsADay`
- [x] CA-MON009-4: registrar a la vez el neutro y otro proceso con el mismo identificador falla al montar («declared twice»). — `Step_WithANeutralAndAnotherProcessOfItsId_FailsNamingIt`
- [x] CA-MON009-5: `SessionPorts` trae los neutros por defecto y la lista de sistemas ausentes que corresponden (nombres en inglés, orden fijo); sustituir un puerto lo quita de la lista. — `AbsentSystems_…`

## Notas de implementación
- `IHomeColdSource` e `IDeclineAges` no tienen neutro: sus reglas no se montan (decisión del usuario, D7).
- `work.assign` neutro: `[PREGUNTA: aplicada la recomendada]`, por la arista que declara 008a (ADR-0028).

## Fuera de alcance
- Construir el mundo con ellos (010a).

## Archivos
- src/Simulation/Session/AbsentPorts.cs (nuevo)
- src/Simulation/Session/AbsentProcesses.cs (nuevo)
- src/Simulation/Session/SessionPorts.cs (nuevo)
- tests/Simulation.Tests/Session/AbsentPortsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~AbsentPortsTests"` — 12 fallan con `System.NotImplementedException`, 1 pasa (13): `AbsentTypes_HaveNoStateNoHashAndNoInputs`, que las firmas vacías ya cumplen.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation 1119 pasan; Simulation 6733 pasan, 1 omitido, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` OK.

## Decisiones propias y desviaciones
- `[PREGUNTA: aplicada la recomendada]` Nombres de la lista de ausentes, en orden ordinal: `attributes`, `buildings`, `needs_resources_bridge`, `settler_transport`, `storage`, `water`, `work`. `needs_resources_bridge` no está en el glosario de identificadores: `resources` confundiría, porque recursos ya tiene código.
- `attributes` y `work` salen siempre en la lista (ADR-0029: todo neutro aparece en ella); no tienen puerto. Se quitan al registrar el proceso real.
- `buildings` sigue en la lista mientras alguno de sus tres puertos sea neutro.
- El clima no sale: no tiene neutro (no se asigna).
- CA-MON009-3: `lifecycle.daily` y `needs.step` aún no son procesos (007 y 008a); el test los suplanta con el descriptor real del primero y el orden que declara 008a para el segundo.
- `AbsentHomeCellSource` devuelve la celda 0.
- Sin soak (no hay línea base hasta 017).

## Dependencias
- Depende de: ninguna.
- Desbloquea: 010a.
- En paralelo con: 001, 002, 003, 005, 006, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: AbsentPorts.cs, AbsentProcesses.cs, SessionPorts.cs
Automáticas: OK (batería de la historia) · ADR-0029: COMPLIANT · Arquitectura: CLEAN · TDD: OK (test antes que feat)
1. `AbsentHomeCellSource` da la celda 0, que puede ser una celda real — Consecuencia: si el agua real llegara antes que edificios, el agua sobrante se devolvería a esa celda — Propuesta: deuda (disparador: la historia que sustituya `IWaterSource`).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
