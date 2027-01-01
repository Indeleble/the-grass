# Historia 022: El formato de guardado sale de WorkOrders

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H5)
> **Estado**: Bloqueada (021)
> **Capa**: Funcionalidad
> **Tipo**: Lógica (refactor puro)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `WorkOrders.Saving.cs` (452 líneas) es la parte más larga de la clase. Mezcla cómo se escriben los bytes con cómo se reconstruye el estado.
**Qué hace**: `WorkOrdersFormat` lee y escribe los bytes y devuelve un registro con lo leído y comprobado. `WorkOrders` solo lo coloca en sus columnas.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0002 y ADR-0012 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H022-1: `WorkOrders` no usa `ICanonicalReader` ni `ICanonicalWriter` salvo para pasarlos.
- [ ] CA-H022-2: una carga que falla no cambia nada del estado, como hoy; se leen las mismas versiones antiguas.
- [ ] CA-H022-3: los bytes de la sección son iguales que antes: se compara el hash de un guardado con obras a medias hecho con `main` y con la rama.
- [ ] CA-H022-4: sin cambio de comportamiento: batería rápida y lentas de `World` y `Saving` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H022-5: la suma de las partes de `WorkOrders` se anota en la ficha; si aún pasa de 300 líneas, queda en la línea base con su cifra nueva.

## Archivos
Contados sobre el código (2027-01-01), 2 de producción (`src/Simulation/World/Terraforming/`):
- WorkOrdersFormat.cs (nuevo)
- WorkOrders.Saving.cs

## Fuera de alcance
Cambiar el formato o su versión.

## Dependencias
Depende de: 021.

## Evidencias
**Exigido**: los tests existentes en verde y los hashes.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
