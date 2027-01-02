# Historia 034-2: No se apila piedra sobre madera

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 034-1)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: decisiones D82 a D84. Partida de la [034](historia-034-apilar-muros.md).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9c
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-112
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0008, ADR-0027 (aprobados)
**Ensamblado**: Simulation y Presentation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-112: piedra sobre madera se rechaza con `stone_over_wood`, también con muros entre medias, sin cambiar el estado.
- [ ] El motivo tiene su texto en inglés y en español.

## Archivos
- src/Simulation/World/Terraforming/WallPile.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs (`WorkOrderRejections`)
- src/Presentation/Tools/TerrainRejectionTexts.cs
- data/locale/en/tools.po
- data/locale/es/tools.po
- tests/Simulation.Tests/World/Terraforming/WallPileTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-034-1-reglas-para-apilar.md
- Desbloquea: 034-3

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
