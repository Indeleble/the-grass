# Historia 006: Petición, fases, progreso y cancelación

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), «Estados y transiciones»
**Pruebas**: `pruebas.md` de generación, CA-15b, CA-16, CA-18a, CA-18b, CA-18c y el caso de la semilla larga
**Requisitos**: TR-mapa-004, TR-mapa-003
**ADR**: ADR-0009 D12 e Interfaces (aprobado); ADR-0005 (aprobado)
**Resumen del ADR**: llamada síncrona sin estado compartido, con progreso por fase y cancelación sin estado parcial.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: función pura de (semilla, tamaño, datos).
- Prohibido: `Random`, `DateTime`, estado estático.
- Límite: hueco de cancelación ≤ 500 ms.

## Criterios de aceptación
- [x] CA-18a: las fases se recorren en orden, sin saltos. CA-18c: cancelar en Relieve da Cancelado sin datos. — `Run_UntilTheEnd_GoesThroughEveryPhaseInOrder`, `Run_CancelledDuringRelief_IsCancelledWithoutData`
- [x] CA-18b: generar sobre un valle en Listo se rechaza. — `Run_OverAReadyValley_IsRejectedAndTheValleyDoesNotChange`
- [x] CA-16: 3999, 4001, 0 y 8000 m se rechazan. — `Generate_ASizeTheMvpDoesNotOffer_IsRejected`
- [x] CA-15b y semilla larga: textos distintos dan semillas de 64 bits distintas; más de 64 caracteres no se recorta. — `Generate_DifferentTexts_GiveDifferentSeeds`, `Generate_ASeedLongerThan64Characters_IsNotCutShort`

## Notas de implementación
- Las fases entran como pasos inyectados, vacíos en esta historia; cada historia siguiente aporta el suyo.
- «Asentando agua» es un paso de hidrología (historia 021).

## Fuera de alcance
- El contenido de las fases.

## Archivos
- src/Simulation/MapGeneration/MapGenerationRequest.cs
- src/Simulation/MapGeneration/MapGenerationPhase.cs
- src/Simulation/MapGeneration/IMapGenerator.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- src/Simulation/MapGeneration/MapGenerationStep.cs
- src/Simulation/MapGeneration/ValleyGeneration.cs
- tests/Simulation.Tests/MapGeneration/MapGeneratorPhaseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/MapGeneration/`, antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~MapGeneratorPhaseTests` → «Con error: 17, Superado: 0, Total: 17». Cada uno falla con `System.NotImplementedException` en `MapGenerator..ctor`, por ejemplo `Run_UntilTheEnd_GoesThroughEveryPhaseInOrder`, `Run_CancelledDuringRelief_IsCancelledWithoutData` y `Generate_ASizeTheMvpDoesNotOffer_IsRejected`.
**Verde final** (lo rellena /dev-story): `dotnet test --filter "FullyQualifiedName~MapGenerat|FullyQualifiedName~Architecture"` → 795 pasan, 0 fallan; `dotnet format --verify-no-changes` y build sin warnings. La suite entera se pasa al final de la sesión (ver la historia 008). Línea base antes de tocar nada: 5324 pasan y falla `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` por tiempo (31,9 s, con otras sesiones compilando en la misma máquina).

## Desviaciones y decisiones
- La petición lleva el tamaño en metros (`MapSizeM`), no en celdas como el borrador de interfaces de ADR-0009: CA-16 rechaza 3999 m, que no es un número entero de celdas de 2 m. [PREGUNTA: aplicada la recomendada]
- Archivos de más sobre la lista: `ValleyGeneration.cs` (el estado de una creación, para CA-18b y CA-18c; el generador sigue sin estado) y `MapGenerationStep.cs` (paso y borrador del valle). Son 6 de 6.
- Cancelar lanza `OperationCanceledException` y deja la creación en `Cancelled`. [PREGUNTA: aplicada la recomendada]
- Una semilla vacía se rechaza (especificación, «Casos límite»: la simulación no la admite).
- El progreso cuenta pasos por fase; los «pesos fijos por fase» de ADR-0009 D12 quedan para quien pinte la barra. [PREGUNTA: aplicada la recomendada]
- `/soak-test` aplazado (no existe SimCli).

## Revisión de código
Fecha: 2026-12-11 · Autorrevisión (misma sesión) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/MapGeneration/*`, `MapGeneratorPhaseTests.cs`
1. El constructor de `MapGenerator` es interno y no hay fábrica pública con los pasos reales — Consecuencia: `Game` y SimCli no pueden crear el generador — Propuesta: deuda (disparador: primera historia que genere un mapa fuera de los tests, 020 o 022).
2. El progreso no incluye la fracción dentro de un paso ni los pesos por fase de ADR-0009 D12 — Consecuencia: la barra avanzará a saltos — Propuesta: deuda (disparador: historia de interfaz de «partida nueva»).

## Dependencias
- Depende de: historia 002
- Desbloquea: historias 007 a 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli); ver «Desviaciones y decisiones» · **Evidencias**: `MapGeneratorPhaseTests`; test `41c45716` antes que feat `a5405da5`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-349, TD-350

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
