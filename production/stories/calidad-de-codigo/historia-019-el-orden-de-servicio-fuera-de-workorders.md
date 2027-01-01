# Historia 019: El orden de servicio sale de WorkOrders

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H5)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica (refactor puro)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `WorkOrders` tiene unas 1.600 líneas en 7 partes `partial` que comparten las mismas columnas. Cada épica de obra la toca.
**Qué hace**: crea un lector interno de filas, de solo lectura, y saca a su propia clase `AppendInServiceOrder` y `OrdersReadByService`. Es la primera de cuatro: fija la forma de las demás.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0002 y ADR-0006 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H019-1: `SegmentServiceOrder` recibe un lector de filas que no permite escribir; no ve columnas ni la tabla.
- [ ] CA-H019-2: `WorkOrders` ya no tiene métodos del orden de servicio y `WorkOrders.ServiceOrder.cs` desaparece.
- [ ] CA-H019-3: recorrer el orden de servicio no reserva más memoria que hoy.
- [ ] CA-H019-4: sin cambio de comportamiento: batería rápida y lentas de `World` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`; formato de guardado igual.
- [ ] CA-H019-5: commits solo `refactor(...)`; la entrada de `WorkOrders` en `size-baseline.txt` baja.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/World/Terraforming/`):
- SegmentServiceOrder.cs (sustituye a `WorkOrders.ServiceOrder.cs`)
- WorkOrders.cs
- UnderwaterProcess.cs
- ValidationModeExecutor.cs
- WallSupport.cs

## Fuera de alcance
Publicaciones (020), caminos (021) y guardado (022).

## Dependencias
Espera a que se integre `r1330-escalon`, que reclama la carpeta. En serie con 020 a 022, 034, 039, 041 y 053 y con las de terraformación que tocan `WorkOrders` (014b-2 a 014b-4, 025, 030-2 y 039).

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
