# Historia 016: Coste de la compactación

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/entidades-016-coste-de-la-compactacion
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado); criterios de ADR-0006
**Pruebas**: criterio 8 de ADR-0006
**Requisitos**: TR-determinismo-005
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado)
**Resumen del ADR**: compactación en orden dentro del presupuesto del cierre del día.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún resultado cambia; medir antes y después en `Release` con el equipo libre.
- Prohibido: complicar el código sin una mejora medida (comentario con porqué y medida).
- Límite: cierre del día 50 ms (referido a 10⁵ plantas).

## Criterios de aceptación
- [ ] TD-117: se explica por qué `Compact` sin índices cuesta 3,2-3,9 ns por fila frente a los 1,3-1,5 de la historia 002; se optimiza si hay una mejora clara. La medida del 10 % de `Append` se repite con el equipo libre y se anota si es estable.
- [ ] TD-118: se mide dónde se va el tiempo con `IdIndex` y `OwnerIndex`; se optimiza si hay una mejora clara, sin cambiar resultados.

## Archivos
- src/Simulation/Entities/ColumnStorage.cs
- src/Simulation/Entities/RowTable.cs
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/IdIndex.cs
- src/Simulation/Entities/OwnerIndex.cs
- tests/Simulation.Tests/Entities/TablePerformanceTests.cs

## Casos de prueba
N/A — medida y refactor con la batería en verde

## Evidencias
**Tipo**: Lógica · **Exigido**: cifras antes y después; batería en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 015 de esta épica
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
