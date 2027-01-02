# Historia 038-1: Cada sección de un muro tiene su orientación

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 033)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: decisión D107. Partida de la [038](historia-038-ampliar-torciendo.md).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9b (ampliar)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-129
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Situación del código (comprobada el 2027-01-02)
La orientación es una sola por muro (`Wall.Facing`, en `Wall.cs`; su columna, en `Walls.cs`). Un muro que tuerce necesita una por sección.

## Criterios de aceptación
- [ ] Cada sección tiene su orientación; en un muro recién construido, la del muro.
- [ ] La orientación de cada sección entra en el hash y en el guardado; un guardado anterior carga cada sección con la orientación de su muro.

## Notas de implementación
- Es un cambio de estado, no un refactor puro: cambia el hash y la versión del guardado, así que lleva su test antes.
- `Wall.Facing` se mantiene hasta la 038-2, que cambia quienes la leen.

## Archivos
- src/Simulation/World/Terraforming/Wall.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Saving.cs
- tests/Simulation.Tests/World/Terraforming/WallEditingTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-033-recortar-y-ampliar.md
- No va a la vez que las que cambian `Wall.cs`, `Walls.cs` o `WorkOrders.cs`.
- Desbloquea: 038-2

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
