# Historia 016c: Un cierre que pisa un acopio lo vacía antes

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 016b)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/terraformacion-016c-cierre-sobre-un-acopio
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016 (ver [índice](historia-016-cierres-y-escalon-abierto.md)); es el cableado del vaciado que dejó sin cablear la 026.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 5 y 12
**Pruebas**: `pruebas.md`: CA-94h
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation

## Criterios de aceptación
- [ ] CA-94h: un cierre que pisaría un acopio con contenido, sin agua, se encarga con su tramo de vaciado antes de los que lo tocan (`SegmentOrder`, `WorkOrderValidation.SegmentsOf`, `ClearingOfStores`); con 70 mm de agua en el acopio el borde queda como escalón abierto por agua.

## Archivos (a confirmar al empezar; mirar `historia-026`)
- src/Simulation/World/Terraforming/SegmentOrder.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/ClosingBatterTests.cs

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 016b y 026.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
