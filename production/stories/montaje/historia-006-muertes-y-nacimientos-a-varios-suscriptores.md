# Historia 006: Muertes y nacimientos hacia varios suscriptores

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
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (aprobada), muerte y nacimiento
**Requisitos**: TR-ciclo-005
**ADR**: ADR-0029 (aprobado), D3 punto 5, D4 (último punto) y D10 historia 6
**Resumen del ADR**: muertes y nacimientos se reparten a todos sus suscriptores en orden fijo (ordinal del identificador del sistema suscrito), para que recursos pueda soltar las reservas de quien muere.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: A5; TD-287
**Comprobado en el código (2026-12-12)**: `DieHandler(SettlerTable, Calendar, IDeathEvents)` (`DieHandler.cs:25`) y `GiveBirthHandler(SettlerTable, SettlerTraitsRoller, IBirthSubscribers)` (`GiveBirthHandler.cs:18`) admiten uno solo. `IDeathEvents` e `IBirthSubscribers` no exponen identificador de sistema. Dentro de necesidades, `NeedsLifecycleEvents` ya reparte a sus piezas (necesidades 014).

## Criterios de aceptación
- [ ] CA-MON006-1: GIVEN tres suscriptores de muerte registrados en cualquier orden WHEN se aplica `lifecycle.die` THEN los tres reciben la muerte una vez, en orden ordinal de su identificador de sistema, con la ficha ya `Deceased`.
- [ ] CA-MON006-2: lo mismo para los nacimientos con `lifecycle.give_birth`, con la ficha del hijo ya escrita.
- [ ] CA-MON006-3: registrar dos suscriptores con el mismo identificador lanza al construir, nombrando el identificador.
- [ ] CA-MON006-4: con cero suscriptores, morir y nacer funcionan igual que hoy (tests actuales en verde).
- [ ] Determinismo: el hash tras una muerte no depende del orden de registro.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: una lista ordenada de suscriptores (p. ej. `LifecycleSubscribers`) construida una vez, con un `SystemId` por suscriptor; los manejadores reciben la lista en lugar de uno solo]`.
- `NeedsLifecycleEvents` pasa a ser un suscriptor más con su identificador.

## Fuera de alcance
- Que recursos suelte las reservas de quien muere (012 o la épica de recursos).

## Archivos
- src/Simulation/Settlers/Lifecycle/LifecycleSubscribers.cs (nuevo)
- src/Simulation/Settlers/Lifecycle/DieHandler.cs
- src/Simulation/Settlers/Lifecycle/GiveBirthHandler.cs
- src/Simulation/Settlers/Lifecycle/IBirthSubscribers.cs
- src/Simulation/Settlers/Needs/NeedsLifecycleEvents.cs
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleSubscribersTests.cs (nuevo) y los de `DieHandler` y `GiveBirthHandler`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~LifecycleSubscribersTests"` — 17 fallan, 1 pasa (18):
- `Die_…`, `GiveBirth_…`, `Hash_…`, `DieAndGiveBirth_WithNoSubscribers_…`: `System.NotImplementedException`.
- `Constructor_With…SystemIdTwice_ThrowsNamingIt`: `Assert.Throws() Failure: No exception was thrown`.
- `NeedsSystemId_IsTheOneOfItsSavedSection`: `Assert.Equal() Failure: Strings differ`.
- Pasa `Constructor_WithOneIdInBothLists_IsAccepted` (acepta, y el constructor vacío ya no rechaza nada).

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: 007, 008a, 010a.
- En paralelo con: 001, 002, 003, 005, 009, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
