# Historia 001: Códecs de los comandos de ciclo de vida y necesidades

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r13-codecs
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` y `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobadas)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0029 (aprobado), D3 punto 3 y D10 historia 1; ADR-0003 (aprobado), D11
**Resumen del ADR**: cada tipo de comando con manejador tiene un códec escrito a mano; la raíz fallará al montar si falta (ADR-0029 D3).
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0003 (nota 2026-12-08)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: C2 (parte de colonos), TD-314
**Comprobado en el código (2026-12-12)**: `ICommandCodec<TCommand>` y `CommandCodecs` existen (`src/Simulation/Commands/ICommandCodec.cs`); no hay ninguna implementación en `src`. Los cuatro tipos: `CreateFounderCommand` (`Ratio AgeYears`, constructor que lanza `ArgumentOutOfRangeException` con edad negativa), `DieCommand(SettlerId, int CauseCode)`, `GiveBirthCommand(SettlerId, SettlerId, Ratio)` y `SetWorkdayCommand(int BuildingId, int StartSecond, int EndSecond)`.

## Criterios de aceptación
- [ ] CA-MON001-1: GIVEN un valor de cada uno de los cuatro tipos (incluidos los extremos: edad 0, `Ratio` no entero, ids máximos) WHEN se escribe y se lee con su códec THEN se obtiene un valor igual.
- [ ] CA-MON001-2: GIVEN los bytes de un valor THEN son siempre los mismos (vector dorado por tipo, campos en orden fijo).
- [ ] CA-MON001-3: GIVEN datos corruptos (edad negativa, denominador 0, versión desconocida, lectura cortada) WHEN se leen THEN lanza `InvalidDataException` y nunca otra excepción (TD-314: un constructor que lanza otra cosa rompería la carga).
- [ ] CA-MON001-4: GIVEN una `CommandCodecs` con los cuatro códecs añadidos y una cola con sus manejadores y un comando de cada tipo pendiente THEN `CommandQueueState` calcula el hash y se guarda y se carga con el mismo hash.

## Notas de implementación
- Un archivo de códecs por sistema, junto a sus comandos. El `Ratio` se escribe como numerador y denominador normalizados.
- `[PREGUNTA: aplicada la recomendada: los códecs se exponen con un método estático por sistema (p. ej. `LifecycleCommandCodecs.AddTo(CommandCodecs)`) para que la raíz los añada con una línea]`.

## Fuera de alcance
- Registrar los códecs en la raíz (010a). Códecs de recursos (002).

## Archivos
- src/Simulation/Settlers/Lifecycle/LifecycleCommandCodecs.cs (nuevo)
- src/Simulation/Settlers/Needs/NeedsCommandCodecs.cs (nuevo)
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleCommandCodecsTests.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsCommandCodecsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~LifecycleCommandCodecsTests|FullyQualifiedName~NeedsCommandCodecsTests"` — 44 de 44 con error, todos por la firma vacía de `AddTo`:
```
Con error ...LifecycleCommandCodecsTests.WriteThenRead_CreateFounder_GivesAnEqualCommand(numerator: 5, denominator: 2)
Con error ...LifecycleCommandCodecsTests.QueueState_WithAPendingCommandOfEachType_HashesAndLoadsWithTheSameHash
Con error ...NeedsCommandCodecsTests.Write_SetWorkday_GivesTheGoldenBytes
  System.NotImplementedException : The method or operation is not implemented.   (×44)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: 010a, 015.
- En paralelo con: 002, 003, 005, 006, 009, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
