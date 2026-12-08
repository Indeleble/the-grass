# Historia 010: Registro de dueños de entradas y salidas de recursos

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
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
- [ ] CA-C010-1: GIVEN dos declaraciones del mismo par (tipo, recurso), o una «para todos» y otra de un recurso concreto del mismo tipo, en cualquier orden, THEN error de arranque (`InvalidOperationException`) que nombra tipo, recurso y los dos dueños.
- [ ] CA-C010-2: GIVEN un cambio sin tipo, con un tipo no declarado o de un emisor que no es el dueño THEN la consulta lo rechaza con su motivo; del dueño declarado, lo acepta.
- [ ] CA-C010-3: GIVEN un recurso añadido por datos y una declaración «para todos» THEN queda cubierto sin cambiar código.
- [ ] Tipo de valor: tipo de entrada o salida vacío o fuera de `<sistema>.<nombre>` → `ArgumentException`; declarar con el registro cerrado → `InvalidOperationException`; `default` del identificador de tipo = «sin tipo», siempre rechazado. (confirmado por el usuario, 2026-12-05)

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-001-tipos-de-comando-y-forma.md; production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Desbloquea: épica recursos-y-materiales

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
