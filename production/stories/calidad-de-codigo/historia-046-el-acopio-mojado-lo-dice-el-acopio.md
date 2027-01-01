# Historia 046: Si hay un acopio mojado en una celda lo dicen los acopios

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H6)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: la misma pregunta («¿hay un acopio mojado en esta celda?») está escrita en `SessionTerraformingPorts.cs:265` y en `ClosingSurroundings.cs:28`.
**Qué hace**: `Stockpiles` la responde y los dos la llaman.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0006 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H046-1: tests propios, escritos antes: celda sin acopio, con acopio seco, con acopio mojado y junto a uno mojado.
- [ ] CA-H046-2: los dos archivos no tienen copia.
- [ ] CA-H046-3: sin cambio de comportamiento: batería rápida y lentas de `World` y `Session` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/`):
- World/Terraforming/Stockpiles.cs
- World/Terraforming/ClosingSurroundings.cs
- Session/SessionTerraformingPorts.cs

## Fuera de alcance
Un índice por celda: hoy hay pocos acopios y se recorren todos.

## Dependencias
Espera a `r1330-escalon` (reclama `World/Terraforming`).

## Evidencias
**Exigido**: test de la pregunta, los existentes en verde y el hash.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
