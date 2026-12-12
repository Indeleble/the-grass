# Historia 002: Códecs de los comandos de recursos, reservas y transferencias

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r13-codecs
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0029 (aprobado), D3 punto 3 y D10 historia 2; ADR-0003 (aprobado), D11; ADR-0012 (aprobado), guardado por IDs de texto
**Resumen del ADR**: un códec por tipo de comando con manejador; lo que depende del orden de carga del contenido se guarda por su ID de texto.
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0003 (nota 2026-12-08) · ADR-0012 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: C2 (parte de recursos), TD-378
**Comprobado en el código (2026-12-12)**: once tipos con manejador: `EnterResourceCommand`, `EnterLooseResourceCommand`, `LeaveResourceCommand` (`ResourceCommands.cs`); `ReserveCommand`, `CancelReservationCommand`, `ReleaseCommitmentCommand`, `SetStorageAvailabilityCommand` (`ReservationCommands.cs`); `PickUpResourceCommand`, `DeliverResourceCommand`, `EnterTransitResourceCommand`, `RemoveStorageCommand` (`TransferCommands.cs`). `LotVariant(int ResourceId, ImmutableArray<int> Discrete, ImmutableArray<int> Continuous)` guarda enteros del orden de carga (`Lot.cs:18`). TD-408 parece resuelta (sin texto ni clases en los comandos).

## Criterios de aceptación
- [ ] CA-MON002-1: GIVEN un valor de cada uno de los once tipos (con `ImmutableArray` vacío y con varios elementos, `TransferDestination` de cada clase) WHEN se escribe y se lee THEN se obtiene un valor igual.
- [ ] CA-MON002-2: GIVEN una variante de lote THEN el códec escribe el ID de texto del recurso y de sus atributos, no el entero de carga; GIVEN el mismo contenido cargado en otro orden THEN se lee la misma variante (TD-378).
- [ ] CA-MON002-3: vector dorado de bytes por tipo.
- [ ] CA-MON002-4: GIVEN datos corruptos (ID de texto desconocido, cantidad negativa donde no se admite, versión desconocida, lectura cortada) THEN `InvalidDataException`.
- [ ] CA-MON002-5: GIVEN una cola con los once manejadores y un comando pendiente de cada tipo THEN se hashea y se guarda y carga con el mismo hash.

## Notas de implementación
- Una pieza común para `LotVariant` (escritura por ID de texto con el catálogo de recursos), usada por los tres archivos de códecs.
- `[PREGUNTA: aplicada la recomendada: los códecs que escriben variantes reciben la tabla de recursos por constructor; la raíz se la pasa]`.
- Al cerrar, proponer a la principal cerrar TD-408 en el registro (no se edita aquí).

## Fuera de alcance
- Registrar los códecs en la raíz (010a). Reservas desde necesidades (012).

## Archivos
- src/Simulation/Resources/LotVariantCodec.cs (nuevo)
- src/Simulation/Resources/ResourceCommandCodecs.cs (nuevo)
- src/Simulation/Resources/ReservationCommandCodecs.cs (nuevo)
- src/Simulation/Resources/TransferCommandCodecs.cs (nuevo)
- tests/Simulation.Tests/Resources/ResourceCommandCodecsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~ResourceCommandCodecsTests"` — 58 de 58 con error, todos por las firmas vacías:
```
Con error ...ResourceCommandCodecsTests.Write_Enter_GivesTheGoldenBytes
Con error ...ResourceCommandCodecsTests.WriteThenRead_WithTheContentLoadedInAnotherOrder_GivesTheSameCommand
Con error ...ResourceCommandCodecsTests.QueueState_WithAPendingCommandOfEachType_HashesAndLoadsWithTheSameHash
  System.NotImplementedException : The method or operation is not implemented.   (×58)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: 010a, 015.
- En paralelo con: 001, 003, 005, 006, 009, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
