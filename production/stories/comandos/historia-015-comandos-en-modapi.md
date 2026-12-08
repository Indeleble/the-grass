# Historia 015: Comandos de mod por `ModApi`: ticket y resultado

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/cadena-comandos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 21 y «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e
**Requisitos**: TR-mods-002, TR-mods-005
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D7, D8, D12; ADR-0003 — Comandos (estado: aprobado), D5, D10
**Resumen del ADR**: los mods emiten por fachadas tipadas que devuelven un `CommandTicket` y leen el resultado de sus comandos por `ICommandResults`; el anfitrión convierte cada llamada en un comando interno con origen Mod. Sin suspensión ni reintento propio: el mod que falla recibe la llamada siguiente.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0003 2026-11-30
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un mod envía comandos, no escribe estado; `ModApi` no referencia `Simulation`.
- Prohibido: exponer manejadores, interfaces de escritura o tipos de comando internos.
- Límite: sin presupuesto propio en el MVP (el de operaciones es bucle-y-hash 025, vertical slice).

## Criterios de aceptación
- [x] CA-C015-1: GIVEN el traductor del anfitrión con un comando interno de prueba, dentro del ámbito de una llamada de un mod, WHEN se emite THEN entra en el ámbito de retención con origen Mod y emisor = ID del mod, y devuelve un `CommandTicket` distinto por emisión. — `Emit_InsideACall_HoldsTheCommandAndSendsItAsTheModOnCommit`, `Emit_SeveralTimes_GivesADifferentTicketEachTime`
- [x] CA-C015-2: GIVEN la llamada terminada bien WHEN el comando se aplica en el paso siguiente THEN `ICommandResults.TryGet` da `Applied`, `ReasonId` y `ResultValue` durante ese paso, y falso antes y después. — `TryGet_AppliedCommand_GivesItsResultOnlyDuringTheStepItApplies`, `TryGet_RejectedCommand_GivesTheTextIdOfTheReason`
- [x] CA-C015-3: GIVEN una llamada descartada, o el ticket de otro mod, THEN `TryGet` da falso. — `TryGet_CommandOfADiscardedCall_GivesFalse`, `TryGet_TicketOfAnotherMod_GivesFalse`, `TryGet_DefaultTicket_GivesFalse`
- [x] CA-C015-4: la superficie nueva de `ModApi` son solo `CommandTicket`, `CommandResult` e `ICommandResults`, y está en la lista dorada. — con los nombres `ModCommandTicket` y `ModCommandResult` (ver Decisiones); `ModApi_SurfaceMatchesTheGoldenList`
- [x] Determinismo: la misma secuencia de llamadas da los mismos tickets y resultados. — `Calls_InTwoRunsAndInEitherOrderOfTheMods_GiveTheSameTicketsAndResults`
- [x] Rendimiento: sin impacto esperado.

## Notas de implementación
- La retención por llamada ya está en la historia 011.
- Las fachadas concretas (`IBuildingCommands`, `IWorkCommands`) llegan con las historias de edificios y obras (ADR-0021 D7). Hasta entonces ningún mod emite comandos por la API pública; CA-23e de extremo a extremo se completa con la primera fachada. `[decisión del usuario, 2026-12-03: confirmada la recomendada: aquí solo el mecanismo, sin inventar campos de edificios u obras]`

## Fuera de alcance
- Llamadas, captura de fallos y `fallo_de_mod` (bucle-y-hash 023 y 024). Tipos de comando propios de mods y dueños de recursos (aplazados, D7).

## Archivos
- src/ModApi/ICommandResults.cs
- src/ModApi/ModApiInfo.cs
- src/ModApi/ModApi.csproj
- src/Simulation/Mods/ModCommandBridge.cs
- src/Simulation/Commands/CommandSink.cs
- tests/Simulation.Tests/Mods/ModCommandBridgeTests.cs
- tests/Simulation.Tests/Architecture/modapi-surface.txt
- tests/Simulation.Tests/Architecture/ModApiReaderRules.cs
- tests/Simulation.Tests/Architecture/ModApiReaderFixtures.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModCommandBridgeTests|FullyQualifiedName~ModApi_SurfaceMatchesTheGoldenList"` → `Con error: 14, Superado: 0`. Los 13 casos de `ModCommandBridgeTests`: `System.NotImplementedException` en el puente vacío. `ModApi_SurfaceMatchesTheGoldenList`: la lista dorada dice 0.3.0 y `ModApiInfo.Version` seguía en 0.2.1 (con la lista antigua: «The public surface changed but ModApiInfo.Version is still 0.2.1»).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → 3911 (Simulation) + 598 (Presentation) superados, 0 fallan · `dotnet build` 0 advertencias · `dotnet format --verify-no-changes` sin cambios · `comprobar-superficie-modapi.ps1 -Desde main -Hasta HEAD` → «Superficie cambiada (solo añade) y versión 0.2.1 -> 0.3.0: correcto.»
**Soak**: aplazado (no existe SimCli).

## Decisiones de implementación
- `[PREGUNTA: aplicada la recomendada — nombres ModCommandTicket y ModCommandResult]`: `CommandTicket` y `CommandResult` ya existen en `Simulation.Commands` con otro significado; se sigue el patrón de `ModRollPurpose`. `ICommandResults` conserva su nombre.
- `[PREGUNTA: aplicada la recomendada — el ticket es (ModId, Sequence), no el long Value del esbozo de ADR-0021]`: nombra al emisor por su ID de texto (se puede guardar aunque cambie la lista de mods) y así el ticket de otro mod da falso.
- `[PREGUNTA: aplicada la recomendada — el puente recibe la tabla ReasonCode → ID de texto]`: los motivos comunes son `result_changed` y `trip_discarded`; aplicado, `ReasonId` es vacío; un motivo sin texto lanza `InvalidOperationException`.
- `[PREGUNTA: aplicada la recomendada — Emit y TryGet lanzan fuera de una llamada]` (ADR-0021 D7). Cubre TD-188 en la vía de los mods.
- `[PREGUNTA: aplicada la recomendada — el ticket de una llamada descartada se reutiliza]`: lo descartado no consume secuencia (comandos 011), así que el mod debe olvidar esos tickets; está dicho en la documentación del tipo.
- Fuera de la lista de la historia: `CommandSink.cs` (dos miembros internos), versión de `ModApi` y las reglas de arquitectura, que reconocen ahora el tipo real `ModCommandTicket`.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ICommandResults.cs, ModCommandBridge.cs, CommandSink.cs, ModCommandBridgeTests.cs
1. La tabla de motivos se indexa por `ReasonCode`, y los enteros son propios de cada dueño (`DieHandler` usa 1 y 2). — Consecuencia: dos comandos expuestos a mods con el mismo entero darían al mod un `ReasonId` equivocado — Propuesta: deuda (disparador: primera fachada, edificios u obras)
2. Un motivo sin ID de texto lanza dentro de la llamada del mod. — Consecuencia: un fallo de cableado del juego saldría como `mod_failure` — Propuesta: deuda (disparador: primera fachada, con un test de cobertura de motivos)
3. La guarda de «fuera de una llamada» no detecta otro hilo mientras la llamada está abierta (ADR-0021 D7). — Consecuencia: un mod con hilos propios podría emitir en un orden no determinista — Propuesta: deuda (disparador: bucle-y-hash 023)
4. `result_changed` y `trip_discarded` están escritos en el puente, lejos de `RejectionReasons`. — Consecuencia: un motivo común nuevo sin su texto lanzaría al leerlo un mod — Propuesta: deuda (disparador: el próximo motivo común)

## Dependencias
- Depende de: production/stories/comandos/historia-011-retencion-por-llamada-de-mod.md; historia-004-resultados-y-rechazos.md; production/stories/numeros-exactos/historia-011-tipos-numericos-en-modapi.md
- Condición previa: permiso del usuario para la carpeta `src/Simulation/Mods/`.
- Desbloquea: production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md; las fachadas de edificios y obras

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
