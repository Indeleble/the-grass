# Historia 032-2: Ejecutar la bajada de un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 031 y 032-1)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D86 y D89.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9b y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-106
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-106: bajar de 2,5 a 1,5 m un muro de 10 celdas recupera 5 m³ de piedra en el acopio con sitio más cercano (regla 9, «Demoler», material; I1), cuesta 20 h y cuadra el balance.
- [ ] El talud de la bajada va antes que la bajada del muro, como al demoler.
- [ ] Cancelada a medias, los segmentos bajados se quedan bajados y los demás, como estaban.

## Notas de implementación
- El material recuperado sale como en `ApplySegmentHandler.TakeDown` (`StockpileSurplus.Recover` desde la celda de la sección), pero solo el de la cara quitada.

## Archivos
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- tests/Simulation.Tests/World/Terraforming/WallEditingTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-031-cancelar-la-edicion-de-un-muro.md, production/stories/terraformacion/historia-032-1-pedir-bajar-un-muro.md
- Desbloquea: 035

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
