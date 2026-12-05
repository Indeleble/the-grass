# Historia 014: Lectura protegida de las tablas hijas

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-014
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/logistica/almacenamiento/especificacion.md` (estado: aprobado), existencias por edificio; criterios de ADR-0006
**Pruebas**: criterios de ADR-0006 D2
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D2, D4
**Resumen del ADR**: solo el dueño escribe una tabla; los demás la leen por una vista de solo lectura.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: otro sistema solo lee.
- Prohibido: exponer escritura, alta o baja a un lector.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-E014-1 (TD-096): una tabla hija ofrece una vista que lee filas, claves y filas de un padre sin permitir escribir, insertar ni quitar.
- [ ] CA-E014-2 (TD-104): la vista da también los órdenes de las filas de un padre.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04. Debe estar hecha antes de que otro sistema lea una tabla hija.

## Fuera de alcance
- Guarda contra un `Span` desfasado (TD-103).

## Archivos
- src/Simulation/Entities/ChildTable.cs
- src/Simulation/Entities/ReadOnlyChildTable.cs (nuevo)
- tests/Simulation.Tests/Entities/ChildTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ChildTableTests.ReadOnlyView|FullyQualifiedName~ChildTableTests.OrdersOf"

ReadOnlyView_ReadsTheKeysAndRowsOfTheTable, ReadOnlyView_FollowsTheTableThroughInsertionsRemovalsAndWrites,
ReadOnlyView_RowsOf_SpansTheRowsOfTheParentInOrder (5), ReadOnlyView_RowsOfAndOrdersOf_DefaultParent_Throw,
ReadOnlyView_OffersNoWayToWriteInsertOrRemove, OrdersOf_EmptyTable_IsEmpty:
   System.NotImplementedException ... at ChildTable`2.get_ReadOnlyView()
OrdersOf_Parent_SpansTheOrdersOfItsRows (5):
   System.NotImplementedException ... at ChildTable`2.OrdersOf(TParentId parent)
OrdersOf_DefaultParent_Throws:
   Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)

Con error: 16, Superado: 0, Total: 16
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 004 de esta épica
- Desbloquea: la primera historia en la que otro sistema lea una tabla hija

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
