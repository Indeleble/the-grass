# Historia 030-2a: El encargo de subida sabe qué sección sube cada tramo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 030-1)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: decisiones D82 y D85. Partida de la [030-2](historia-030-2-ejecutar-la-subida.md).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 9 (material) y 9b
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-104
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] Cada tramo de un encargo de subida guarda el muro y la sección que sube y la coronación a la que llega.
- [ ] Ese dato entra en el hash y sobrevive a guardar y cargar; un guardado anterior se sigue cargando.

## Notas de implementación
- El tramo localiza su sección por el muro, no por la celda y la coronación (`WallDemolition.TryFindStanding` lo hace por coronación, que la subida cambia; I3 de la revisión del 2026-12-14).

## Fuera de alcance
- Terminar los tramos, subir la sección y el material (030-2b).

## Archivos
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Saving.cs
- src/Simulation/World/Terraforming/EditWallHandler.cs
- tests/Simulation.Tests/World/Terraforming/WallEditingTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-030-1-pedir-subir-un-muro.md
- No va a la vez que las que cambian `Walls.cs` o `WorkOrders.cs`.
- Desbloquea: 030-2b

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
