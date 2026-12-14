# Historia 030-2: Ejecutar la subida de un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 030-1)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82 y D85.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 9 (material) y 9b
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-104
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-104: al terminar sigue siendo un solo muro con la coronación nueva y solo se gastan 5 m³ de piedra y 40 h.
- [ ] El material reservado y comprometido es el de la cara añadida, no el del muro entero (hoy `CommittedEarth.WallNeeds` cuenta la sección completa).
- [ ] La subida del obstáculo de cada celda sigue a la coronación nueva al terminar su tramo.
- [ ] La reserva del material de un tramo de subida encuentra su sección aunque el encargo de la edición no tenga muros propios.

## Notas de implementación (comprobadas en el código, 2026-12-14)
- `CommittedEarth.WallNeeds(orders, …, segment.Order)` busca los muros **del encargo** del tramo; un encargo de subir no tiene muros propios. Lo llaman `ApplySegmentHandler.cs` (línea 98) y `ReserveEarth.cs` (líneas 137 y 152): los dos tienen que encontrar la sección del muro editado (B4 de la revisión del 2026-12-14).
- El tramo localiza su sección por el muro, no por la celda y la coronación (`WallDemolition.TryFindStanding` lo hace por coronación, que la subida cambia; I3).

## Archivos
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/ReserveEarth.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/ValidationModeExecutor.cs
- tests/Simulation.Tests/World/Terraforming/WallEditingTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-030-1-pedir-subir-un-muro.md
- No va a la vez que la 032-1, la 032-2 ni la 033 (`Walls.cs`, `ApplySegmentHandler.cs`).
- Desbloquea: 031, 032-2, 033

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
