# Historia 010: Registro de dueños de entradas y salidas de recursos

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-comandos-010
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 6; criterios de ADR-0003 (D10)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23h (rechazo de un comando de sistema); las de recursos que usen el registro se cierran en su épica
**Requisitos**: TR-recur-005
**ADR**: ADR-0003 — Comandos (estado: aprobado), D10; ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: cada sistema declara al arrancar, en código, de qué tipos de entrada y salida es dueño (para un recurso o para todos); dos dueños para un par es error de arranque; todo cambio sin tipo o con emisor distinto del dueño se rechaza.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: recursos rechaza toda entrada o salida sin tipo o cuyo emisor no sea su dueño declarado; dos dueños del mismo par fallan al arrancar.
- Prohibido: resolver por orden de registro.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-C010-1: GIVEN dos declaraciones del mismo par (tipo, recurso), o una «para todos» y otra de un recurso concreto del mismo tipo, en cualquier orden, THEN error de arranque (`InvalidOperationException`) que nombra tipo, recurso y los dos dueños. (`Declare_SamePairTwice_…`, `Declare_ResourceAfterEveryResource_…`, `DeclareForEveryResource_AfterResource_…`, `DeclareForEveryResource_Twice_…`)
- [x] CA-C010-2: GIVEN un cambio sin tipo, con un tipo no declarado o de un emisor que no es el dueño THEN la consulta lo rechaza con su motivo; del dueño declarado, lo acepta. (`Check_…`)
- [x] CA-C010-3: GIVEN un recurso añadido por datos y una declaración «para todos» THEN queda cubierto sin cambiar código. (`Check_ResourceAddedByData_…`)
- [x] Tipo de valor (`StockFlowId_NotOfTheForm_Fails`, `Declare_ClosedRegistry_Fails`, `Check_NoType_…`): tipo de entrada o salida vacío o fuera de `<sistema>.<nombre>` → `ArgumentException`; declarar con el registro cerrado → `InvalidOperationException`; `default` del identificador de tipo = «sin tipo», siempre rechazado. (confirmado por el usuario, 2026-12-05)

## Notas de implementación
- Declaraciones en código, no en `data/`. La declaración de dueños por un mod está aplazada a la segunda tanda (ADR-0021 D7).
- Los tipos concretos y el libro de cantidades son de la épica de recursos-y-materiales, que usa este registro.

## Fuera de alcance
- El comando de traspaso y las cantidades (épica recursos-y-materiales).

## Archivos
- src/Simulation/Commands/StockFlowOwners.cs
- src/Simulation/Commands/StockFlowId.cs
- tests/Simulation.Tests/Commands/StockFlowOwnersTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~StockFlowOwnersTests"`, solo con las firmas: los 29 casos de `StockFlowOwnersTests` fallan por `NotImplementedException`. Ejemplo:
```
Con error ...StockFlowOwnersTests.StockFlowId_NotOfTheForm_Fails(textId: "")
  Assert.Throws() Failure: Exception type was not an exact match
  Expected: typeof(System.ArgumentException)
  Actual:   typeof(System.NotImplementedException)
```
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` (0 advertencias), `dotnet format TheGrass.sln --verify-no-changes` (sin cambios) y `dotnet test TheGrass.sln`: Simulation 3375 y Presentation 491, 0 fallos. Soak: **aplazado** (no existe SimCli; respuesta del usuario).

## Decisiones propias
- Decidido (2026-12-08): el recurso se declara por su ID de texto y se consulta por el entero del registro de contenido; el registro recibe `IContentTable.IdOf`.
- Decidido (2026-12-08): el dueño es un sistema de `EmitterTable` y la consulta recibe (origen, emisor); jugador y mods nunca son dueños (la declaración por mods está aplazada, ADR-0021 D7).
- Decidido (2026-12-08): los motivos son el enum `StockFlowVerdict` (`MissingType`, `Undeclared`, `NotOwner`, `Accepted`; el `default` rechaza); recursos los traducirá a `ReasonCode` en su épica.
- Decidido (2026-12-08): `Undeclared` cubre también un tipo declarado solo para otros recursos.
- Decidido (2026-12-08): repetir una declaración con el mismo sistema también es error.
- Decidido (2026-12-08): no se exige que la parte `<system>` del tipo coincida con el sistema dueño.
- Decidido (2026-12-08): consultar antes de `Close()` está permitido.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: StockFlowOwners.cs, StockFlowId.cs, StockFlowOwnersTests.cs (autorrevisión en la sesión que implementó, sin subagentes)
1. `Check` acepta un entero de recurso que no existe si el tipo está declarado «para todos» (`StockFlowOwners.cs`, `OwnerOf`) — Consecuencia: si recursos no valida el ID antes, crearía existencias de un recurso inexistente — Propuesta: deuda (disparador: primera historia de recursos que aplique cambios; comprobar `IContentTable.Contains`).
2. `Check` busca el tipo por una clave de texto en cada cambio (`StockFlowId` envuelve un `string`) — Consecuencia: coste de hash por traspaso, sin medir; roza la regla de no buscar por texto en bucles — Propuesta: deuda (disparador: la misma historia; si pesa, numerar los tipos al cerrar).
3. La forma `<system>.<name>` repite la expresión de `CommandTypeRegistry.TextIdForm` — Consecuencia: si cambia la forma de los IDs hay que tocar dos sitios — Propuesta: deuda (disparador: próxima historia que toque `CommandTypeRegistry.cs`, fuera de los reclamos de esta).
4. CA-23h, citado en «Pruebas», no se cubre aquí: pide la cola y la fase 1 — Consecuencia: ninguna si lo recoge la historia de aplicación de comandos — Propuesta: la principal comprueba qué historia lo tiene.

## Dependencias
- Depende de: production/stories/comandos/historia-001-tipos-de-comando-y-forma.md; production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Desbloquea: épica recursos-y-materiales

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 (ninguno aplazado) · **Desviaciones**: soak aplazado porque no existe SimCli (decisión del usuario, 2026-12-08); CA-23h, citado en «Pruebas», no se cubre aquí (TD-181) · **Evidencias**: `StockFlowOwnersTests`; tras traer `main`, build con 0 advertencias, format sin cambios y tests en verde (Simulation 3397, Presentation 491)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (autorrevisión); sugerencias 1 a 4 → TD-178 a TD-181 · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las siete de «Decisiones propias» (`StockFlowOwners.cs`) · se quedan, 2026-12-08
