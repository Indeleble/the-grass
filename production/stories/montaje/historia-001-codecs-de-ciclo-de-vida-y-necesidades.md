# Historia 001: Códecs de los comandos de ciclo de vida y necesidades

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-MON001-1: GIVEN un valor de cada uno de los cuatro tipos (incluidos los extremos: edad 0, `Ratio` no entero, ids máximos) WHEN se escribe y se lee con su códec THEN se obtiene un valor igual. — `WriteThenRead_CreateFounder|Die|GiveBirth_*` (Lifecycle) y `WriteThenRead_SetWorkday_*` (Needs)
- [x] CA-MON001-2: GIVEN los bytes de un valor THEN son siempre los mismos (vector dorado por tipo, campos en orden fijo). — `Write_*_GivesTheGoldenBytes`
- [x] CA-MON001-3: GIVEN datos corruptos (edad negativa, denominador 0, versión desconocida, lectura cortada) WHEN se leen THEN lanza `InvalidDataException` y nunca otra excepción (TD-314: un constructor que lanza otra cosa rompería la carga). — `Read_*_IsInvalidData`, `Read_DataCutShortAnywhere_IsInvalidData`, `Read_WithAnyByteSpoilt_GivesACommandOrInvalidData`
- [x] CA-MON001-4: GIVEN una `CommandCodecs` con los cuatro códecs añadidos y una cola con sus manejadores y un comando de cada tipo pendiente THEN `CommandQueueState` calcula el hash y se guarda y se carga con el mismo hash. — `QueueState_WithAPendingCommandOfEachType_HashesAndLoadsWithTheSameHash`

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
- tests/Simulation.Tests/Commands/CommandCodecChecks.cs (nuevo: comprobaciones comunes de ida y vuelta, cortes y bytes estropeados; la usa también 002)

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
**Verde final** (lo rellena /dev-story): filtro de la historia 44 de 44. Batería completa: `dotnet build` 0 advertencias, `dotnet format --verify-no-changes` OK, `dotnet test TheGrass.sln` — Presentation 1119/1119; Simulation 6588 pasan, 1 omitido, 2 fallan: `RoadMovementDataTests.Load_MudDryingDays_MustBeWhole` y `BaseData_SubstrateSurfaceFactors_AreNotRepeated`, el rojo del commit de test `4aaba6e4 test(caminos-026)` que trae `main` (otra historia, ajeno a esta).
Commits: test `53fa715a` → feat `49277bee`. Sin refactor.

**Desviaciones**:
- Manifiesto 2026-12-08b sin regenerar con ADR-0029 (lo hace la principal): `[PREGUNTA: aplicada la recomendada: seguir con ADR-0029 D3 y D10 leídos directamente]`.
- Sin soak: no hay línea base hasta 017.

**Decisiones propias**:
- Un `Ratio` solo se acepta en su forma única (denominador positivo y fracción irreducible): `2/4` o `0/2` son datos corruptos, así cada valor tiene una sola codificación (`LifecycleCommandCodecs.ReadRatio`).
- El id de colono 0 se lee como «ninguno» (`default`) y se admite: la forma del comando se comprueba al enviarlo, no al leerlo. Igual con `CauseCode` y los tres enteros de la jornada: cualquier valor pasa el códec.
- El parámetro `version` no se mira: los cuatro tipos están en la versión 1 y `CommandCodecs` rechaza cualquier otra antes de llamar al códec.
- La prueba de CA-4 vive en `LifecycleCommandCodecsTests` con manejadores falsos (aceptan y no hacen nada); `needs.set_workday` se emite desde un mod porque no admite origen Sistema.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: LifecycleCommandCodecs.cs, NeedsCommandCodecs.cs y sus tests
1. La lectura de un `Ratio` del guardado está ahora en tres sitios con validaciones distintas (`LifecycleStateCodec`, `SavedNeedsRules` en `NeedsSavableState` y este códec, el único que exige fracción irreducible) — Consecuencia: un guardado puede aceptar en una sección lo que otra rechaza, y un cambio de formato hay que hacerlo tres veces — Propuesta: deuda (disparador: la próxima historia que lea un `Ratio` del guardado; una pieza común en `Hashing`).

## Dependencias
- Depende de: ninguna.
- Desbloquea: 010a, 015.
- En paralelo con: 002, 003, 005, 006, 009, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
