# Historia 049: Dos traslados desde la misma celda no tumban el paso del agua

> **Rama**: `sesion/r372-hidrologia-049` · **Última actualización**: 2026-12-19
> **Épica**: hidrología · **Estado**: Hecha (2026-12-25) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo M1 (medio) de `2026-12-19-hidrologia-revision-independiente.md` (r354): `WaterProcesses.cs:72-81` (`Close` concede devoluciones y descuenta del libro, `:89`) y `:324-333` (`new WaterStepInput`); `WaterStepInput.cs:57-60` rechaza dos traslados con la misma clave (origen, sistema, solicitante) aunque `WaterRequests.Transfers()` (`:239-242`) los deja separados si cambia el destino.
> **Especificación**: `agua/hidrologia` (aprobada), retiradas y traslados · **ADR**: ADR-0001

## Criterios de aceptación
- [x] CA-H049-1: dos traslados en el mismo paso desde la misma celda a dos destinos, con el mismo solicitante, no lanzan `ArgumentException`: se fusionan sumando por (origen, sistema, solicitante) o se rechaza solo la petición culpable con un diagnóstico (opción recomendada: rechazar la segunda con diagnóstico, sin fusionar). — `WaterRepeatedTransferTests.SecondDestination_IsRejectedWithItsDiagnostic_AndTheStepRuns`: la entrada lleva solo el primero; el otro queda en `WaterRequests.RejectedTransfers` con `water.transfer_source_repeated`.
- [x] CA-H049-2: un rechazo no toca los saldos del libro ni las devoluciones ya concedidas (test: el saldo es el mismo antes y después del paso con rechazo). — `Rejection_DoesNotMoveTheBalance` (saldos iguales antes y después), `Rejection_LeavesTheBalanceAndTheGrantedReturn` (la devolución concedida llega como depósito y el saldo baja solo por ella), `Rejection_HashesAsIfOnlyTheFirstHadBeenAsked` (el rechazo no deja estado).
- [x] CA-H049-3: el paso entero no falla por una petición mal formada. — todos los pasos con peticiones repetidas se ejecutan bajo `Assert.Null(Record.Exception(...))`; `TransfersWithoutARepeatedKey_AllGo_AndNothingIsRejected`: con otro solicitante u otro sistema van todos, y el cierre siguiente olvida los rechazos del anterior.
`[PREGUNTA: aplicada la recomendada: rechazar la petición culpable con diagnóstico]`

## Archivos
Producción: ≤ 2 (`WaterRequests.cs`, `WaterProcesses.cs`); tests no cuentan. Recontar contra `main`.

**Recuento contra `main` (2026-12-19, r372): 1 archivo de producción**, `src/Simulation/Water/WaterProcesses.cs` (`WaterRequests` vive en él; no existe `WaterRequests.cs`). Test: `tests/Simulation.Tests/Water/WaterRepeatedTransferTests.cs`.

## Dependencias
Depende de: 006, 024, 024a (hechas). Registro: `hallazgos-abiertos.md` (r354). Antes de acequias y riego.

## Decisiones propias
- «La segunda» es la segunda **en orden canónico** (menor destino primero), no la segunda en llegar: así el traslado que queda no depende de quién pidió antes (ADR-0002 D3, la misma razón que el resto del cierre). `[PREGUNTA: aplicada la recomendada: orden canónico]`
- El rechazo ocurre en `Close()`, después de fusionar por clave completa y antes de construir `WaterStepInput`; las peticiones pendientes se guardan y se hashean como antes (las dos), de modo que un guardado entre la petición y el cierre reproduce el mismo rechazo al cargar. El hash de las partidas sin repeticiones no cambia (no hay nada nuevo en `WriteState`).
- El diagnóstico es `WaterRequests.RejectedTransfers` (lista de `WaterTransferRejection(Transfer, DiagnosticId)`, del último cierre), como `RejectionCounters`: ni se guarda ni entra en el hash. El id `water.transfer_source_repeated` es técnico; no hay texto para el jugador, así que nada va a localización.

## Evidencias

**Fallo inicial** (commit `test(hidrologia-049)` «dos traslados desde la misma celda…», con solo la firma vacía del commit anterior):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterRepeatedTransferTests" -m:1`
```
Con error WaterRepeatedTransferTests.SecondDestination_IsRejectedWithItsDiagnostic_AndTheStepRuns
   Assert.Null() Failure: Value is not null
Expected: null
Actual:   System.ArgumentException: Transfers is not in canonical order at position 1. (Parameter 'Transfers')
(igual en los otros cuatro)
Con error: 5, Superado: 0, Total: 5
```
El paso cae en `WaterStepInput.Transfers` por la clave repetida, tras haber cerrado ya las devoluciones.

Corrección del test (5a1628f9, antes del `fix`): el primero que queda es el de menor índice de destino; los nombres de las celdas del test estaban al revés.

Test de tres destinos (84de24b7, m3 de la revisión previa): `ThreeDestinations_KeepTheLowest_AndRejectTheOtherTwo`, tres órdenes de llegada. Pasa con el código del `fix`; comprobado por mutación y revertido: si el filtro solo rechaza tras un aceptado (`&& rejected.Count == 0`), cae 3/3 con `ArgumentException: Transfers is not in canonical order at position 1`; si el orden canónico pone el destino al revés, cae 3/3 con `Assert.Equal` (queda el de mayor destino).

**Verde final** (tras el `fix` f62234aa y los arreglos de la revisión previa):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Water.Water" -m:1`: 210/210.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` (con `main` fusionado): Simulation 8693/8693, Presentation 1870/1870.
- Lentas: `Category=Slow&(FullyQualifiedName~.Water.|FullyQualifiedName~.Session)`: 51/51.
- `dotnet format TheGrass.sln --verify-no-changes`: sin cambios. Build sin warnings.
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/Water/WaterProcesses.cs`: sin hallazgos.
- Hash con SimCli: no medido en la sesión (lo mide la principal).

## Revisión de código
Fecha: 2026-12-19 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WaterProcesses.cs` (autorrevisión; independiente previa abajo)
1. Nadie lee todavía `RejectedTransfers` — Consecuencia: un sistema que repite traslados sin querer solo se ve en tests — Propuesta: al montar acequias o riego, volcarlo al diagnóstico de SimCli o a `RejectionCounters` (historia del montaje).
2. `OneDestinationPerKey` reserva dos listas por cierre aunque no haya traslados — Consecuencia: basura pequeña una vez por paso, no en un bucle interno — Propuesta: si un perfil lo señala, devolver `[]` sin reservar cuando no hay rechazos.
3. Lo mismo podría pasar con retiradas o devoluciones — Consecuencia: ninguna; sus claves de fusión y de `WaterStepInput` coinciden (celda, sistema, solicitante), así que se suman y no se repiten — Propuesta: nada.

Revisión independiente previa (`production/informes/revisiones/previa-r372-hidrologia-049.md`, CON DEFECTOS, 3 menores), arreglos en la rama el 2026-12-19:
- m1, la ficha citaba hashes reescritos: ahora cita `5a1628f9` y `f62234aa`, los de la rama.
- m2, línea de 185 caracteres en el resumen de `WaterRequests`: partida (d1cad2e6, `style`, sin cambio de comportamiento; `dotnet format` limpio).
- m3, sin test de tres traslados de la misma clave: `ThreeDestinations_KeepTheLowest_AndRejectTheOtherTwo` (84de24b7), con mutación anotada en Evidencias.
Pendiente: repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (pendiente de la principal: día 1, semilla 1; el hash sin repeticiones no debería cambiar)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración. (autorrevisión hecha; independiente hecha y sus 3 menores arreglados, falta su repaso)

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
