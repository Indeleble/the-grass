# Historia 009: Puertos neutros y procesos neutros (`attributes.daily`, `work.assign`)

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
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
- [ ] CA-MON009-1: existe un neutro por cada puerto de la tabla de D7 que se monta (`INeedSources`, `IWaterSource`, `IHomeCellSource`, `INeedReservations`, `ISettlerMovement`, `IHousingPlaces`, `IHomeCapacity`): sin candidatas, sin coste, sin agua, ninguna reserva concedida, nadie llega, sin viviendas ni plazas.
- [ ] CA-MON009-2: ningún neutro implementa `IHashableState` ni recibe contenido de `data/` (test de arquitectura por reflexión sobre los tipos `Absent…`).
- [ ] CA-MON009-3: procesos neutros `attributes.daily` (cierre del día, sin aristas propias) y `work.assign` (fase 2) que no hacen nada; un `SimulationStep` con ellos, `lifecycle.daily` y `needs.step` se construye sin error.
- [ ] CA-MON009-4: registrar a la vez el neutro y otro proceso con el mismo identificador falla al montar («declared twice»).
- [ ] CA-MON009-5: `SessionPorts` trae los neutros por defecto y la lista de sistemas ausentes que corresponden (nombres en inglés, orden fijo); sustituir un puerto lo quita de la lista.

## Notas de implementación
- `IHomeColdSource` e `IDeclineAges` no tienen neutro: sus reglas no se montan (decisión del usuario, D7).
- `work.assign` neutro: `[PREGUNTA: aplicada la recomendada]`, por la arista que declara 008a (ADR-0028).

## Fuera de alcance
- Construir el mundo con ellos (010a).

## Archivos
- src/Simulation/Session/AbsentPorts.cs (nuevo)
- src/Simulation/Session/AbsentProcesses.cs (nuevo)
- src/Simulation/Session/SessionPorts.cs (nuevo)
- tests/Simulation.Tests/Session/AbsentPortsTests.cs (nuevo; carpeta nueva de tests, autorizada con la de `src`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~AbsentPortsTests"` — 12 fallan con `System.NotImplementedException`, 1 pasa (13): `AbsentTypes_HaveNoStateNoHashAndNoInputs`, que las firmas vacías ya cumplen.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: 010a.
- En paralelo con: 001, 002, 003, 005, 006, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
